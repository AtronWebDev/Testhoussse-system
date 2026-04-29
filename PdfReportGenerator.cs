using System;
using System.Collections;
using System.IO;
using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace TesthousApp
{
    public static class PdfReportGenerator
    {
        public static void GeneratePdf(IEnumerable items, string filePath, string shiftText)
        {
            try
            {
                // Set community license for QuestPDF
                QuestPDF.Settings.License = LicenseType.Community;

                var now = DateTime.Now;

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4.Landscape());
                        page.Margin(15);

                        page.Content().Column(column =>
                        {
                            // Company header section
                            column.Item().Row(row =>
                            {
                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().Text("TESTHOUSSSE SYSTEM").FontSize(14).Bold();
                                    col.Item().Text("FINISHED GOODS TRANSFER REPORT").FontSize(11).Bold();
                                });
                                row.RelativeItem().AlignRight().Column(col =>
                                {
                                    col.Item().AlignRight().Text($"Doc No: TST-{now:yyyyMMdd}").FontSize(9f);
                                    col.Item().AlignRight().Text($"Date: {now:dddd, dd MMMM yyyy}").FontSize(9f);
                                });
                            });

                            column.Item().Padding(8).Row(row =>
                            {
                                row.RelativeItem().Text($"Report: {shiftText}").FontSize(9f);
                                row.RelativeItem().AlignRight().Text($"Generated: {now:HH:mm:ss}").FontSize(9f);
                            });

                            column.Item().Table(table =>
                            {
                                // Define columns with proper proportions for landscape
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1.6f);  // OrderName
                                    columns.RelativeColumn(3.0f);  // ProdCode
                                    columns.RelativeColumn(1.3f);  // DrumNo
                                    columns.RelativeColumn(0.8f);  // Qty
                                    columns.RelativeColumn(0.8f);  // Unit
                                    columns.RelativeColumn(0.7f);  // Gross
                                    columns.RelativeColumn(0.7f);  // Tare
                                    columns.RelativeColumn(0.7f);  // Nett
                                    columns.RelativeColumn(1.0f);  // ProdSpec
                                });

                                // Header row with background
                                table.Header(header =>
                                {
                                    header.Cell().Background("D3D3D3").Padding(3).AlignCenter().AlignMiddle().Column(col => col.Item().Text("OrderName").Bold().FontSize(8f));
                                    header.Cell().Background("D3D3D3").Padding(3).AlignCenter().AlignMiddle().Column(col => col.Item().Text("Product Code").Bold().FontSize(8f));
                                    header.Cell().Background("D3D3D3").Padding(3).AlignCenter().AlignMiddle().Column(col => col.Item().Text("Drum No").Bold().FontSize(8f));
                                    header.Cell().Background("D3D3D3").Padding(3).AlignCenter().AlignMiddle().Column(col => col.Item().Text("Qty").Bold().FontSize(8f));
                                    header.Cell().Background("D3D3D3").Padding(3).AlignCenter().AlignMiddle().Column(col => col.Item().Text("Unit").Bold().FontSize(8f));
                                    header.Cell().Background("D3D3D3").Padding(3).AlignCenter().AlignMiddle().Column(col => col.Item().Text("Gross").Bold().FontSize(8f));
                                    header.Cell().Background("D3D3D3").Padding(3).AlignCenter().AlignMiddle().Column(col => col.Item().Text("Tare").Bold().FontSize(8f));
                                    header.Cell().Background("D3D3D3").Padding(3).AlignCenter().AlignMiddle().Column(col => col.Item().Text("Nett").Bold().FontSize(8f));
                                    header.Cell().Background("D3D3D3").Padding(3).AlignCenter().AlignMiddle().Column(col => col.Item().Text("ProdSpec").Bold().FontSize(8f));
                                });

                                // Data rows
                                if (items != null)
                                {
                                    foreach (var obj in items)
                                    {
                                        if (obj is TransferItem item)
                                        {
                                            table.Cell().Padding(2).BorderBottom(0.5f).Column(col => col.Item().Text(item.OrderName ?? string.Empty).FontSize(7.5f));
                                            table.Cell().Padding(2).BorderBottom(0.5f).Column(col => col.Item().Text(item.ProdCode ?? string.Empty).FontSize(7.5f));
                                            table.Cell().Padding(2).BorderBottom(0.5f).Column(col => col.Item().Text(item.DrumNo ?? string.Empty).FontSize(7.5f));
                                            table.Cell().Padding(2).BorderBottom(0.5f).AlignCenter().Column(col => col.Item().Text(item.Qty ?? string.Empty).FontSize(7.5f));
                                            table.Cell().Padding(2).BorderBottom(0.5f).AlignCenter().Column(col => col.Item().Text(item.Unit ?? string.Empty).FontSize(7.5f));
                                            table.Cell().Padding(2).BorderBottom(0.5f).AlignCenter().Column(col => col.Item().Text(item.Gross ?? string.Empty).FontSize(7.5f));
                                            table.Cell().Padding(2).BorderBottom(0.5f).AlignCenter().Column(col => col.Item().Text(item.Tare ?? string.Empty).FontSize(7.5f));
                                            table.Cell().Padding(2).BorderBottom(0.5f).AlignCenter().Column(col => col.Item().Text(item.Nett ?? string.Empty).FontSize(7.5f));
                                            table.Cell().Padding(2).BorderBottom(0.5f).AlignCenter().Column(col => col.Item().Text(item.ProdSpec ?? string.Empty).FontSize(7.5f));
                                        }
                                    }
                                }
                            });

                            column.Item().Padding(10).Text("End of Report").FontSize(8f);
                        });

                        page.Footer().AlignCenter().Text($"Page 1 - {now:yyyy-MM-dd}").FontSize(7f);
                    });
                }).GeneratePdf(filePath);
            }
            catch (Exception ex)
            {
                throw new Exception($"PDF generation failed: {ex.Message}", ex);
            }
        }

        public static string BuildPreviewText(IEnumerable items, string shiftText)
        {
            var now = DateTime.Now;
            var preview = new StringBuilder();

            preview.AppendLine("TESTHOUSSSE SYSTEM");
            preview.AppendLine("FINISHED GOODS TRANSFER REPORT");
            preview.AppendLine();
            preview.AppendLine($"Shift: {shiftText}");
            preview.AppendLine($"Generated: {now:yyyy-MM-dd HH:mm:ss}");
            preview.AppendLine();
            preview.AppendLine($"{"OrderName",-15} {"ProdCode",-35} {"DrumNo",-15} {"Qty",-8} {"Unit",-8} {"Gross",-8} {"Tare",-8} {"Nett",-8} {"ProdSpec",-12}");
            preview.AppendLine(new string('=', 130));

            if (items != null)
            {
                foreach (var obj in items)
                {
                    if (obj is TransferItem item)
                    {
                        preview.AppendLine($"{(item.OrderName ?? string.Empty),-15} {(item.ProdCode ?? string.Empty),-35} {(item.DrumNo ?? string.Empty),-15} {(item.Qty ?? string.Empty),-8} {(item.Unit ?? string.Empty),-8} {(item.Gross ?? string.Empty),-8} {(item.Tare ?? string.Empty),-8} {(item.Nett ?? string.Empty),-8} {(item.ProdSpec ?? string.Empty),-12}");
                    }
                }
            }

            return preview.ToString();
        }
    }
}
