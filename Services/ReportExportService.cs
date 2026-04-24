using System.IO.Compression;
using System.Text;

namespace ALARBA_SITIN_SYSTEM.Services
{
    public class ReportExportService
    {
        public byte[] BuildCsv(IEnumerable<string[]> rows)
        {
            var builder = new StringBuilder();
            foreach (var row in rows)
            {
                builder.AppendLine(string.Join(",", row.Select(EscapeCsv)));
            }

            return Encoding.UTF8.GetBytes(builder.ToString());
        }

        public byte[] BuildDocx(string title, IEnumerable<string[]> rows)
        {
            using var stream = new MemoryStream();
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create, true);

            WriteEntry(archive, "[Content_Types].xml",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                  <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                  <Default Extension="xml" ContentType="application/xml"/>
                  <Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>
                </Types>
                """);

            WriteEntry(archive, "_rels/.rels",
                """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>
                </Relationships>
                """);

            var body = new StringBuilder();
            body.AppendLine($"<w:p><w:r><w:t>{XmlEscape(title)}</w:t></w:r></w:p>");
            foreach (var row in rows)
            {
                body.AppendLine("<w:p>");
                body.AppendLine($"<w:r><w:t>{XmlEscape(string.Join(" | ", row))}</w:t></w:r>");
                body.AppendLine("</w:p>");
            }

            WriteEntry(archive, "word/document.xml",
                $"""
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                  <w:body>
                    {body}
                    <w:sectPr>
                      <w:pgSz w:w="12240" w:h="15840"/>
                      <w:pgMar w:top="1440" w:right="1440" w:bottom="1440" w:left="1440"/>
                    </w:sectPr>
                  </w:body>
                </w:document>
                """);

            return stream.ToArray();
        }

        public byte[] BuildPdf(string title, IEnumerable<string[]> rows)
        {
            var lines = new List<string> { title, string.Empty };
            lines.AddRange(rows.Select(row => string.Join(" | ", row)));

            var contentBuilder = new StringBuilder();
            contentBuilder.AppendLine("BT");
            contentBuilder.AppendLine("/F1 12 Tf");
            contentBuilder.AppendLine("50 780 Td");

            for (var index = 0; index < lines.Count; index++)
            {
                if (index > 0)
                {
                    contentBuilder.AppendLine("0 -18 Td");
                }

                contentBuilder.AppendLine($"({EscapePdfText(lines[index])}) Tj");
            }

            contentBuilder.AppendLine("ET");
            var content = Encoding.ASCII.GetBytes(contentBuilder.ToString());

            using var stream = new MemoryStream();
            using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true);
            writer.NewLine = "\n";

            var offsets = new List<long>();
            void WriteObject(int id, string data)
            {
                offsets.Add(stream.Position);
                writer.WriteLine($"{id} 0 obj");
                writer.WriteLine(data);
                writer.WriteLine("endobj");
                writer.Flush();
            }

            writer.Write("%PDF-1.4\n");
            writer.Flush();

            WriteObject(1, "<< /Type /Catalog /Pages 2 0 R >>");
            WriteObject(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
            WriteObject(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>");
            WriteObject(4, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");

            offsets.Add(stream.Position);
            writer.WriteLine("5 0 obj");
            writer.WriteLine($"<< /Length {content.Length} >>");
            writer.WriteLine("stream");
            writer.Flush();
            stream.Write(content, 0, content.Length);
            writer.WriteLine();
            writer.WriteLine("endstream");
            writer.WriteLine("endobj");
            writer.Flush();

            var xrefPosition = stream.Position;
            writer.WriteLine("xref");
            writer.WriteLine($"0 {offsets.Count + 1}");
            writer.WriteLine("0000000000 65535 f ");
            foreach (var offset in offsets)
            {
                writer.WriteLine($"{offset:D10} 00000 n ");
            }

            writer.WriteLine("trailer");
            writer.WriteLine($"<< /Size {offsets.Count + 1} /Root 1 0 R >>");
            writer.WriteLine("startxref");
            writer.WriteLine(xrefPosition);
            writer.WriteLine("%%EOF");
            writer.Flush();

            return stream.ToArray();
        }

        private static string EscapeCsv(string input)
        {
            var safe = input.Replace("\"", "\"\"");
            return $"\"{safe}\"";
        }

        private static string XmlEscape(string input) =>
            System.Security.SecurityElement.Escape(input) ?? string.Empty;

        private static string EscapePdfText(string input) =>
            input.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

        private static void WriteEntry(ZipArchive archive, string path, string content)
        {
            var entry = archive.CreateEntry(path);
            using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
            writer.Write(content);
        }
    }
}
