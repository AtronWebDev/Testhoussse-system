using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using TesthousApp.Data;
using TesthousApp.Models;

namespace TesthousApp
{
    public partial class TransferHistoryPanel : UserControl
    {
        private ObservableCollection<Transfer> allTransfers;
        private ObservableCollection<Transfer> filteredTransfers;
        private readonly TransferService _transferService;

        public TransferHistoryPanel()
        {
            InitializeComponent();
            _transferService = App.ServiceProvider.GetService(typeof(TransferService)) as TransferService;
        }

        private async void LoadTransferHistory()
        {
            try
            {
                allTransfers = new ObservableCollection<Transfer>();

                if (_transferService != null)
                {
                    var transfers = await _transferService.GetAllTransfersAsync();
                    foreach (var transfer in transfers)
                    {
                        allTransfers.Add(transfer);
                    }
                }

                filteredTransfers = new ObservableCollection<Transfer>(allTransfers);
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
                    filtered = filtered.Where(t =>
                        !string.IsNullOrWhiteSpace(t.TransferDate) &&
                        DateTime.TryParse(t.TransferDate, out var transferDate) &&
                        transferDate.Date == selectedDate.Value.Date);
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

        public void RefreshHistory()
        {
            LoadTransferHistory();
        }

        private async void ViewTransfer_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if ((sender as FrameworkElement)?.DataContext is not Transfer transfer)
                {
                    return;
                }

                if (_transferService == null)
                {
                    MessageBox.Show("Transfer service is not available.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var items = await _transferService.GetTransferItemsBySummaryAsync(transfer.Id);
                if (items == null || items.Count == 0)
                {
                    MessageBox.Show("No item details were found for this transfer.", "No Items", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var detailsWindow = new TransferItemsWindow(transfer, items)
                {
                    Owner = Window.GetWindow(this)
                };
                detailsWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading transfer items: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
