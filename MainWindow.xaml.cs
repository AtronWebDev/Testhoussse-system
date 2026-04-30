using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using TesthousApp.Data;
using TesthousApp.Models;

namespace TesthousApp
{
    public partial class MainWindow : Window
    {
        private TransferService _transferService;
        private string _currentUserId;
        private readonly List<TransferItem> _pendingTransferItems = new List<TransferItem>();
        private TransferItem _selectedReportItem;

        public MainWindow(string currentUserId = null)
        {
            try
            {
                InitializeComponent();
                ApplyWindowIcon();
                _transferService = App.ServiceProvider.GetService(typeof(TransferService)) as TransferService;
                _currentUserId = currentUserId;
                SetShiftTime();
                ConfigureHeaderBackground();
                
                // Initialize ProdCode dropdown columns immediately to prevent binding freeze
                InitializeDropdowns();
                
                // Initialize with empty input row
                TorrentsGrid.ItemsSource = new ObservableCollection<TransferItem> { CreateEmptyInputRow() };
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error initializing MainWindow: {ex.Message}\n\n{ex.StackTrace}", "Initialization Error", MessageBoxButton.OK, MessageBoxImage.Error);
                throw;
            }
        }

        private void ApplyWindowIcon()
        {
            try
            {
                string[] candidatePaths =
                {
                    Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico"),
                    Path.Combine(AppContext.BaseDirectory, "Assets", "logo.ico")
                };

                string iconPath = candidatePaths.FirstOrDefault(File.Exists);
                if (string.IsNullOrWhiteSpace(iconPath))
                {
                    return;
                }

                Icon = BitmapFrame.Create(new Uri(iconPath, UriKind.Absolute));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Unable to apply window icon: {ex.Message}");
            }
        }

        private void InitializeDropdowns()
        {
            try
            {
                // Initialize ProdCode column with empty list to prevent null binding issues
                var prodCodeColumn = TorrentsGrid.Columns.FirstOrDefault(c => c.Header?.ToString() == "ProdCode") as DataGridComboBoxColumn;
                if (prodCodeColumn != null)
                {
                    prodCodeColumn.ItemsSource = Array.Empty<string>();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error initializing dropdowns: {ex.Message}");
            }
        }

        private void SetShiftTime()
        {
            int hour = DateTime.Now.Hour;
            string shift;

            if (hour >= 6 && hour < 12)
                shift = "shift: morning";
            else if (hour >= 12 && hour < 18)
                shift = "shift: afternoon";
            else
                shift = "shift: night";

            ShiftTimeBlock.Text = shift;
        }

        private void ConfigureHeaderBackground()
        {
            try
            {
                string configuredPath = ResolveHeaderImagePathSetting();
                if (string.IsNullOrWhiteSpace(configuredPath))
                {
                    return;
                }

                string resolvedPath = configuredPath;
                if (!Path.IsPathRooted(resolvedPath))
                {
                    resolvedPath = Path.Combine(AppContext.BaseDirectory, resolvedPath);
                }

                if (!File.Exists(resolvedPath))
                {
                    System.Diagnostics.Debug.WriteLine($"Header image not found at '{resolvedPath}'.");
                    return;
                }

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(resolvedPath, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();

                HeaderBackgroundImage.Source = bitmap;
                HeaderBackgroundImage.Visibility = Visibility.Visible;
                HeaderImageOverlay.Visibility = Visibility.Visible;
                HeaderBar.Background = Brushes.Transparent;
                PrintButton.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x80, 0x00, 0x00, 0x00));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load header image: {ex.Message}");
                HeaderBar.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x00, 0x78, 0xD4));
            }
        }

        private static TransferItem CreateEmptyInputRow()
        {
            return new TransferItem
            {
                OrderName = "",
                ProdCode = "",
                DrumNo = "",
                Qty = "",
                Unit = "",
                Gross = "",
                Tare = "",
                Nett = "",
                ProdSpec = "",
                TransferDate = ""
            };
        }

        private TransferItem GetInputRow()
        {
            if (TorrentsGrid.ItemsSource is not ObservableCollection<TransferItem> inputCollection)
            {
                inputCollection = new ObservableCollection<TransferItem> { CreateEmptyInputRow() };
                TorrentsGrid.ItemsSource = inputCollection;
            }

            if (inputCollection.Count == 0)
            {
                inputCollection.Add(CreateEmptyInputRow());
            }

            return inputCollection[0];
        }

        private void PopulateInputRowFromReportItem(TransferItem source)
        {
            var inputRow = GetInputRow();

            if (source == null)
            {
                inputRow.OrderName = "";
                inputRow.ProdCode = "";
                inputRow.DrumNo = "";
                inputRow.Qty = "";
                inputRow.Unit = "";
                inputRow.Gross = "";
                inputRow.Tare = "";
                inputRow.Nett = "";
                inputRow.ProdSpec = "";
                inputRow.TransferDate = "";
                inputRow.TestHouseId = 0;
                inputRow.TransactionNumber = "";
                inputRow.Shift = "";
                return;
            }

            inputRow.OrderName = source.OrderName ?? "";
            inputRow.ProdCode = source.ProdCode ?? "";
            inputRow.DrumNo = source.DrumNo ?? "";
            inputRow.Qty = source.Qty ?? "";
            inputRow.Unit = source.Unit ?? "";
            inputRow.Gross = source.Gross ?? "";
            inputRow.Tare = source.Tare ?? "";
            inputRow.Nett = source.Nett ?? "";
            inputRow.ProdSpec = source.ProdSpec ?? "";
            inputRow.TransferDate = source.TransferDate ?? "";
            inputRow.TestHouseId = source.TestHouseId;
            inputRow.TransactionNumber = source.TransactionNumber ?? "";
            inputRow.Shift = source.Shift ?? "";
        }

        private static TransferItem CloneTransferItem(TransferItem source)
        {
            if (source == null)
                return null;

            return new TransferItem
            {
                TestHouseId = source.TestHouseId,
                OrderName = source.OrderName,
                TransactionNumber = source.TransactionNumber,
                Shift = source.Shift,
                ProdCode = source.ProdCode,
                DrumNo = source.DrumNo,
                Qty = source.Qty,
                Unit = source.Unit,
                Gross = source.Gross,
                Tare = source.Tare,
                Nett = source.Nett,
                ProdSpec = source.ProdSpec,
                TransferDate = source.TransferDate
            };
        }

        private string ResolveHeaderImagePathSetting()
        {
            string configuredPath = System.Configuration.ConfigurationManager.AppSettings["UI:HeaderImagePath"];
            if (!string.IsNullOrWhiteSpace(configuredPath))
            {
                return configuredPath.Trim();
            }

            foreach (var configPath in GetConfigCandidatePaths())
            {
                var value = TryReadAppSettingFromConfigFile(configPath, "UI:HeaderImagePath");
                if (!string.IsNullOrWhiteSpace(value))
                {
                    System.Diagnostics.Debug.WriteLine($"Loaded UI:HeaderImagePath from '{configPath}'.");
                    return value.Trim();
                }
            }

            return string.Empty;
        }

        private static string[] GetConfigCandidatePaths()
        {
            string assemblyName = System.Reflection.Assembly.GetExecutingAssembly().GetName().Name ?? "TesthousApp";
            return new[]
            {
                Path.Combine(AppContext.BaseDirectory, $"{assemblyName}.exe.config"),
                Path.Combine(AppContext.BaseDirectory, $"{assemblyName}.dll.config")
            };
        }

        private static string TryReadAppSettingFromConfigFile(string configPath, string key)
        {
            try
            {
                if (!File.Exists(configPath))
                {
                    return string.Empty;
                }

                var doc = XDocument.Load(configPath);
                var value = doc
                    .Descendants("appSettings")
                    .Elements("add")
                    .FirstOrDefault(node => string.Equals((string)node.Attribute("key"), key, StringComparison.OrdinalIgnoreCase))
                    ?.Attribute("value")
                    ?.Value;

                return value ?? string.Empty;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Unable to read app setting '{key}' from '{configPath}': {ex.Message}");
                return string.Empty;
            }
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadSecondReadingsAsync();
        }

        private async System.Threading.Tasks.Task LoadSecondReadingsAsync()
        {
            try
            {
                if (_transferService == null)
                    return;

                var transfers = await _transferService.GetSecondReadingsNotInTransfersAsync();
                var activeIds = transfers.Select(t => t.Id).ToHashSet();
                _pendingTransferItems.RemoveAll(item => item == null || !activeIds.Contains(item.TestHouseId));
                var pendingIds = _pendingTransferItems.Select(item => item.TestHouseId).ToHashSet();
                
                var items = new ObservableCollection<TransferItem>(
                    transfers
                        .Where(transfer => !pendingIds.Contains(transfer.Id))
                        .Select(transfer => new TransferItem
                        {
                            TestHouseId = transfer.Id,
                            OrderName = transfer.OrderName,
                            TransactionNumber = transfer.TransactionNumber,
                            Shift = transfer.Shift,
                            ProdCode = transfer.ProdCode,
                            DrumNo = transfer.DrumNo,
                            Qty = transfer.Qty ?? "",
                            Unit = transfer.Unit ?? "",
                            Gross = transfer.Gross,
                            Tare = transfer.Tare ?? "",
                            Nett = transfer.Nett,
                            ProdSpec = transfer.ProdSpec ?? "",
                            TransferDate = transfer.TransferDate
                        }));

                var prodCodes = transfers
                    .Select(transfer => transfer.ProdCode)
                    .Where(prodCode => !string.IsNullOrWhiteSpace(prodCode))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(prodCode => prodCode)
                    .ToList();

                try
                {
                    var prodCodeColumn = TorrentsGrid.Columns.FirstOrDefault(c => c.Header?.ToString() == "ProdCode") as DataGridComboBoxColumn;
                    if (prodCodeColumn != null)
                    {
                        prodCodeColumn.ItemsSource = prodCodes;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error updating ProdCode dropdown: {ex.Message}");
                }

                System.Diagnostics.Debug.WriteLine($"Setting ReportGrid ItemsSource with {items.Count} items");
                ReportGrid.ItemsSource = items;
                _selectedReportItem = null;
                PopulateInputRowFromReportItem(null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading second readings: {ex.Message}\n\nStackTrace: {ex.StackTrace}", "Data Load Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSampleData()
        {
            try
            {
                // Empty row for input in main table
                var inputRow = new ObservableCollection<TransferItem>
                {
                    new TransferItem 
                    { 
                        OrderName = "", 
                        ProdCode = "", 
                        DrumNo = "", 
                        Qty = "", 
                        Unit = "", 
                        Gross = "", 
                        Tare = "", 
                        Nett = "", 
                        ProdSpec = "", 
                        TransferDate = "" 
                    }
                };

                // Sample data for report grid
                var transfers = new ObservableCollection<TransferItem>
                {
                    new TransferItem 
                    { 
                        OrderName = "MEGATRON", 
                        ProdCode = "351259XLPE 10mm² x 2c PSC/XLPE/PVC/SWJ", 
                        DrumNo = "NGH32693", 
                        Qty = "500", 
                        Unit = "MTR", 
                        Gross = "486", 
                        Tare = "82", 
                        Nett = "404", 
                        ProdSpec = "SANS15", 
                        TransferDate = "2026/04/14" 
                    },
                    new TransferItem 
                    { 
                        OrderName = "MEGATRON", 
                        ProdCode = "351259XLPE 10mm² x 2c PSC/XLPE/PVC/SWJ", 
                        DrumNo = "NGH32694", 
                        Qty = "500", 
                        Unit = "MTR", 
                        Gross = "480", 
                        Tare = "80", 
                        Nett = "400", 
                        ProdSpec = "SANS15", 
                        TransferDate = "2026/04/14" 
                    },
                    new TransferItem 
                    { 
                        OrderName = "EMC", 
                        ProdCode = "351259XLPE 10mm² x 2c PSC/XLPE/PVC/SWJ", 
                        DrumNo = "UNI32786", 
                        Qty = "1000", 
                        Unit = "MTR", 
                        Gross = "914", 
                        Tare = "112", 
                        Nett = "802", 
                        ProdSpec = "SANS15", 
                        TransferDate = "2026/04/14" 
                    },
                    new TransferItem 
                    { 
                        OrderName = "MOPANI", 
                        ProdCode = "354359NH 70mm² x 4c PSC/XLPE/ZHLS/SWJ", 
                        DrumNo = "UNI327259", 
                        Qty = "500", 
                        Unit = "MTR", 
                        Gross = "2610", 
                        Tare = "320", 
                        Nett = "2290", 
                        ProdSpec = "SANS15", 
                        TransferDate = "2026/04/14" 
                    },
                    new TransferItem 
                    { 
                        OrderName = "MOPANI", 
                        ProdCode = "354359NH 70mm² x 4c PSC/XLPE/ZHLS/SWJ", 
                        DrumNo = "UNI327358", 
                        Qty = "500", 
                        Unit = "MTR", 
                        Gross = "2680", 
                        Tare = "330", 
                        Nett = "2350", 
                        ProdSpec = "SANS15", 
                        TransferDate = "2026/04/14" 
                    }
                };

                TorrentsGrid.ItemsSource = inputRow;
                ReportGrid.ItemsSource = transfers;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading sample data: {ex.Message}", "Data Load Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ReportGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Commit any pending edits in the input grid before switching selection
            TorrentsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Cell, true);
            TorrentsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);
            
            _selectedReportItem = ReportGrid.SelectedItem as TransferItem;
            PopulateInputRowFromReportItem(_selectedReportItem);
        }

        private async System.Threading.Tasks.Task SaveSelectedReportItemFromInputRowAsync(TransferItem inputRow)
        {
            if (_selectedReportItem == null || _selectedReportItem.TestHouseId <= 0)
                throw new InvalidOperationException("Select a report row before editing.");

            if (_transferService == null)
                throw new InvalidOperationException("Transfer service is not available.");

            _selectedReportItem.OrderName = inputRow.OrderName;
            _selectedReportItem.ProdCode = inputRow.ProdCode;
            _selectedReportItem.DrumNo = inputRow.DrumNo;
            _selectedReportItem.Qty = inputRow.Qty;
            _selectedReportItem.Unit = inputRow.Unit;
            _selectedReportItem.Gross = inputRow.Gross;
            _selectedReportItem.Tare = inputRow.Tare;
            _selectedReportItem.Nett = inputRow.Nett;
            _selectedReportItem.ProdSpec = inputRow.ProdSpec;
            _selectedReportItem.TransferDate = inputRow.TransferDate;

            var testHouseUpdate = new TestHouse
            {
                OrderNumber = _selectedReportItem.OrderName,
                ProductCode = _selectedReportItem.ProdCode,
                Size = _selectedReportItem.ProdCode,
                DrumNumber = _selectedReportItem.DrumNo,
                Qty = _selectedReportItem.Qty,
                Unit = _selectedReportItem.Unit,
                Mass = double.TryParse(_selectedReportItem.Gross, out var gross) ? gross : (double?)null,
                FirstReadingMass = double.TryParse(_selectedReportItem.Tare, out var tare) ? tare : (double?)null,
                NetMass = double.TryParse(_selectedReportItem.Nett, out var nett) ? nett : (double?)null,
                ProdSpec = _selectedReportItem.ProdSpec,
                UserId = _currentUserId,
                IsTransfered = false
            };

            var updatedRecord = await _transferService.UpdateTestHouseAsync(_selectedReportItem.TestHouseId, testHouseUpdate, _currentUserId);
            if (updatedRecord == null)
                throw new InvalidOperationException("The selected row could not be found in TestHouses.");

            _selectedReportItem.TransactionNumber = updatedRecord.TransactionNumber;
            _selectedReportItem.Shift = updatedRecord.ShiftName;
            _selectedReportItem.TestHouseId = updatedRecord.Id;

            inputRow.TransactionNumber = updatedRecord.TransactionNumber;
            inputRow.Shift = updatedRecord.ShiftName;
            inputRow.TestHouseId = _selectedReportItem.TestHouseId;

            var snapshot = CloneTransferItem(_selectedReportItem);
            var existingIndex = _pendingTransferItems.FindIndex(item => item.TestHouseId == snapshot.TestHouseId);
            if (existingIndex >= 0)
                _pendingTransferItems[existingIndex] = snapshot;
            else
                _pendingTransferItems.Add(snapshot);

            if (ReportGrid.ItemsSource is ObservableCollection<TransferItem> reportCollection)
            {
                reportCollection.Remove(_selectedReportItem);
            }

            _selectedReportItem = null;
            ReportGrid.SelectedItem = null;
            PopulateInputRowFromReportItem(null);
        }

        private async System.Threading.Tasks.Task ExecuteSaveFromInputRowAsync()
        {
            TorrentsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Cell, true);
            TorrentsGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);

            if (_selectedReportItem == null || _selectedReportItem.TestHouseId <= 0)
            {
                MessageBox.Show("Select a row in the Report table first, then edit it from the top row.", "No Row Selected", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var inputRow = GetInputRow();

            try
            {
                await SaveSelectedReportItemFromInputRowAsync(inputRow);
                MessageBox.Show("Record updated successfully.", "Update Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                
                // Clear the top table for the next item
                PopulateInputRowFromReportItem(null);
                
                // Remove the saved item from the report table
                if (ReportGrid.ItemsSource is ObservableCollection<TransferItem> reportItems)
                {
                    reportItems.Remove(_selectedReportItem);
                }
                
                // Clear the selection
                _selectedReportItem = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating record: {ex.Message}", "Update Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void SaveSelectedReport_Click(object sender, RoutedEventArgs e)
        {
            await ExecuteSaveFromInputRowAsync();
        }

        private async void TorrentsGrid_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Return)
            {
                e.Handled = true;
                await ExecuteSaveFromInputRowAsync();
            }
        }

        private void EnterTransfer_Click(object sender, RoutedEventArgs e)
        {
            // Show tables view, hide other panels
            TablesPanel.Visibility = Visibility.Visible;
            SendTransferFormPanel.Visibility = Visibility.Collapsed;
            TransferHistoryPanel.Visibility = Visibility.Collapsed;
        }

        private async void SendTransfer_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await ShowSendTransferAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening Send Transfer: {ex.Message}", "Send Transfer Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LogOut_Click(object sender, RoutedEventArgs e)
        {
            // End any active shift for current user
            EndShiftForCurrentUserAsync();

            // Open login window
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            
            // Close current window
            this.Close();
        }

        private async void EndShiftForCurrentUserAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(_currentUserId) || _transferService == null)
                    return;

                var active = await _transferService.GetActiveShiftLogAsync(_currentUserId);
                if (active != null && active.EndTime == null)
                {
                    active.EndTime = DateTime.Now;
                    await _transferService.UpdateShiftLogAsync(active);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error ending shift: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private void TransferHistory_Click(object sender, RoutedEventArgs e)
        {
            // Show history panel, hide other panels
            TablesPanel.Visibility = Visibility.Collapsed;
            SendTransferFormPanel.Visibility = Visibility.Collapsed;
            TransferHistoryPanel.Visibility = Visibility.Visible;
            
            // Refresh the history data
            if (TransferHistoryPanel != null)
            {
                TransferHistoryPanel.RefreshHistory();
            }
        }

        public void ShowTables()
        {
            // Show tables view, hide send transfer form
            TablesPanel.Visibility = Visibility.Visible;
            SendTransferFormPanel.Visibility = Visibility.Collapsed;
        }

        public async System.Threading.Tasks.Task ShowSendTransferAsync()
        {
            try
            {
                TablesPanel.Visibility = Visibility.Collapsed;
                SendTransferFormPanel.Visibility = Visibility.Visible;
                TransferHistoryPanel.Visibility = Visibility.Collapsed;

                if (SendTransferFormPanel != null)
                {
                    SendTransferFormPanel.LoadEmailHistory();
                    var items = await GetCurrentShiftTransferItemsAsync();
                    var previewText = items.Count == 0
                        ? "No edited items are available for the current shift."
                        : PdfReportGenerator.BuildPreviewText(items, ShiftTimeBlock.Text);
                    SendTransferFormPanel.SetPreview(previewText);
                }
            }
            catch
            {
                TablesPanel.Visibility = Visibility.Visible;
                SendTransferFormPanel.Visibility = Visibility.Collapsed;
                throw;
            }
        }

        public System.Collections.IEnumerable GetReportData()
        {
            return ReportGrid.ItemsSource;
        }

        private async void PrintButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Generate PDF report file
                string pdfPath = await GeneratePdfReportAsync();

                // Open the PDF with default viewer for preview
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
                {
                    FileName = pdfPath,
                    UseShellExecute = true
                });

                MessageBox.Show("Transfer report PDF generated and opened for preview.", "Report Preview", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating report: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public async System.Threading.Tasks.Task<string> GeneratePdfReportAsync()
        {
            string pdfPath = Path.Combine(Path.GetTempPath(), $"TransferReport_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");

            try
            {
                var items = await GetCurrentShiftTransferItemsAsync();
                if (items.Count == 0)
                    throw new InvalidOperationException("There are no edited items for the current shift to print.");
                string shiftText = ShiftTimeBlock.Text;

                PdfReportGenerator.GeneratePdf(items, pdfPath, shiftText);
                return pdfPath;
            }
            catch
            {
                if (File.Exists(pdfPath))
                    File.Delete(pdfPath);
                throw;
            }
        }

        private void GenerateTextReport(string filePath)
        {
            try
            {
                StringBuilder report = new StringBuilder();
                
                // Add title
                report.AppendLine("====================================================");
                report.AppendLine("                    TRANSFER REPORTS");
                report.AppendLine("====================================================");
                report.AppendLine();
                
                // Add timestamp and shift info
                report.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                report.AppendLine($"Shift: {ShiftTimeBlock.Text}");
                report.AppendLine();
                
                // Add header
                report.AppendLine($"{"OrderName",-15} {"ProdCode",-35} {"DrumNo",-15} {"Qty",-8} {"Unit",-8} {"Gross",-8} {"Tare",-8} {"Nett",-8} {"ProdSpec",-12} {"Date",-12}");
                report.AppendLine("====================================================");
                
                // Add data rows
                if (ReportGrid.ItemsSource is System.Collections.IEnumerable items)
                {
                    foreach (TransferItem item in items)
                    {
                        report.AppendLine($"{item.OrderName,-15} {item.ProdCode,-35} {item.DrumNo,-15} {item.Qty,-8} {item.Unit,-8} {item.Gross,-8} {item.Tare,-8} {item.Nett,-8} {item.ProdSpec,-12} {item.TransferDate,-12}");
                    }
                }
                
                report.AppendLine();
                report.AppendLine("====================================================");
                report.AppendLine("End of Report");
                report.AppendLine("====================================================");
                
                File.WriteAllText(filePath, report.ToString());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error creating report: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private System.Threading.Tasks.Task<ObservableCollection<TransferItem>> GetCurrentShiftTransferItemsAsync()
        {
            ReportGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Cell, true);
            ReportGrid.CommitEdit(System.Windows.Controls.DataGridEditingUnit.Row, true);

            var pendingItems = _pendingTransferItems
                .Where(item => item != null && item.TestHouseId > 0)
                .Select(CloneTransferItem)
                .ToList();

            return System.Threading.Tasks.Task.FromResult(new ObservableCollection<TransferItem>(pendingItems));
        }

        public async System.Threading.Tasks.Task CompleteCurrentTransfersAsync()
        {
            if (_transferService == null)
                throw new InvalidOperationException("Transfer service is not available.");

            var items = await GetCurrentShiftTransferItemsAsync();
            var testHouseIds = items
                .Select(item => item.TestHouseId)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (testHouseIds.Count == 0)
                return;

            await _transferService.MarkItemsAsTransferredAndCreateSummaryAsync(testHouseIds, _currentUserId, DateTime.Now);
            _pendingTransferItems.RemoveAll(item => item == null || testHouseIds.Contains(item.TestHouseId));
            await LoadSecondReadingsAsync();
        }

    }

    public class TransferItem : INotifyPropertyChanged
    {
        private int _testHouseId;
        private string _orderName;
        private string _prodCode;
        private string _drumNo;
        private string _qty;
        private string _unit;
        private string _gross;
        private string _tare;
        private string _nett;
        private string _prodSpec;
        private string _transferDate;
        private string _transactionNumber;
        private string _shift;

        public string OrderName
        {
            get => _orderName;
            set { _orderName = value; OnPropertyChanged(nameof(OrderName)); }
        }

        public string ProdCode
        {
            get => _prodCode;
            set { _prodCode = value; OnPropertyChanged(nameof(ProdCode)); }
        }

        public string TransactionNumber
        {
            get => _transactionNumber;
            set { _transactionNumber = value; OnPropertyChanged(nameof(TransactionNumber)); }
        }

        public string Shift
        {
            get => _shift;
            set { _shift = value; OnPropertyChanged(nameof(Shift)); }
        }

        public string DrumNo
        {
            get => _drumNo;
            set { _drumNo = value; OnPropertyChanged(nameof(DrumNo)); }
        }

        public string Qty
        {
            get => _qty;
            set { _qty = value; OnPropertyChanged(nameof(Qty)); }
        }

        public string Unit
        {
            get => _unit;
            set { _unit = value; OnPropertyChanged(nameof(Unit)); }
        }

        public string Gross
        {
            get => _gross;
            set { _gross = value; OnPropertyChanged(nameof(Gross)); }
        }

        public string Tare
        {
            get => _tare;
            set { _tare = value; OnPropertyChanged(nameof(Tare)); }
        }

        public string Nett
        {
            get => _nett;
            set { _nett = value; OnPropertyChanged(nameof(Nett)); }
        }

        public string ProdSpec
        {
            get => _prodSpec;
            set { _prodSpec = value; OnPropertyChanged(nameof(ProdSpec)); }
        }

        public string TransferDate
        {
            get => _transferDate;
            set { _transferDate = value; OnPropertyChanged(nameof(TransferDate)); }
        }

        public int TestHouseId
        {
            get => _testHouseId;
            set { _testHouseId = value; OnPropertyChanged(nameof(TestHouseId)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
