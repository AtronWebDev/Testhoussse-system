using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TesthousApp.Data;
using TesthousApp.Models;

namespace TesthousApp
{
    public partial class TransferHistoryPanel : UserControl
    {
        private List<Transfer> _allTransfers      = new List<Transfer>();
        private List<Transfer> _filteredTransfers = new List<Transfer>();
        private ObservableCollection<Transfer> _paginatedTransfers
            = new ObservableCollection<Transfer>();

        private int _currentPage = 1;
        private int _pageSize    = 20;
        private int _totalPages  = 1;

        private readonly TransferService _transferService;

        public TransferHistoryPanel()
        {
            InitializeComponent();
            _transferService =
                App.ServiceProvider.GetService(typeof(TransferService)) as TransferService;
            HistoryGrid.ItemsSource = _paginatedTransfers;
        }

        // ── Data loading ─────────────────────────────────────────

        private async void LoadTransferHistory()
        {
            try
            {
                _allTransfers.Clear();

                if (_transferService != null)
                {
                    var transfers = await _transferService.GetAllTransfersAsync();
                    _allTransfers = transfers?.ToList() ?? new List<Transfer>();
                }

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error loading transfer history: {ex.Message}",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Filtering ────────────────────────────────────────────

        private void FilterChanged(object sender, EventArgs e)
        {
            _currentPage = 1;
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            try
            {
                var filtered = _allTransfers.AsEnumerable();

                DateTime? selectedDate = DateFilterPicker.SelectedDate;
                if (selectedDate.HasValue)
                {
                    filtered = filtered.Where(t =>
                        !string.IsNullOrWhiteSpace(t.TransferDate) &&
                        DateTime.TryParse(t.TransferDate, out var d) &&
                        d.Date == selectedDate.Value.Date);
                }

                _filteredTransfers = filtered.ToList();
                _currentPage = 1;
                UpdatePagination();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error applying filters: {ex.Message}",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearFilters_Click(object sender, RoutedEventArgs e)
        {
            DateFilterPicker.SelectedDate = null;
        }

        // ── Pagination ───────────────────────────────────────────

        private void UpdatePagination()
        {
            _totalPages = (int)Math.Ceiling((double)_filteredTransfers.Count / _pageSize);
            if (_totalPages == 0) _totalPages = 1;

            if (_currentPage > _totalPages) _currentPage = _totalPages;
            if (_currentPage < 1)           _currentPage = 1;

            RefreshCurrentPage();

           if (txtHistoryTotalPages  != null) txtHistoryTotalPages.Text  = $"/ {_totalPages}";
            if (txtHistoryCurrentPage != null) txtHistoryCurrentPage.Text = _currentPage.ToString();

            if (btnHistoryFirstPage != null) btnHistoryFirstPage.IsEnabled = _currentPage > 1;
            if (btnHistoryPrevious  != null) btnHistoryPrevious.IsEnabled  = _currentPage > 1;
            if (btnHistoryNext      != null) btnHistoryNext.IsEnabled      = _currentPage < _totalPages;
            if (btnHistoryLastPage  != null) btnHistoryLastPage.IsEnabled  = _currentPage < _totalPages;

            int start = (_currentPage - 1) * _pageSize + 1;
            int end   = Math.Min(_currentPage * _pageSize, _filteredTransfers.Count);
            if (RecordCountText != null)
                RecordCountText.Text = _filteredTransfers.Count == 0
                    ? "No records found"
                    : $"Showing {start}–{end} of {_filteredTransfers.Count} records";
        }

        private void RefreshCurrentPage()
        {
            var pageItems = _filteredTransfers
                .Skip((_currentPage - 1) * _pageSize)
                .Take(_pageSize)
                .ToList();

            _paginatedTransfers.Clear();
            foreach (var item in pageItems)
                _paginatedTransfers.Add(item);
        }

        private void GoToPage(int page)
        {
            if (page < 1 || page > _totalPages || page == _currentPage) return;

            _currentPage = page;
            RefreshCurrentPage();
            txtHistoryCurrentPage.Text = _currentPage.ToString();

            btnHistoryFirstPage.IsEnabled = _currentPage > 1;
            btnHistoryPrevious.IsEnabled  = _currentPage > 1;
            btnHistoryNext.IsEnabled      = _currentPage < _totalPages;
            btnHistoryLastPage.IsEnabled  = _currentPage < _totalPages;

            int start = (_currentPage - 1) * _pageSize + 1;
            int end   = Math.Min(_currentPage * _pageSize, _filteredTransfers.Count);
            RecordCountText.Text = _filteredTransfers.Count == 0
                ? "No records found"
                : $"Showing {start}–{end} of {_filteredTransfers.Count} records";
        }

        // ── Pagination event handlers ─────────────────────────────

        private void HistoryPaginationButton_Click(object sender, RoutedEventArgs e)
        {
            var tag = (sender as Button)?.Tag?.ToString();
            switch (tag)
            {
                case "First":    GoToPage(1);              break;
                case "Previous": GoToPage(_currentPage-1); break;
                case "Next":     GoToPage(_currentPage+1); break;
                case "Last":     GoToPage(_totalPages);    break;
            }
        }

        private void TxtHistoryCurrentPage_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (int.TryParse(txtHistoryCurrentPage.Text, out int page))
                    GoToPage(page);
                else
                    txtHistoryCurrentPage.Text = _currentPage.ToString();
            }
        }

        private void TxtHistoryCurrentPage_LostFocus(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtHistoryCurrentPage.Text, out int page))
                GoToPage(page);
            else
                txtHistoryCurrentPage.Text = _currentPage.ToString();
        }

        private void CmbHistoryPageSize_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (cmbHistoryPageSize.SelectedItem == null) return;
              if (txtHistoryCurrentPage == null) return;   
            _pageSize    = int.Parse(
                (cmbHistoryPageSize.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "20");
            _currentPage = 1;
            UpdatePagination();
        }

        // ── Public surface ───────────────────────────────────────

        public void RefreshHistory()
        {
            LoadTransferHistory();
        }

        // ── View transfer details ────────────────────────────────

        private async void ViewTransfer_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if ((sender as FrameworkElement)?.DataContext is not Transfer transfer)
                    return;

                if (_transferService == null)
                {
                    MessageBox.Show("Transfer service is not available.",
                        "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var items = await _transferService.GetTransferItemsBySummaryAsync(transfer.Id);
                if (items == null || items.Count == 0)
                {
                    MessageBox.Show("No item details were found for this transfer.",
                        "No Items", MessageBoxButton.OK, MessageBoxImage.Information);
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
                MessageBox.Show($"Error loading transfer items: {ex.Message}",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}