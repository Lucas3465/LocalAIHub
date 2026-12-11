
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace LocalAIHub.Services;

public class DocumentExportService
{
    public void ExportToDocx(
        string filePath,
        string title,
        string content)
    {
        using var document = WordprocessingDocument.Create(
            filePath,
            WordprocessingDocumentType.Document
        );

        var mainPart = document.AddMainDocumentPart();

        // Configurar listas de Word.
        var numberingPart = mainPart.AddNewPart<NumberingDefinitionsPart>();
        numberingPart.Numbering = new Numbering();

        int bulletNumId = CreateNumberingInstance(
            numberingPart,
            NumberFormatValues.Bullet,
            "•"
        );

        int numberedNumId = CreateNumberingInstance(
            numberingPart,
            NumberFormatValues.Decimal,
            "%1."
        );

        var body = new Body();

        mainPart.Document = new Document(body);

        // Título del documento.
        if (!string.IsNullOrWhiteSpace(title))
        {
            var titleParagraph = new Paragraph();

            var titleProperties = new ParagraphProperties(
                new Justification
                {
                    Val = JustificationValues.Center
                },
                new SpacingBetweenLines
                {
                    After = "300"
                }
            );

            titleParagraph.Append(titleProperties);

            var titleRun = new Run();

            titleRun.Append(new RunProperties(
                new Bold(),
                new FontSize { Val = "32" },
                new Color { Val = "D92F68" }
            ));

            titleRun.Append(new Text(title)
            {
                Space = SpaceProcessingModeValues.Preserve
            });

            titleParagraph.Append(titleRun);
            body.Append(titleParagraph);
        }

        // Procesar el contenido línea por línea.
        
var lines = content.Replace("\r\n", "\n").Split('\n');

for (int i = 0; i < lines.Length; i++)
{
    string trimmedLine = lines[i].Trim();

    // Detectar una tabla Markdown.
    if (trimmedLine.Contains('|') &&
        i + 1 < lines.Length &&
        IsMarkdownTableSeparator(lines[i + 1]))
    {
        var tableRows = new List<string[]>();

        // Agregar encabezado.
        tableRows.Add(ParseMarkdownTableRow(trimmedLine));

        // Saltar separador Markdown.
        i++;

        // Leer las filas de la tabla.
        while (i + 1 < lines.Length &&
               lines[i + 1].Contains('|') &&
               !string.IsNullOrWhiteSpace(lines[i + 1]))
        {
            i++;
            tableRows.Add(ParseMarkdownTableRow(lines[i]));
        }

        body.Append(CreateWordTable(tableRows));
        continue;
    }

    var paragraph = new Paragraph();

    if (string.IsNullOrWhiteSpace(trimmedLine))
    {
        body.Append(paragraph);
        continue;
    }

    string text = trimmedLine;
    RunProperties? runProperties = null;

    if (trimmedLine.StartsWith("# "))
    {
        text = trimmedLine[2..];
        runProperties = CreateHeadingProperties("28");
    }
    else if (trimmedLine.StartsWith("## "))
    {
        text = trimmedLine[3..];
        runProperties = CreateHeadingProperties("24");
    }
    else if (trimmedLine.StartsWith("### "))
    {
        text = trimmedLine[4..];
        runProperties = CreateHeadingProperties("22");
    }
    else if (trimmedLine.StartsWith("- ") ||
             trimmedLine.StartsWith("* "))
    {
        text = trimmedLine[2..];

        paragraph.PrependChild(
            new ParagraphProperties(
                new NumberingProperties(
                    new NumberingLevelReference { Val = 0 },
                    new NumberingId { Val = bulletNumId }
                )
            )
        );
    }
    else if (Regex.IsMatch(trimmedLine, @"^\d+\.\s+"))
    {
        text = Regex.Replace(trimmedLine, @"^\d+\.\s+", "");

        paragraph.PrependChild(
            new ParagraphProperties(
                new NumberingProperties(
                    new NumberingLevelReference { Val = 0 },
                    new NumberingId { Val = numberedNumId }
                )
            )
        );
    }

    ApplyParagraphSpacing(
    paragraph,
    runProperties != null
);

AppendFormattedText(paragraph, text, runProperties);

body.Append(paragraph);
}



        
// Crear pie de página con numeración automática.
var footerPart = mainPart.AddNewPart<FooterPart>();

var pageField = new SimpleField
{
    Instruction = " PAGE "
};

// Valor inicial que Word puede actualizar.
pageField.Append(
    new Run(
        new Text("1")
    )
);

var footerParagraph = new Paragraph(
    new ParagraphProperties(
        new Justification
        {
            Val = JustificationValues.Center
        }
    ),
    new Run(
        new Text("Página ")
    ),
    pageField
);

footerPart.Footer = new Footer(footerParagraph);
footerPart.Footer.Save();

        // Crear encabezado del documento.
var headerPart = mainPart.AddNewPart<HeaderPart>();

var headerParagraph = new Paragraph(
    new ParagraphProperties(
        new Justification
        {
            Val = JustificationValues.Center
        },
        new SpacingBetweenLines
        {
            After = "120"
        }
    ),
    new Run(
        new RunProperties(
            new Bold(),
            new FontSize { Val = "18" },
            new Color { Val = "D92F68" }
        ),
        new Text("LOCAL AI HUB")
    )
);

headerPart.Header = new Header(headerParagraph);
headerPart.Header.Save();

        // Configuración de página A4 y márgenes.
        // Configuración de página A4, márgenes y pie de página.
var sectionProperties = new SectionProperties(
    new HeaderReference
    {
        Type = HeaderFooterValues.Default,
        Id = mainPart.GetIdOfPart(headerPart)
    },
    new FooterReference
    {
        Type = HeaderFooterValues.Default,
        Id = mainPart.GetIdOfPart(footerPart)
    },
    new PageSize
    {
        Width = 11906U,
        Height = 16838U,
        Orient = PageOrientationValues.Portrait
    },
    new PageMargin
    {
        Top = 1440,
        Bottom = 1440,
        Left = 1440U,
        Right = 1440U,
        Header = 720U,
        Footer = 720U,
        Gutter = 0U
    }
);

body.Append(sectionProperties);

        mainPart.Document.Save();
    }


private static bool IsMarkdownTableSeparator(string line)
{
    return Regex.IsMatch(
        line.Trim(),
        @"^\|?\s*:?-{3,}:?\s*(\|\s*:?-{3,}:?\s*)+\|?$"
    );
}

private static string[] ParseMarkdownTableRow(string line)
{
    return line.Trim()
        .Trim('|')
        .Split('|')
        .Select(cell => cell.Trim())
        .ToArray();
}

private static Table CreateWordTable(List<string[]> rows)
{
    var table = new Table();

    var properties = new TableProperties(
        new TableWidth
        {
            Width = "5000",
            Type = TableWidthUnitValues.Pct
        },
        new TableBorders(
            new TopBorder
            {
                Val = BorderValues.Single,
                Size = 6,
                Color = "D9B8C5"
            },
            new BottomBorder
            {
                Val = BorderValues.Single,
                Size = 6,
                Color = "D9B8C5"
            },
            new LeftBorder
            {
                Val = BorderValues.Single,
                Size = 6,
                Color = "D9B8C5"
            },
            new RightBorder
            {
                Val = BorderValues.Single,
                Size = 6,
                Color = "D9B8C5"
            },
            new InsideHorizontalBorder
            {
                Val = BorderValues.Single,
                Size = 4,
                Color = "E8D5DE"
            },
            new InsideVerticalBorder
            {
                Val = BorderValues.Single,
                Size = 4,
                Color = "E8D5DE"
            }
        )
    );

    table.AppendChild(properties);

    for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
    {
        var tableRow = new TableRow();

        foreach (string cellText in rows[rowIndex])
        {
            var cell = new TableCell();
            var paragraph = new Paragraph();

            if (rowIndex == 0)
            {
                cell.AppendChild(
                    new TableCellProperties(
                        new Shading
                        {
                            Val = ShadingPatternValues.Clear,
                            Fill = "FCE7EF"
                        }
                    )
                );

                AppendFormattedText(
                    paragraph,
                    cellText,
                    new RunProperties(new Bold())
                );
            }
            else
            {
                AppendFormattedText(paragraph, cellText);
            }
            ApplyParagraphSpacing(paragraph);
            cell.Append(paragraph);
            tableRow.Append(cell);
        }

        table.Append(tableRow);
    }

    return table;
}



    // Crear una definición de numeración de Word.
    private static int CreateNumberingInstance(
        NumberingDefinitionsPart numberingPart,
        NumberFormatValues format,
        string levelText)
    {
        var numbering = numberingPart.Numbering!;

        int abstractId = numbering.Elements<AbstractNum>()
            .Select(x => x.AbstractNumberId?.Value ?? -1)
            .DefaultIfEmpty(-1)
            .Max() + 1;

        int numberId = numbering.Elements<NumberingInstance>()
            .Select(x => x.NumberID?.Value ?? 0)
            .DefaultIfEmpty(0)
            .Max() + 1;

        var abstractNum = new AbstractNum
        {
            AbstractNumberId = abstractId,
            MultiLevelType = new MultiLevelType
            {
                Val = MultiLevelValues.SingleLevel
            }
        };

        abstractNum.Append(
            new Level
            {
                LevelIndex = 0,
                NumberingFormat = new NumberingFormat
                {
                    Val = format
                },
                LevelText = new LevelText
                {
                    Val = levelText
                },
                LevelJustification = new LevelJustification
                {
                    Val = LevelJustificationValues.Left
                }
            }
        );

        numbering.Append(abstractNum);

        numbering.Append(
            new NumberingInstance
            {
                NumberID = numberId,
                AbstractNumId = new AbstractNumId
                {
                    Val = abstractId
                }
            }
        );

        numbering.Save();

        return numberId;
    }

    // Procesar negritas y cursivas Markdown.
    private static void AppendFormattedText(
        Paragraph paragraph,
        string text,
        RunProperties? baseProperties = null)
    {
        var matches = Regex.Matches(
            text,
            @"\*\*(.+?)\*\*|\*(.+?)\*"
        );

        int currentPosition = 0;

        foreach (Match match in matches)
        {
            if (match.Index > currentPosition)
            {
                AddRun(
                    paragraph,
                    text[currentPosition..match.Index],
                    baseProperties
                );
            }

            bool isBold = match.Groups[1].Success;

            string formattedText = isBold
                ? match.Groups[1].Value
                : match.Groups[2].Value;

            var properties = baseProperties == null
                ? new RunProperties()
                : (RunProperties)baseProperties.CloneNode(true);

            if (isBold)
                properties.Append(new Bold());
            else
                properties.Append(new Italic());

            AddRun(paragraph, formattedText, properties);

            currentPosition = match.Index + match.Length;
        }

        // Texto restante.
        if (currentPosition < text.Length)
        {
            AddRun(
                paragraph,
                text[currentPosition..],
                baseProperties
            );
        }

        // Si no hubo formatos, agregar el texto completo.
        if (matches.Count == 0 && string.IsNullOrEmpty(text))
            return;

        if (matches.Count == 0 && paragraph.ChildElements.Count == 0)
        {
            AddRun(paragraph, text, baseProperties);
        }
    }

    private static void AddRun(
        Paragraph paragraph,
        string text,
        RunProperties? properties)
    {
        var run = new Run();

        if (properties != null)
            run.Append((RunProperties)properties.CloneNode(true));

        run.Append(new Text(text)
        {
            Space = SpaceProcessingModeValues.Preserve
        });

        paragraph.Append(run);
    }

    private static RunProperties CreateHeadingProperties(string fontSize)
    {
        return new RunProperties(
            new Bold(),
            new FontSize { Val = fontSize },
            new Color { Val = "D92F68" }
        );
    }
    private static void ApplyParagraphSpacing(
    Paragraph paragraph,
    bool isHeading = false)
{
    var properties = paragraph.ParagraphProperties;

    if (properties == null)
    {
        properties = new ParagraphProperties();
        paragraph.PrependChild(properties);
    }

    properties.SpacingBetweenLines = new SpacingBetweenLines
    {
        Before = isHeading ? "240" : "0",
        After = isHeading ? "120" : "160",
        Line = "276",
        LineRule = LineSpacingRuleValues.Auto
    };
}
}
