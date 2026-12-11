
using System.IO;
using System.Text.Json;

namespace LocalAIHub.Services;

public class ConversationsService
{
    private readonly string _conversationsFolder;
    private readonly string _attachmentsFolder;

    private static readonly TimeSpan AttachmentRetention =
        TimeSpan.FromDays(30);

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public ConversationsService()
    {
        string appFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LocalAIHub"
        );

        _conversationsFolder = Path.Combine(appFolder, "Conversations");
        _attachmentsFolder = Path.Combine(appFolder, "Attachments");

        Directory.CreateDirectory(_conversationsFolder);
        Directory.CreateDirectory(_attachmentsFolder);
    }

    public async Task<List<Conversation>> GetAllAsync()
    {
        var conversations = new List<Conversation>();

        foreach (string file in Directory.GetFiles(_conversationsFolder, "*.json"))
        {
            try
            {
                string json = await File.ReadAllTextAsync(file);

                var conversation = JsonSerializer.Deserialize<Conversation>(json);

                if (conversation != null)
                    conversations.Add(conversation);
            }
            catch
            {
                // Ignorar archivos dañados y continuar.
            }
        }

        return conversations
            .OrderByDescending(c => c.UpdatedAt)
            .ToList();
    }

    public async Task SaveAsync(Conversation conversation)
    {
        conversation.UpdatedAt = DateTime.Now;

        string filePath = GetFilePath(conversation.Id);

        string json = JsonSerializer.Serialize(
            conversation,
            _jsonOptions
        );

        await File.WriteAllTextAsync(filePath, json);
    }

    public async Task<Conversation?> GetByIdAsync(string id)
    {
        string filePath = GetFilePath(id);

        if (!File.Exists(filePath))
            return null;

        string json = await File.ReadAllTextAsync(filePath);

        return JsonSerializer.Deserialize<Conversation>(json);
    }

    
public async Task<ConversationAttachment> SaveAttachmentAsync(
    Conversation conversation,
    string sourcePath,
    string contentType,
    string type,
    string messageId)
{
    if (!File.Exists(sourcePath))
        throw new FileNotFoundException(
            "No se encontró el archivo adjunto.",
            sourcePath
        );

    string conversationFolder = GetAttachmentFolder(conversation.Id);
    Directory.CreateDirectory(conversationFolder);

    string originalFileName = Path.GetFileName(sourcePath);
    string extension = Path.GetExtension(originalFileName);

    string storedFileName = $"{Guid.NewGuid()}{extension}";

    string destinationPath = Path.Combine(
        conversationFolder,
        storedFileName
    );

    await using (FileStream source = new(
        sourcePath,
        FileMode.Open,
        FileAccess.Read,
        FileShare.Read))
    await using (FileStream destination = new(
        destinationPath,
        FileMode.CreateNew,
        FileAccess.Write,
        FileShare.None))
    {
        await source.CopyToAsync(destination);
    }

    var attachment = new ConversationAttachment
    {
        Id = Guid.NewGuid().ToString(),
        MessageId = messageId,
        OriginalFileName = originalFileName,
        StoredFileName = storedFileName,
        ContentType = contentType,
        Type = type,
        CreatedAt = DateTime.Now,
        SizeBytes = new FileInfo(destinationPath).Length
    };

    conversation.Attachments.Add(attachment);

    await SaveAsync(conversation);

    return attachment;
}


    public string GetAttachmentPath(
        string conversationId,
        ConversationAttachment attachment)
    {
        return Path.Combine(
            GetAttachmentFolder(conversationId),
            Path.GetFileName(attachment.StoredFileName)
        );
    }

    
public async Task DeleteExpiredAttachmentsAsync()
{
    DateTime expirationDate = DateTime.Now - AttachmentRetention;

    var conversations = await GetAllAsync();

    foreach (var conversation in conversations)
    {
        var expiredAttachments = conversation.Attachments
            .Where(a =>
                a.CreatedAt <= expirationDate &&
                (
                    a.Type.Equals("image", StringComparison.OrdinalIgnoreCase) ||
                    a.Type.Equals("video", StringComparison.OrdinalIgnoreCase) ||
                    a.Type.Equals("generated", StringComparison.OrdinalIgnoreCase)
                )
            )
            .ToList();

        if (expiredAttachments.Count == 0)
            continue;

        foreach (var attachment in expiredAttachments)
        {
            string filePath = GetAttachmentPath(
                conversation.Id,
                attachment
            );

            if (File.Exists(filePath))
                File.Delete(filePath);

            conversation.Attachments.Remove(attachment);
        }

        await SaveAsync(conversation);
    }
}


    public Task DeleteAsync(string id)
    {
        string filePath = GetFilePath(id);
        string attachmentFolder = GetAttachmentFolder(id);

        if (File.Exists(filePath))
            File.Delete(filePath);

        if (Directory.Exists(attachmentFolder))
            Directory.Delete(attachmentFolder, true);

        return Task.CompletedTask;
    }

    public async Task RenameAsync(string id, string newTitle)
    {
        var conversation = await GetByIdAsync(id);

        if (conversation == null)
            return;

        conversation.Title = newTitle;

        await SaveAsync(conversation);
    }

    private string GetFilePath(string id)
    {
        return Path.Combine(_conversationsFolder, $"{id}.json");
    }

    private string GetAttachmentFolder(string conversationId)
    {
        string safeId = Path.GetFileName(conversationId);

        return Path.Combine(_attachmentsFolder, safeId);
    }
}

public class Conversation
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string Title { get; set; } = "Nueva conversación";

    public string ModelName { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public List<OllamaChatMessage> Messages { get; set; } = new();

    public List<ConversationAttachment> Attachments { get; set; } = new();
}

public class ConversationAttachment
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    public string OriginalFileName { get; set; } = "";

    public string StoredFileName { get; set; } = "";

    public string ContentType { get; set; } = "";

    public string Type { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public long SizeBytes { get; set; }

    public string MessageId { get; set; } = "";
}
