
using System.Windows;
using LocalAIHub.Services;

namespace LocalAIHub;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // Registrar las capacidades de WpfMarkdownViewer.
        WpfMarkdownViewer.DefaultCapabilities.RegisterAll();

        base.OnStartup(e);

        // Limpiar archivos adjuntos vencidos.
        _ = CleanupExpiredAttachmentsAsync();
    }

    private async Task CleanupExpiredAttachmentsAsync()
    {
        try
        {
            var conversationsService = new ConversationsService();

            await conversationsService.DeleteExpiredAttachmentsAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Error al limpiar archivos adjuntos: {ex.Message}"
            );
        }
    }
}
