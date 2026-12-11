# Third-Party Notices

LocalAIHub uses third-party libraries and components developed and maintained by their respective authors.

The MIT License included in this repository applies to original LocalAIHub code only. It does not replace or override the licenses or terms applicable to third-party components.

## Direct Dependencies

The following NuGet packages are used by LocalAIHub:

| Package | Version |
|---|---:|
| DocumentFormat.OpenXml | 3.5.1 |
| LibreHardwareMonitorLib | 0.9.6 |
| MarkdownViewer.Wpf | 2.0.4368 |
| QuestPDF | 2026.9.2 |
| System.Management | 10.0.15 |
| System.Security.Cryptography.ProtectedData | 11.0.0 |
| UglyToad.PdfPig | 1.7.0-custom-5 |
| WpfMarkdownViewer.All | 0.1.0-preview.1 |

Each package and its transitive dependencies remain subject to their respective licenses and terms.

## WpfMarkdownViewer

LocalAIHub includes a locally modified build of `WpfMarkdownViewer.dll`, originally associated with the WpfMarkdownViewer project by CuiLiang and QuickerOrg contributors.

Original package version: `0.1.0-preview.1`.

The original project is distributed under the MIT License.

The included DLL has been locally modified. Its original copyright and license notices must be preserved when redistributing it.

The WpfMarkdownViewer package also includes or depends on third-party components, including:

- Markdig — BSD-2-Clause.
- TextMateSharp — MIT.
- TextMateSharp.Grammars — MIT.
- WpfMath / XAML-Math — MIT.
- SharpVectors.Reloaded — BSD-3-Clause.
- Mermaider — MIT.
- Mostlylucid.Dagre — MIT.

Additional notices and license terms may apply to bundled resources and dependencies.

## Important Licensing Notes

- Third-party licenses are independent of the LocalAIHub MIT License.
- Users must comply with the applicable license terms of each dependency.
- QuestPDF has its own licensing terms, which must be reviewed separately.
- `UglyToad.PdfPig` is referenced through a customized package version (`1.7.0-custom-5`); its precise origin and applicable license should be verified before redistributing compiled releases.

