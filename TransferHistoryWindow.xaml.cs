using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Text.Json;

namespace TesthousApp
{
    public partial class TransferHistoryWindow : Window
    {
        private const string TransferHistoryFile = "transfer_history.json";
        private ObservableCollection<TransferItem> allTransfers;
        private ObservableCollection<TransferItem> filteredTransfers;

        public TransferHistoryWindow()
        {
            InitializeComponent();
            LoadTransferHistory();
        }

        private void LoadTransferHistory()
        {
            try
            {
                allTransfers = new ObservableCollection<TransferItem>();

                if (File.Exists(TransferHistoryFile))
                {
                    string json = File.ReadAllText(TransferHistoryFile);
                    var transfers = JsonSerializer.Deserialize<TransferItem[]>(json);

                    if (transfers != null)
                    {
                        foreach (var transfer in transfers)
                        {
                            allTransfers.Add(transfer);
                        }
                    }
                }

                filteredTransfers = new ObservableCollection<TransferItem>(allTransfers);
                HistoryGrid.ItemsSource = filteredTransfers;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading transfer history: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FilterChanged(object sender, System.EventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            try
            {
                var filtered = allTransfers.AsEnumerable();

                // Filter by Order Name
                string orderNameFilter = OrderNameFilterBox.Text?.Trim().ToLower();
                if (!string.IsNullOrEmpty(orderNameFilter))
                {
                    filtered = filtered.Where(t => !string.IsNullOrEmpty(t.OrderName) && t.OrderName.ToLower().Contains(orderNameFilter));
                }

                // Filter by Date
                DateTime? selectedDate = DateFilterPicker.SelectedDate;
                if (selectedDate.HasValue)
                {
                    string selectedDateString = selectedDate.Value.ToString("yyyy/MM/dd");
                    filtered = filtered.Where(t => !string.IsNullOrEmpty(t.TransferDate) && t.TransferDate.StartsWith(selectedDateString));
                }

                // Update filtered collection
                filteredTransfers.Clear();
                foreach (var item in filtered)
                {
                    filteredTransfers.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error applying filters: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearFilters_Click(object sender, RoutedEventArgs e)
        {
            OrderNameFilterBox.Clear();
            DateFilterPicker.SelectedDate = null;
            ApplyFilters();
        }

        public static void SaveTransfer(TransferItem transfer)
        {
            try
            {
                var transfers = new System.Collections.Generic.List<TransferItem>();

                if (File.Exists(TransferHistoryFile))
                {
                    string json = File.ReadAllText(TransferHistoryFile);
                    var existingTransfers = JsonSerializer.Deserialize<TransferItem[]>(json);
                    if (existingTransfers != null)
                    {
                        transfers.AddRange(existingTransfers);
                    }
                }

                transfers.Add(transfer);
                string newJson = JsonSerializer.Serialize(transfers, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(TransferHistoryFile, newJson);
            }
            catch
            {
                // Silently handle file write errors
            }
        }
    }
}
