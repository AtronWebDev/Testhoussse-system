using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using TesthousApp.Models;

namespace TesthousApp
{
    public partial class TransferItemsWindow : Window
    {
        public TransferItemsWindow(Transfer summary, IEnumerable<Transfer> items)
        {
            InitializeComponent();

            HeaderTextBlock.Text = $"Items for Order: {summary?.OrderName ?? "N/A"} | Txn: {summary?.TransactionNumber ?? "N/A"} | Shift: {summary?.Shift ?? "N/A"}";
            ItemsGrid.ItemsSource = new ObservableCollection<Transfer>(items ?? new List<Transfer>());
        }
    }
}
