using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace TesthousApp
{
    public static class PdfReportGenerator
    {
        private const string ReportTitle = "FINISHED GOODS TRANSFER REPORT";

        public static void GeneratePdf(IEnumerable items, string filePath, string shiftText)
        {
            try
            {
                // Set community license for QuestPDF
                QuestPDF.Settings.License = LicenseType.Community;

                var now = DateTime.Now;
                var reportNo = $"TR{now:yyyyMMddHHmm}";
                var logoBytes = TryLoadLogoBytes();

                Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4.Landscape());
                        page.Margin(12);

                        page.Content().Column(column =>
                        {
                            column.Item().LineHorizontal(0.8f).LineColor("#9CA3AF");

                            column.Item().Row(row =>
                            {
                                row.ConstantItem(92).Height(72).PaddingTop(4).Border(1).BorderColor("#C8CDD3").AlignCenter().AlignMiddle().Element(cell =>
                                {
                                    if (logoBytes != null)
                                    {
                                        cell.Image(logoBytes).FitArea();
                                    }
                                });

                                row.RelativeItem().PaddingLeft(10).PaddingTop(8).Column(col =>
                                {
                                    col.Item().Text("METAL FABRICATORS OF ZAMBIA PLC").FontSize(19).Bold();
                                    col.Item().PaddingTop(2).Text("UNCONTROLLED DOCUMENT WHEN PRINTED ON HARDCOPY -").FontSize(11).FontColor("#C0392B");
                                    col.Item().Text("VERIFY AGAINST ELECTRONIC MEDIA PRIOR TO USE").FontSize(11).FontColor("#C0392B");
                                });

                                row.ConstantItem(210).PaddingTop(2).AlignRight().Column(col =>
                                {
                                    col.Item().AlignRight().Text("Doc No: TEQCRP01").FontSize(9f);
                                });
                            });

                            column.Item().PaddingTop(8).Background("#E8ECF1").PaddingVertical(6).PaddingHorizontal(8).Row(row =>
                            {
                                row.ConstantItem(185).Row(meta =>
                                {
                                    meta.RelativeItem().Column(col =>
                                    {
                                        col.Item().Text("REPORT No").FontSize(8f).FontColor("#6B7280");
                                        col.Item().Text(reportNo).SemiBold().FontSize(10f).FontColor("#374151");
                                    });
                                });

                                row.RelativeItem().AlignMiddle().Border(1).BorderColor("#8F9CAC").PaddingVertical(3).AlignCenter().Text(ReportTitle).SemiBold().FontSize(15f).FontColor("#5B6472");

                                row.ConstantItem(230).AlignRight().AlignMiddle().Text($"{now:dddd, dd MMMM yyyy}").SemiBold().FontSize(10f).FontColor("#4B5563");
                            });

                            column.Item().PaddingTop(4).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1.4f);  // OrderName
                                    columns.RelativeColumn(4.3f);  // Product
                                    columns.RelativeColumn(1.7f);  // DrumNo
                                    columns.RelativeColumn(0.9f);  // QtyUnits
                                    columns.RelativeColumn(0.9f);  // Gross
                                    columns.RelativeColumn(0.9f);  // Tare
                                    columns.RelativeColumn(0.9f);  // Nett
                                    columns.RelativeColumn(1.0f);  // ProdSpec
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Background("#E4E8ED").Padding(4).Text("OrderName").SemiBold().FontSize(8f).FontColor("#6B7280");
                                    header.Cell().Background("#E4E8ED").Padding(4).Text("Product").SemiBold().FontSize(8f).FontColor("#6B7280");
                                    header.Cell().Background("#E4E8ED").Padding(4).Text("DrumNo").SemiBold().FontSize(8f).FontColor("#6B7280");
                                    header.Cell().Background("#E4E8ED").Padding(4).AlignCenter().Text("QtyUnits").SemiBold().FontSize(8f).FontColor("#6B7280");
                                    header.Cell().Background("#E4E8ED").Padding(4).AlignCenter().Text("Gross").SemiBold().FontSize(8f).FontColor("#6B7280");
                                    header.Cell().Background("#E4E8ED").Padding(4).AlignCenter().Text("Tare").SemiBold().FontSize(8f).FontColor("#6B7280");
                                    header.Cell().Background("#E4E8ED").Padding(4).AlignCenter().Text("Nett").SemiBold().FontSize(8f).FontColor("#6B7280");
                                    header.Cell().Background("#E4E8ED").Padding(4).AlignCenter().Text("ProdSpec").SemiBold().FontSize(8f).FontColor("#6B7280");
                                });

                                int rowIndex = 0;
                                if (items != null)
                                {
                                    foreach (var obj in items)
                                    {
                                        if (obj is TransferItem item)
                                        {
                                            string background = rowIndex % 2 == 0 ? "#F3F4F6" : "#ECEDEF";
                                            string qtyUnits = string.IsNullOrWhiteSpace(item.Unit)
                                                ? item.Qty ?? string.Empty
                                                : $"{item.Qty ?? string.Empty} {item.Unit}";

                                            table.Cell().Background(background).PaddingVertical(4).PaddingHorizontal(4).Text(item.OrderName ?? string.Empty).FontSize(9f).FontColor("#334155");
                                            table.Cell().Background(background).PaddingVertical(4).PaddingHorizontal(4).Text(GetProductDisplayText(item)).FontSize(9f).FontColor("#334155");
                                            table.Cell().Background(background).PaddingVertical(4).PaddingHorizontal(4).Text(item.DrumNo ?? string.Empty).FontSize(9f).FontColor("#334155");
                                            table.Cell().Background(background).PaddingVertical(4).PaddingHorizontal(4).AlignCenter().Text(qtyUnits).FontSize(9f).FontColor("#334155");
                                            table.Cell().Background(background).PaddingVertical(4).PaddingHorizontal(4).AlignCenter().Text(item.Gross ?? string.Empty).FontSize(9f).FontColor("#334155");
                                            table.Cell().Background(background).PaddingVertical(4).PaddingHorizontal(4).AlignCenter().Text(item.Tare ?? string.Empty).FontSize(9f).FontColor("#334155");
                                            table.Cell().Background(background).PaddingVertical(4).PaddingHorizontal(4).AlignCenter().Text(item.Nett ?? string.Empty).FontSize(9f).FontColor("#334155");
                                            table.Cell().Background(background).PaddingVertical(4).PaddingHorizontal(4).AlignCenter().Text(item.ProdSpec ?? string.Empty).FontSize(9f).FontColor("#334155");

                                            rowIndex++;
                                        }
                                    }
                                }
                            });

                            column.Item().PaddingTop(14).AlignRight().Column(col =>
                            {
                                col.Item().Text("Prepared by: .......................................................").FontSize(8.5f).FontColor("#6B7280");
                                col.Item().PaddingTop(8).Text("Checked By: .......................................................").FontSize(8.5f).FontColor("#6B7280");
                            });
                        });

                        page.Footer().PaddingTop(6).Column(col =>
                        {
                            col.Item().LineHorizontal(1).LineColor("#111827");
                            col.Item().PaddingTop(6).Row(row =>
                            {
                                row.RelativeItem().Text("TEQCRP01 Finished Goods Transfer Report (2.0)").FontSize(8f).FontColor("#6B7280");
                                row.RelativeItem().AlignCenter().Text($"Date: {now:MMM dd yyyy}").FontSize(8f).FontColor("#6B7280");
                                row.RelativeItem().AlignRight().Text(text =>
                                {
                                    text.Span("Page ").FontSize(8f).FontColor("#92400E");
                                    text.CurrentPageNumber().FontSize(8f).FontColor("#92400E");
                                    text.Span(" of ").FontSize(8f).FontColor("#92400E");
                                    text.TotalPages().FontSize(8f).FontColor("#92400E");
                                });
                            });
                        });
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

            preview.AppendLine("METAL FABRICATORS OF ZAMBIA PLC");
            preview.AppendLine(ReportTitle);
            preview.AppendLine();
            preview.AppendLine($"Report: {shiftText}");
            preview.AppendLine($"Generated: {now:yyyy-MM-dd HH:mm:ss}");
            preview.AppendLine();
            preview.AppendLine($"{"OrderName",-15} {"Product",-55} {"DrumNo",-15} {"Qty",-8} {"Unit",-8} {"Gross",-8} {"Tare",-8} {"Nett",-8} {"ProdSpec",-12}");
            preview.AppendLine(new string('=', 150));

            if (items != null)
            {
                foreach (var obj in items)
                {
                    if (obj is TransferItem item)
                    {
                        preview.AppendLine($"{(item.OrderName ?? string.Empty),-15} {GetProductDisplayText(item),-55} {(item.DrumNo ?? string.Empty),-15} {(item.Qty ?? string.Empty),-8} {(item.Unit ?? string.Empty),-8} {(item.Gross ?? string.Empty),-8} {(item.Tare ?? string.Empty),-8} {(item.Nett ?? string.Empty),-8} {(item.ProdSpec ?? string.Empty),-12}");
                    }
                }
            }

            return preview.ToString();
        }

        private static string GetProductDisplayText(TransferItem item)
        {
            if (item == null)
                return string.Empty;

            var code = item.ProdCode ?? string.Empty;
            var size = item.ProdSize ?? string.Empty;

            if (string.IsNullOrWhiteSpace(size))
                return code;

            if (string.IsNullOrWhiteSpace(code))
                return size;

            return $"{code} - {size}";
        }

        private static byte[] TryLoadLogoBytes()
        {
            string[] candidatePaths =
            {
                Path.Combine(AppContext.BaseDirectory, "Assets", "logo.jpeg"),
                Path.Combine(AppContext.BaseDirectory, "Assets", "logo.jpg"),
                Path.Combine(AppContext.BaseDirectory, "Assets", "logo.png"),
                Path.Combine(AppContext.BaseDirectory, "Assets", "Logo.jpeg"),
                Path.Combine(AppContext.BaseDirectory, "Assets", "Logo.jpg"),
                Path.Combine(AppContext.BaseDirectory, "Assets", "Logo.png"),
                Path.Combine(AppContext.BaseDirectory, "Assets", "zamefa-logo.jpeg"),
                Path.Combine(AppContext.BaseDirectory, "Assets", "zamefa-logo.jpg"),
                Path.Combine(AppContext.BaseDirectory, "Assets", "zamefa2.png")
            };

            string existingPath = candidatePaths.FirstOrDefault(File.Exists);
            if (string.IsNullOrWhiteSpace(existingPath))
            {
                return null;
            }

            try
            {
                return File.ReadAllBytes(existingPath);
            }
            catch
            {
                return null;
            }
        }
    }
}
