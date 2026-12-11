
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text.RegularExpressions;

namespace LocalAIHub.Services;

public class PdfExportService
{
    public void ExportToPdf(
        string filePath,
        string title,
        string content)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var lines = content
            .Replace("\r\n", "\n")
            .Split('\n');

        Document.Create(document =>
        {
            document.Page(page =>
            {
                // Configuración de página.
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);

                page.DefaultTextStyle(style =>
                    style.FontFamily("Lato").FontSize(10)
                );

                // Encabezado.
                page.Header()
                    .AlignCenter()
                    .Text("LOCAL AI HUB")
                    .FontSize(9)
                    .Bold()
                    .FontColor("#D92F68");

                // Contenido.
                page.Content().PaddingVertical(15).Column(column =>
                {
                    column.Spacing(8);

                    if (!string.IsNullOrWhiteSpace(title))
                    {
                        column.Item()
                            .PaddingBottom(12)
                            .AlignCenter()
                            .Text(title)
                            .FontSize(18)
                            .Bold()
                            .FontColor("#D92F68");
                    }

                    foreach (string line in lines)
                    {
                        string text = line.Trim();

                        if (string.IsNullOrWhiteSpace(text))
                            continue;

                        if (text.StartsWith("# "))
                        {
                            column.Item()
                                .PaddingTop(10)
                                .Text(text[2..])
                                .FontSize(16)
                                .Bold()
                                .FontColor("#D92F68");
                        }
                        else if (text.StartsWith("## "))
                        {
                            column.Item()
                                .PaddingTop(8)
                                .Text(text[3..])
                                .FontSize(13)
                                .Bold()
                                .FontColor("#D92F68");
                        }
                        else if (text.StartsWith("### "))
                        {
                            column.Item()
                                .PaddingTop(6)
                                .Text(text[4..])
                                .FontSize(11)
                                .Bold();
                        }
                        else if (text.StartsWith("- ") ||
                                 text.StartsWith("* "))
                        {
                            column.Item()
                                .PaddingLeft(12)
                                .Text("• " + CleanMarkdown(text[2..]));
                        }
                        else if (Regex.IsMatch(text, @"^\d+\.\s+"))
                        {
                            column.Item()
                                .PaddingLeft(12)
                                .Text(CleanMarkdown(text));
                        }
                        else
                        {
                            column.Item()
                                .Text(CleanMarkdown(text));
                        }
                    }
                });

                // Pie de página.
                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.Span("Página ");
                        text.CurrentPageNumber();
                        text.Span(" de ");
                        text.TotalPages();
                    });
            });
        }).GeneratePdf(filePath);
    }

    private static string CleanMarkdown(string text)
    {
        return Regex.Replace(
            text,
            @"\*\*(.+?)\*\*|\*(.+?)\*",
            match => match.Groups[1].Success
                ? match.Groups[1].Value
                : match.Groups[2].Value
        );
    }
}
