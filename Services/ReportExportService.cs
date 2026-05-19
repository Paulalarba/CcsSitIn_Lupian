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
            var allRows = rows.ToList();
            var contentBuilder = new StringBuilder();
            
            // PDF Setup
            contentBuilder.AppendLine("BT");
            contentBuilder.AppendLine("/F1 16 Tf"); 
            contentBuilder.AppendLine("50 760 Td");
            contentBuilder.AppendLine($"({EscapePdfText(title)}) Tj");
            contentBuilder.AppendLine("ET");

            // Meta Info
            contentBuilder.AppendLine("BT");
            contentBuilder.AppendLine("/F1 10 Tf");
            contentBuilder.AppendLine("50 740 Td");
            contentBuilder.AppendLine($"(Generated on: {DateTime.Now:MMM dd, yyyy HH:mm}) Tj");
            contentBuilder.AppendLine("ET");

            // Table constants
            float startX = 50;
            float startY = 710;
            float rowHeight = 22;
            float[] columnWidths = { 70, 110, 50, 100, 80, 80, 50 }; 
            float totalWidth = columnWidths.Sum();

            // Render Rows
            float currentY = startY;
            for (int i = 0; i < allRows.Count; i++)
            {
                var row = allRows[i];
                bool isHeader = (i == 0);

                // Draw background for header
                if (isHeader)
                {
                    contentBuilder.AppendLine("0.9 g"); 
                    contentBuilder.AppendLine($"{startX} {currentY - rowHeight + 4} {totalWidth} {rowHeight} re f");
                    contentBuilder.AppendLine("0 g"); 
                }

                // Render Text in Cells
                float currentX = startX + 5; 
                for (int j = 0; j < Math.Min(row.Length, columnWidths.Length); j++)
                {
                    contentBuilder.AppendLine("BT");
                    contentBuilder.AppendLine(isHeader ? "/F1 9 Tf" : "/F1 8 Tf");
                    contentBuilder.AppendLine($"{currentX} {currentY - 12} Td"); // Position for this cell
                    
                    string text = TruncatePdfText(row[j], columnWidths[j]);
                    contentBuilder.AppendLine($"({EscapePdfText(text)}) Tj");
                    contentBuilder.AppendLine("ET");
                    
                    currentX += columnWidths[j]; // Move to next column start
                }

                // Draw Horizontal Line
                contentBuilder.AppendLine("0.8 w");
                contentBuilder.AppendLine($"{startX} {currentY - rowHeight + 4} m {startX + totalWidth} {currentY - rowHeight + 4} l S");

                currentY -= rowHeight;
                if (currentY < 60) break; // Leave space for footer
            }

            // Draw Vertical Lines
            contentBuilder.AppendLine("0.8 w");
            float vX = startX;
            for (int j = 0; j <= columnWidths.Length; j++)
            {
                contentBuilder.AppendLine($"{vX} {startY + 4} m {vX} {currentY + rowHeight + 4} l S");
                if (j < columnWidths.Length) vX += columnWidths[j];
            }

            // Footer
            contentBuilder.AppendLine("BT");
            contentBuilder.AppendLine("/F1 9 Tf");
            contentBuilder.AppendLine($"50 40 Td");
            contentBuilder.AppendLine($"(Total Records: {allRows.Count - 1} | Page 1 of 1) Tj");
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

        private static string TruncatePdfText(string text, float width)
        {
            int maxChars = (int)(width / 5); // Rough estimate for Helvetica
            if (text.Length > maxChars) return text.Substring(0, maxChars - 3) + "...";
            return text;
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
