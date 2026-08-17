using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using TesthousApp.Models;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace TesthousApp
{
    public partial class TransferItemsWindow : Window
    {
        private List<Transfer> _items;
        private Transfer _summary;

        public TransferItemsWindow(Transfer summary, IEnumerable<Transfer> items)
        {
            InitializeComponent();
            _summary = summary;
            _items = new List<Transfer>(items ?? new List<Transfer>());

            var transferIdText = summary == null || summary.Id == System.Guid.Empty
                ? "N/A"
                : summary.Id.ToString();

            HeaderTextBlock.Text = $"Items for Order: {summary?.OrderName ?? "N/A"} | Transfer ID: {transferIdText} | Txn: {summary?.TransactionNumber ?? "N/A"} | Shift: {summary?.Shift ?? "N/A"}";
            ItemsGrid.ItemsSource = new ObservableCollection<Transfer>(_items);
          
            StatusLabel.Text = $"Showing {_items.Count} transfer item(s)";
        }

       private async void ReprintButton_Click(object sender, RoutedEventArgs e)
{
    try
    {
        ReprintButton.IsEnabled = false;
        ReprintButton.Content = "⏳  Generating...";

        string pdfPath = Path.Combine(Path.GetTempPath(), $"TransferReprint_{DateTime.Now:yyyyMMddHHmmss}.pdf");

        // Build the shift text the same way the main report does
        string shiftText = _summary?.Shift ?? "N/A";

        // Convert Transfer items to TransferItem (what PdfReportGenerator expects)
        var transferItems = _items.Select(t => new TransferItem
        {
            OrderName        = t.OrderName,
            ProdCode         = t.ProdCode,
            ProdSize         = t.ProductSize,
            DrumNo           = t.DrumNo,
            Qty              = t.Qty,
            Unit             = t.Unit,
            Gross            = t.Gross,
            Tare             = t.Tare,
            Nett             = t.Nett,
            ProdSpec         = t.ProdSpec,
        }).ToList();

        await Task.Run(() => PdfReportGenerator.GeneratePdf(transferItems, pdfPath, shiftText));

        // Open the PDF for printing
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName        = pdfPath,
            UseShellExecute = true
        });
    }
    catch (Exception ex)
    {
        MessageBox.Show($"Error generating reprint: {ex.Message}", "Reprint Error",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }
    finally
    {
        ReprintButton.IsEnabled = true;
        ReprintButton.Content   = "🖨  Reprint";
    }
}
        private FlowDocument BuildPrintDocument()
        {
            var doc = new FlowDocument
            {
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 11,
                PagePadding = new Thickness(40),
                ColumnWidth = double.MaxValue   // single-column layout
            };

            // ── Title block ──────────────────────────────────────────────
            doc.Blocks.Add(new Paragraph(new Run("Transfer Report"))
            {
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.Black,
                Margin = new Thickness(0, 0, 0, 4)
            });

            var transferIdText = _summary == null || _summary.Id == Guid.Empty
                ? "N/A" : _summary.Id.ToString();

            doc.Blocks.Add(new Paragraph(
                new Run($"Order: {_summary?.OrderName ?? "N/A"}   |   " +
                        $"Transfer ID: {transferIdText}   |   " +
                        $"Txn: {_summary?.TransactionNumber ?? "N/A"}   |   " +
                        $"Shift: {_summary?.Shift ?? "N/A"}   |   " +
                        $"Printed: {DateTime.Now:yyyy-MM-dd HH:mm}"))
            {
                FontSize = 10,
                Foreground = Brushes.DimGray,
                Margin = new Thickness(0, 0, 0, 14)
            });

            // ── Table ────────────────────────────────────────────────────
            var table = new Table { CellSpacing = 0, BorderThickness = new Thickness(0) };

            // Column widths (points) – roughly mirror the DataGrid widths
            int[] colWidths = { 130, 110, 60, 45, 50, 55, 55, 55, 65, 90, 55, 80 };
            foreach (var w in colWidths)
                table.Columns.Add(new TableColumn { Width = new GridLength(w) });

            var rowGroup = new TableRowGroup();
            table.RowGroups.Add(rowGroup);

            // Header row
            string[] headers = { "Order Name", "Product", "Drum No", "Qty", "Unit",
                                  "Gross", "Tare", "Nett", "Spec", "Txn Number", "Shift", "Date" };
            var headerRow = new TableRow { Background = new SolidColorBrush(Color.FromRgb(26, 26, 26)) };
            foreach (var h in headers)
            {
                headerRow.Cells.Add(new TableCell(new Paragraph(new Run(h))
                {
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Brushes.White,
                    FontSize = 10,
                    Margin = new Thickness(6, 4, 6, 4)
                }));
            }
            rowGroup.Rows.Add(headerRow);

            // Data rows
            bool alt = false;
            foreach (var item in _items)
            {
                var bg = alt
                    ? new SolidColorBrush(Color.FromRgb(248, 250, 252))
                    : Brushes.White;
                alt = !alt;

                var row = new TableRow { Background = bg };

                void AddCell(string text)
                {
                    row.Cells.Add(new TableCell(new Paragraph(new Run(text ?? ""))
                    {
                        Margin = new Thickness(6, 3, 6, 3),
                        Foreground = Brushes.Black,
                        FontSize = 10
                    }));
                }

                AddCell(item.OrderName);
                AddCell(item.ProductDisplay);
                AddCell(item.DrumNo);
                AddCell(item.Qty?.ToString());
                AddCell(item.Unit);
                AddCell(item.Gross?.ToString());
                AddCell(item.Tare?.ToString());
                AddCell(item.Nett?.ToString());
                AddCell(item.ProdSpec);
                AddCell(item.TransactionNumber);
                AddCell(item.Shift);
                AddCell(item.TransferDate);

                rowGroup.Rows.Add(row);
            }

            doc.Blocks.Add(table);

            // ── Footer ───────────────────────────────────────────────────
            doc.Blocks.Add(new Paragraph(
                new Run($"Total records: {_items.Count}"))
            {
                FontSize = 10,
                Foreground = Brushes.DimGray,
                Margin = new Thickness(0, 10, 0, 0)
            });

            return doc;
        }

    }
}
