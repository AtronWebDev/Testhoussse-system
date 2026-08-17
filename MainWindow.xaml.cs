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
using System.Threading.Tasks;
using System.Collections.Concurrent;
using TesthousApp.Data;
using TesthousApp.Models;
using System.Windows.Input;
using System.Windows.Threading;

namespace TesthousApp
{
    public partial class MainWindow : Window
    {
        private TransferService _transferService;
        private AuthenticationService _authenticationService;
        private string _currentUserId;
        private bool _isCurrentUserAdmin;
        private List<Product> _productOptions = new List<Product>();
        private readonly ConcurrentBag<TransferItem> _pendingTransferItems
            = new ConcurrentBag<TransferItem>();
        private TransferItem _selectedReportItem;
        private bool _isUpdatingForm = false;

        // Pagination
        private List<TransferItem> _loadedTransferItems = new List<TransferItem>();
        private List<TransferItem> _allTransferItems = new List<TransferItem>();
        private ObservableCollection<TransferItem> _paginatedItems
            = new ObservableCollection<TransferItem>();
        private int _currentPage = 1;
        private int _pageSize    = 20;
        private int _totalPages  = 1;
        private bool _isLoading  = false;
        private readonly object _lockObject = new object();

        // Active nav colours
        private static readonly SolidColorBrush ActiveNavBrush =
            new SolidColorBrush(Color.FromRgb(0x30, 0x1A, 0x0A));   // dark orange tint
        private static readonly SolidColorBrush InactiveNavBrush =
            new SolidColorBrush(Colors.Transparent);

        public MainWindow(string currentUserId = null)
        {
            try
            {
                InitializeComponent();

                cmbPageSize.SelectedIndex = 0;

                _transferService =
                    App.ServiceProvider.GetService(typeof(TransferService)) as TransferService;
                _authenticationService =
                    App.ServiceProvider.GetService(typeof(AuthenticationService)) as AuthenticationService;

                if (_transferService == null)
                    throw new InvalidOperationException(
                        "TransferService could not be resolved from the DI container.");

                _currentUserId = currentUserId;
                AdminPanel?.SetCurrentUser(_currentUserId);
                LogsAndShiftsPanel?.SetCurrentUser(_currentUserId);
                SetShiftTime();
                ConfigureHeaderBackground();

                ReportGrid.ItemsSource = _paginatedItems;
                txtTransferDate.Text   = DateTime.Now.ToString("yyyy/MM/dd");

                ReportGrid.SelectionChanged += ReportGrid_SelectionChanged;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error initializing MainWindow: {ex.Message}\n\n{ex.StackTrace}",
                    "Initialization Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                throw;
            }
        }

        // ─────────────────────────────────────────────────────────
        // Active nav helper
        // ─────────────────────────────────────────────────────────

        private void SetActiveNavButton(string activeButtonName)
        {
            LoadTransfersBorder.Background = InactiveNavBrush;
            SendTransferBorder.Background  = InactiveNavBrush;
            HistoryBorder.Background       = InactiveNavBrush;
            UsersBorder.Background         = InactiveNavBrush;
            LogsAndShiftsBorder.Background = InactiveNavBrush;

            switch (activeButtonName)
            {
                case "Load":
                    LoadTransfersBorder.Background = ActiveNavBrush;
                    break;
                case "Send":
                    SendTransferBorder.Background = ActiveNavBrush;
                    break;
                case "History":
                    HistoryBorder.Background = ActiveNavBrush;
                    break;
                case "Users":
                    UsersBorder.Background = ActiveNavBrush;
                    break;
                case "LogsAndShifts":
                    LogsAndShiftsBorder.Background = ActiveNavBrush;
                    break;
            }
        }

        // ─────────────────────────────────────────────────────────
        // Startup helpers
        // ─────────────────────────────────────────────────────────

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
                    return;

                string resolvedPath = configuredPath;
                if (!Path.IsPathRooted(resolvedPath))
                    resolvedPath = Path.Combine(AppContext.BaseDirectory, resolvedPath);

                if (!File.Exists(resolvedPath))
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"Header image not found at '{resolvedPath}'.");
                    return;
                }

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource    = new Uri(resolvedPath, UriKind.Absolute);
                bitmap.CacheOption  = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();

                HeaderBackgroundImage.Source     = bitmap;
                HeaderBackgroundImage.Visibility = Visibility.Visible;
                HeaderImageOverlay.Visibility    = Visibility.Visible;
                HeaderBar.Background             = Brushes.Transparent;
                // PrintButton.Background           = new SolidColorBrush(
                //     Color.FromArgb(0x80, 0x00, 0x00, 0x00));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Failed to load header image: {ex.Message}");
                HeaderBar.Background = new SolidColorBrush(
                    Color.FromRgb(0x1A, 0x1A, 0x1A));
            }
        }

        private string ResolveHeaderImagePathSetting()
        {
            string configuredPath =
                System.Configuration.ConfigurationManager
                      .AppSettings["UI:HeaderImagePath"];

            if (!string.IsNullOrWhiteSpace(configuredPath))
                return configuredPath.Trim();

            foreach (var configPath in GetConfigCandidatePaths())
            {
                var value = TryReadAppSettingFromConfigFile(
                    configPath, "UI:HeaderImagePath");
                if (!string.IsNullOrWhiteSpace(value))
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"Loaded UI:HeaderImagePath from '{configPath}'.");
                    return value.Trim();
                }
            }

            return string.Empty;
        }

        private static string[] GetConfigCandidatePaths()
        {
            string assemblyName =
                System.Reflection.Assembly.GetExecutingAssembly()
                      .GetName().Name ?? "TesthousApp";

            return new[]
            {
                Path.Combine(AppContext.BaseDirectory,
                             $"{assemblyName}.exe.config"),
                Path.Combine(AppContext.BaseDirectory,
                             $"{assemblyName}.dll.config")
            };
        }

        private static string TryReadAppSettingFromConfigFile(
            string configPath, string key)
        {
            try
            {
                if (!File.Exists(configPath))
                    return string.Empty;

                var doc   = XDocument.Load(configPath);
                var value = doc
                    .Descendants("appSettings")
                    .Elements("add")
                    .FirstOrDefault(node =>
                        string.Equals(
                            (string)node.Attribute("key"),
                            key,
                            StringComparison.OrdinalIgnoreCase))
                    ?.Attribute("value")
                    ?.Value;

                return value ?? string.Empty;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Unable to read app setting '{key}' " +
                    $"from '{configPath}': {ex.Message}");
                return string.Empty;
            }
        }

        // ─────────────────────────────────────────────────────────
        // Window loaded
        // ─────────────────────────────────────────────────────────

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await ConfigureAdminAccessAsync();
            SetActiveNavButton("Load");   // default active tab on startup
            await LoadDataAsync();
        }

        private async Task ConfigureAdminAccessAsync()
        {
            _isCurrentUserAdmin = false;
            UsersBorder.Visibility = Visibility.Collapsed;
            LogsAndShiftsBorder.Visibility = Visibility.Collapsed;

            if (_authenticationService == null || string.IsNullOrWhiteSpace(_currentUserId))
                return;

            try
            {
                var user = await _authenticationService.GetUserByIdAsync(_currentUserId);
                _isCurrentUserAdmin =
                    user?.IsAdmin == true ||
                    string.Equals(user?.UserRole, "Admin", StringComparison.OrdinalIgnoreCase);
                UsersBorder.Visibility = _isCurrentUserAdmin
                    ? Visibility.Visible
                    : Visibility.Collapsed;
                LogsAndShiftsBorder.Visibility = _isCurrentUserAdmin
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Failed to resolve admin access: {ex.Message}");
            }
        }

        // ─────────────────────────────────────────────────────────
        // Data loading & pagination
        // ─────────────────────────────────────────────────────────

         private async Task LoadDataAsync(bool isInitialLoad = false)
{
    if (_isLoading) return;

    try
    {
        _isLoading = true;
        ShowLoadingIndicator(true);

        if (_transferService == null)
        {
            MessageBox.Show(
                "TransferService is not available.",
                "Service Error",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        await LoadProductOptionsAsync();

        List<Transfer> transfers = null;

        try
        {
            transfers = await Task.Run(async () =>
                await _transferService.GetSecondReadingsNotInTransfersAsync());
        }
        catch (Exception innerEx)
        {
            // This tells us if the error is inside the service call
            MessageBox.Show(
                $"Service error:\n{innerEx.Message}\n\n{innerEx.StackTrace}",
                "Service Call Failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        System.Diagnostics.Debug.WriteLine(
            $"Loaded {transfers?.Count ?? 0} transfers");

        if (transfers == null || transfers.Count == 0)
        {
            _loadedTransferItems.Clear();
            _allTransferItems.Clear();
            await Dispatcher.InvokeAsync(UpdatePagination);
            return;
        }

        var activeIds        = transfers.Select(t => t.TestHouseId).ToHashSet();
        var pendingItemsList = _pendingTransferItems.ToList();
        pendingItemsList.RemoveAll(
            item => item == null || !activeIds.Contains(item.TestHouseId));

        while (_pendingTransferItems.TryTake(out _)) { }
        foreach (var item in pendingItemsList)
            _pendingTransferItems.Add(item);

        var pendingIds = pendingItemsList
            .Select(item => item.TestHouseId).ToHashSet();

        var items = transfers
            .Where(transfer => transfer != null)
            .Where(transfer => !pendingIds.Contains(transfer.TestHouseId))
            .Select(transfer => new TransferItem
            {
                TestHouseId       = transfer.TestHouseId,
                OrderName         = transfer.OrderName         ?? "",
                TransactionNumber = transfer.TransactionNumber ?? "",
                Shift             = transfer.Shift             ?? "",
                ProdCode          = transfer.ProdCode          ?? "",
                ProdSize          = transfer.ProductSize       ?? "",
                DrumNo            = transfer.DrumNo            ?? "",
                Qty               = transfer.Qty               ?? "",
                Unit              = transfer.Unit              ?? "",
                Gross             = transfer.Gross             ?? "",
                Tare              = transfer.Tare              ?? "",
                Nett              = transfer.Nett              ?? "",
                ProdSpec          = transfer.ProdSpec          ?? "",
                TransferDate      = transfer.TransferDate      ?? ""
            })
            .ToList();

        await Dispatcher.InvokeAsync(() =>
        {
            _loadedTransferItems = items;
            _allTransferItems    = items;

            UpdatePagination();

            _selectedReportItem = null;
            ClearForm();
        });
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine(
            $"Error loading data: {ex.Message}\n{ex.StackTrace}");

        await Dispatcher.InvokeAsync(() =>
        {
            // Show FULL stack trace so we can see the exact line
            MessageBox.Show(
                $"Error loading data:\n\n{ex.Message}\n\n--- Stack Trace ---\n{ex.StackTrace}",
                "Data Load Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        });
    }
    finally
    {
        _isLoading = false;
        ShowLoadingIndicator(false);
    }
}
        private async Task LoadProductOptionsAsync()
        {
            if (_transferService == null) return;

            var products = await Task.Run(async () =>
                await _transferService.GetProductOptionsAsync());

            await Dispatcher.InvokeAsync(() =>
            {
                _productOptions = products ?? new List<Product>();
                cmbProdCode.DisplayMemberPath = nameof(Product.DisplayText);
                cmbProdCode.SelectedValuePath = nameof(Product.ProductCode);
                cmbProdCode.ItemsSource = _productOptions;
            });
        }

        private void UpdatePagination()
        {
            _totalPages = (int)Math.Ceiling(
                (double)_allTransferItems.Count / _pageSize);
            if (_totalPages == 0) _totalPages = 1;

            if (_currentPage > _totalPages) _currentPage = _totalPages;
            if (_currentPage < 1)           _currentPage = 1;

            RefreshCurrentPage();

            txtTotalPages.Text   = $"/ {_totalPages}";
            txtCurrentPage.Text  = _currentPage.ToString();

            btnFirstPage.IsEnabled = _currentPage > 1;
            btnPrevious.IsEnabled  = _currentPage > 1;
            btnNext.IsEnabled      = _currentPage < _totalPages;
            btnLastPage.IsEnabled  = _currentPage < _totalPages;

            int start = (_currentPage - 1) * _pageSize + 1;
            int end   = Math.Min(_currentPage * _pageSize, _allTransferItems.Count);
            RecordCountText.Text = _allTransferItems.Count == 0
                ? "No records found"
                : $"Showing {start}–{end} of {_allTransferItems.Count} records";
        }

        private void RefreshCurrentPage()
        {
            var pageItems = _allTransferItems
                .Skip((_currentPage - 1) * _pageSize)
                .Take(_pageSize)
                .ToList();

            _paginatedItems.Clear();
            foreach (var item in pageItems)
                _paginatedItems.Add(item);
        }

        private void GoToPage(int page)
        {
            if (page < 1 || page > _totalPages || page == _currentPage)
                return;

            _currentPage = page;
            RefreshCurrentPage();
            txtCurrentPage.Text = _currentPage.ToString();

            btnFirstPage.IsEnabled = _currentPage > 1;
            btnPrevious.IsEnabled  = _currentPage > 1;
            btnNext.IsEnabled      = _currentPage < _totalPages;
            btnLastPage.IsEnabled  = _currentPage < _totalPages;

            int start = (_currentPage - 1) * _pageSize + 1;
            int end   = Math.Min(_currentPage * _pageSize, _allTransferItems.Count);
            RecordCountText.Text = _allTransferItems.Count == 0
                ? "No records found"
                : $"Showing {start}–{end} of {_allTransferItems.Count} records";
        }

       private void ShowLoadingIndicator(bool show)
{
    Dispatcher.Invoke(() =>
    {
        if (LoadingIndicator != null)
            LoadingIndicator.Visibility = show ? Visibility.Visible : Visibility.Collapsed;

        if (LoadingOverlay != null)
            LoadingOverlay.Visibility = show ? Visibility.Visible : Visibility.Collapsed;

        Mouse.OverrideCursor = show ? Cursors.Wait : null;
    });
}
private async Task ShowSuccessToast(string subText = "Changes saved successfully")
{
    await Dispatcher.InvokeAsync(() =>
    {
        ToastSubText.Text       = subText;
        SuccessToast.Visibility = Visibility.Visible;
    });

    await Task.Delay(2800);

    await Dispatcher.InvokeAsync(() =>
    {
        SuccessToast.Visibility = Visibility.Collapsed;
    });
}
        // ─────────────────────────────────────────────────────────
        // Pagination event handlers
        // ─────────────────────────────────────────────────────────

        private void PaginationButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isLoading) return;

            var tag = (sender as Button)?.Tag?.ToString();
            switch (tag)
            {
                case "First":    GoToPage(1);              break;
                case "Previous": GoToPage(_currentPage-1); break;
                case "Next":     GoToPage(_currentPage+1); break;
                case "Last":     GoToPage(_totalPages);    break;
            }
        }

        private void TxtCurrentPage_KeyDown(
            object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (int.TryParse(txtCurrentPage.Text, out int page))
                    GoToPage(page);
                else
                    txtCurrentPage.Text = _currentPage.ToString();
            }
        }

        private void TxtCurrentPage_LostFocus(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtCurrentPage.Text, out int page))
                GoToPage(page);
            else
                txtCurrentPage.Text = _currentPage.ToString();
        }

        private async void CmbPageSize_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            if (cmbPageSize.SelectedItem == null || _isLoading) return;

            _pageSize    = int.Parse(
                (cmbPageSize.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "20");
            _currentPage = 1;
            await LoadDataAsync();
        }

        // ─────────────────────────────────────────────────────────
        // Form helpers
        // ─────────────────────────────────────────────────────────

        private void PopulateFormFromReportItem(TransferItem source)
        {
            if (_isUpdatingForm) return;
            _isUpdatingForm = true;

            try
            {
                if (source == null) { ClearForm(); return; }

                txtOrderName.Text = source.OrderName ?? "";
                SetProductComboBoxValue(source.ProdCode, source.ProdSize);
                txtDrumNo.Text    = source.DrumNo    ?? "";
                txtQty.Text       = source.Qty        ?? "";

                SetComboBoxValue(cmbUnit, source.Unit);

                txtGross.Text = source.Gross ?? "";
                txtTare.Text  = source.Tare  ?? "";
                txtNett.Text  = source.Nett  ?? "";

                SetComboBoxValue(cmbProdSpec, source.ProdSpec);

                txtTransferDate.Text =
                    source.TransferDate ?? DateTime.Now.ToString("yyyy/MM/dd");
            }
            finally
            {
                _isUpdatingForm = false;
            }
        }

        private static void SetComboBoxValue(ComboBox combo, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                combo.SelectedIndex = -1;
                return;
            }

            for (int i = 0; i < combo.Items.Count; i++)
            {
                var item = combo.Items[i] as ComboBoxItem;
                if (item?.Content?.ToString() == value)
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }

            combo.SelectedIndex = -1;
        }

        private void SetProductComboBoxValue(string productCode, string size)
        {
            cmbProdCode.SelectedIndex = -1;

            if (string.IsNullOrWhiteSpace(productCode))
            {
                cmbProdCode.Text = string.Empty;
                return;
            }

            var match = _productOptions.FirstOrDefault(product =>
                string.Equals(product.ProductCode, productCode, StringComparison.OrdinalIgnoreCase) &&
                (string.IsNullOrWhiteSpace(size) ||
                 string.Equals(product.Size, size, StringComparison.OrdinalIgnoreCase)))
                ?? _productOptions.FirstOrDefault(product =>
                    string.Equals(product.ProductCode, productCode, StringComparison.OrdinalIgnoreCase));

            if (match != null)
            {
                cmbProdCode.SelectedItem = match;
                return;
            }

            cmbProdCode.Text = productCode;
        }

        private Product GetSelectedProductOption()
        {
            var text = cmbProdCode.Text?.Trim() ?? string.Empty;

            if (cmbProdCode.SelectedItem is Product selected &&
                (string.Equals(text, selected.DisplayText, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(text, selected.ProductCode, StringComparison.OrdinalIgnoreCase)))
            {
                return selected;
            }

            return _productOptions.FirstOrDefault(product =>
                string.Equals(text, product.ProductCode, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(text, product.DisplayText, StringComparison.OrdinalIgnoreCase));
        }

        private TransferItem GetFormData()
        {
            var selectedProduct = GetSelectedProductOption();

            return new TransferItem
            {
                OrderName    = txtOrderName.Text,
                ProdCode     = selectedProduct?.ProductCode ?? cmbProdCode.Text,
                ProdSize     = selectedProduct?.Size,
                DrumNo       = txtDrumNo.Text,
                Qty          = txtQty.Text,
                Unit         = (cmbUnit.SelectedItem as ComboBoxItem)?.Content?.ToString()
                               ?? cmbUnit.Text,
                Gross        = txtGross.Text,
                Tare         = txtTare.Text,
                Nett         = txtNett.Text,
                ProdSpec     = (cmbProdSpec.SelectedItem as ComboBoxItem)?.Content?.ToString()
                               ?? cmbProdSpec.Text,
                TransferDate = txtTransferDate.Text
            };
        }

        private void ClearForm()
        {
            _isUpdatingForm = true;
            try
            {
                txtOrderName.Text         = "";
                cmbProdCode.Text          = "";
                txtDrumNo.Text            = "";
                txtQty.Text               = "";
                cmbUnit.SelectedIndex     = -1;
                txtGross.Text             = "";
                txtTare.Text              = "";
                txtDateFrom.SelectedDate = null;
                txtDateTo.SelectedDate   = null;
                txtNett.Text              = "";
                cmbProdSpec.SelectedIndex = -1;
                txtTransferDate.Text      = DateTime.Now.ToString("yyyy/MM/dd");
            }
            finally
            {
                _isUpdatingForm = false;
            }
        }

       private void FilterTextBox_TextChanged(object sender, RoutedEventArgs e)
{
    if (_isUpdatingForm) return;
    ApplyLoadTransferFilters();
}

private void ApplyLoadTransferFilters()
{
    if (_loadedTransferItems == null) return;

    DateTime? dateFrom = txtDateFrom.SelectedDate?.Date;
    DateTime? dateTo   = txtDateTo.SelectedDate?.Date;

    var filteredItems = _loadedTransferItems
        .Where(item => MatchesDateRange(item.TransferDate, dateFrom, dateTo))
        .ToList();

    _allTransferItems = filteredItems;
    _currentPage = 1;
    UpdatePagination();

    if (_selectedReportItem != null &&
        !_allTransferItems.Any(item => item.TestHouseId == _selectedReportItem.TestHouseId))
    {
        _selectedReportItem = null;
        ReportGrid.SelectionChanged -= ReportGrid_SelectionChanged;
        ReportGrid.SelectedItem = null;
        ReportGrid.SelectionChanged += ReportGrid_SelectionChanged;
    }
}

private static DateTime? TryParseDate(string value)
{
    if (string.IsNullOrWhiteSpace(value)) return null;
    string[] formats = { "yyyy/MM/dd", "yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy" };
    if (DateTime.TryParseExact(value, formats,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var dt))
        return dt.Date;
    return null;
}

private static bool MatchesDateRange(string transferDate, DateTime? from, DateTime? to)
{
    if (from == null && to == null) return true;
    if (string.IsNullOrWhiteSpace(transferDate)) return false;

    string[] formats = { "yyyy/MM/dd", "yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy" };
    if (!DateTime.TryParseExact(transferDate, formats,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var itemDate))
        return false;

    itemDate = itemDate.Date;
    if (from != null && itemDate < from.Value) return false;
    if (to   != null && itemDate > to.Value)   return false;
    return true;
}
        private static bool ContainsIgnoreCase(string source, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return true;

            return (source ?? string.Empty)
                .Contains(value, StringComparison.OrdinalIgnoreCase);
        }

        // ─────────────────────────────────────────────────────────
        // Grid selection
        // ─────────────────────────────────────────────────────────

        private void ReportGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            var selectedItem = ReportGrid.SelectedItem as TransferItem;
            if (selectedItem == _selectedReportItem) return;

            _selectedReportItem = selectedItem;
            PopulateFormFromReportItem(_selectedReportItem);
        }

        private void BtnClearForm_Click(object sender, RoutedEventArgs e)
        {
            ReportGrid.SelectionChanged -= ReportGrid_SelectionChanged;
            ClearForm();
            _selectedReportItem     = null;
            ReportGrid.SelectedItem = null;
            ReportGrid.SelectionChanged += ReportGrid_SelectionChanged;
            ApplyLoadTransferFilters();
        }

        private async void SaveSelectedReport_Click(object sender, RoutedEventArgs e)
        {
            await ExecuteSaveFromInputRowAsync();
        }

   private async Task ExecuteSaveFromInputRowAsync()
{
    if (_selectedReportItem == null || _selectedReportItem.TestHouseId <= 0)
    {
        MessageBox.Show(
            "Please select a row from the Transfer Records table first, " +
            "then edit the values in the Entry Form above and click Save.",
            "No Row Selected",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
        return;
    }

    var itemToSave = _selectedReportItem;
    var formData   = GetFormData();

    // Optimistic removal — grid updates instantly
    _allTransferItems.RemoveAll(i => i.TestHouseId == itemToSave.TestHouseId);
    _loadedTransferItems.RemoveAll(i => i.TestHouseId == itemToSave.TestHouseId);
    _currentPage = 1;
    UpdatePagination();

    ReportGrid.SelectionChanged -= ReportGrid_SelectionChanged;
    _selectedReportItem     = null;
    ReportGrid.SelectedItem = null;
    ReportGrid.SelectionChanged += ReportGrid_SelectionChanged;
    ClearForm();

    try
    {
        await SaveSelectedReportItemFromFormDataAsync(itemToSave, formData);
        // Non-blocking toast instead of a modal MessageBox
        _ = ShowSuccessToast($"'{itemToSave.OrderName}' saved successfully");
    }
    catch (Exception ex)
    {
        // Roll back on failure
        _loadedTransferItems.Insert(0, itemToSave);
        _allTransferItems.Insert(0, itemToSave);
        UpdatePagination();

        MessageBox.Show(
            $"Error updating record: {ex.Message}",
            "Update Error",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}

       private async Task SaveSelectedReportItemFromFormDataAsync(
    TransferItem target, TransferItem formData)
{
    if (target.TestHouseId <= 0)
        throw new InvalidOperationException("Select a report row before editing.");

    if (_transferService == null)
        throw new InvalidOperationException("Transfer service is not available.");

    target.OrderName    = formData.OrderName;
    target.ProdCode     = formData.ProdCode;
    target.ProdSize     = formData.ProdSize ?? target.ProdSize;
    target.DrumNo       = formData.DrumNo;
    target.Qty          = formData.Qty;
    target.Unit         = formData.Unit;
    target.Gross        = formData.Gross;
    target.Tare         = formData.Tare;
    target.Nett         = formData.Nett;
    target.ProdSpec     = formData.ProdSpec;
    target.TransferDate = formData.TransferDate;

    var testHouseUpdate = new TestHouse
    {
        OrderNumber      = target.OrderName,
        ProductCode      = target.ProdCode,
        Size             = target.ProdSize,
        DrumNumber       = target.DrumNo,
        Qty              = target.Qty,
        Unit             = target.Unit,
        Mass             = double.TryParse(target.Gross, out var gross) ? gross : (double?)null,
        FirstReadingMass = double.TryParse(target.Tare,  out var tare)  ? tare  : (double?)null,
        NetMass          = double.TryParse(target.Nett,  out var nett)  ? nett  : (double?)null,
        ProdSpec         = target.ProdSpec,
        UserId           = _currentUserId,
        IsTransfered     = false
    };

    var updatedRecord = await Task.Run(async () =>
        await _transferService.UpdateTestHouseAsync(
            target.TestHouseId, testHouseUpdate, _currentUserId));

    if (updatedRecord == null)
        throw new InvalidOperationException(
            "The selected row could not be found in TestHouses.");

    target.TransactionNumber = updatedRecord.TransactionNumber;
    target.Shift             = updatedRecord.ShiftName;
    target.TestHouseId       = updatedRecord.Id;

    // Add to pending batch (for Send Transfer / PDF)
    var snapshot    = CloneTransferItem(target);
    var pendingList = _pendingTransferItems.ToList();
    var idx         = pendingList.FindIndex(i => i.TestHouseId == snapshot.TestHouseId);

    if (idx >= 0) pendingList[idx] = snapshot;
    else          pendingList.Add(snapshot);

    while (_pendingTransferItems.TryTake(out _)) { }
    foreach (var item in pendingList)
        _pendingTransferItems.Add(item);
}
        // ─────────────────────────────────────────────────────────
        // Navigation handlers  ← active state wired here
        // ─────────────────────────────────────────────────────────

        private async void EnterTransfer_Click(object sender, RoutedEventArgs e)
{
    SetActiveNavButton("Load");

    TablesPanel.Visibility           = Visibility.Visible;
    SendTransferFormPanel.Visibility  = Visibility.Collapsed;
    TransferHistoryPanel.Visibility   = Visibility.Collapsed;
    AdminPanel.Visibility             = Visibility.Collapsed;
    LogsAndShiftsPanel.Visibility     = Visibility.Collapsed;

    ReportGrid.SelectionChanged -= ReportGrid_SelectionChanged;
    ClearForm();
    _selectedReportItem     = null;
    ReportGrid.SelectedItem = null;
    ReportGrid.SelectionChanged += ReportGrid_SelectionChanged;

    // ← Only reload if we have no data yet; use Refresh button for manual reload
    if (_loadedTransferItems == null || _loadedTransferItems.Count == 0)
        await LoadDataAsync();
    else
        ApplyLoadTransferFilters(); // just re-apply filters to show existing data
}

        private async void SendTransfer_Click(object sender, RoutedEventArgs e)
        {
            SetActiveNavButton("Send");

            try
            {
                await ShowSendTransferAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error opening Send Transfer: {ex.Message}",
                    "Send Transfer Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void TransferHistory_Click(object sender, RoutedEventArgs e)
        {
            SetActiveNavButton("History");

            TablesPanel.Visibility           = Visibility.Collapsed;
            SendTransferFormPanel.Visibility  = Visibility.Collapsed;
            TransferHistoryPanel.Visibility   = Visibility.Visible;
            AdminPanel.Visibility             = Visibility.Collapsed;
            LogsAndShiftsPanel.Visibility     = Visibility.Collapsed;

            TransferHistoryPanel?.RefreshHistory();
        }

        private async void Users_Click(object sender, RoutedEventArgs e)
        {
            if (!_isCurrentUserAdmin)
            {
                MessageBox.Show(
                    "Admin access is required.",
                    "Access Denied",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            SetActiveNavButton("Users");
            TablesPanel.Visibility = Visibility.Collapsed;
            SendTransferFormPanel.Visibility = Visibility.Collapsed;
            TransferHistoryPanel.Visibility = Visibility.Collapsed;
            LogsAndShiftsPanel.Visibility = Visibility.Collapsed;
            AdminPanel.Visibility = Visibility.Visible;

            await AdminPanel.RefreshDataAsync();
        }

        private async void LogsAndShifts_Click(object sender, RoutedEventArgs e)
        {
            if (!_isCurrentUserAdmin)
            {
                MessageBox.Show(
                    "Admin access is required.",
                    "Access Denied",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            SetActiveNavButton("LogsAndShifts");
            TablesPanel.Visibility = Visibility.Collapsed;
            SendTransferFormPanel.Visibility = Visibility.Collapsed;
            TransferHistoryPanel.Visibility = Visibility.Collapsed;
            AdminPanel.Visibility = Visibility.Collapsed;
            LogsAndShiftsPanel.Visibility = Visibility.Visible;

            await LogsAndShiftsPanel.RefreshDataAsync();
        }

        private async void LogOut_Click(object sender, RoutedEventArgs e)
        {
            await EndShiftForCurrentUserAsync();
            new LoginWindow().Show();
            this.Close();
        }

        private async void RefreshReport_Click(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        //     private async void PrintButton_Click(object sender, RoutedEventArgs e)
        // {
        //     try
        //     {
        //         // Generate PDF report file
        //         string pdfPath = await GeneratePdfReportAsync();

        //         // Open the PDF with default viewer for preview
        //         System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
        //         {
        //             FileName = pdfPath,
        //             UseShellExecute = true
        //         });

        //         MessageBox.Show("Transfer report PDF generated and opened for preview.", "Report Preview", MessageBoxButton.OK, MessageBoxImage.Information);
        //     }
        //     catch (Exception ex)
        //     {
        //         MessageBox.Show($"Error generating report: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        //     }
        // }

        // ─────────────────────────────────────────────────────────
        // Public surface
        // ─────────────────────────────────────────────────────────

        public void ShowTables()
        {
            TablesPanel.Visibility           = Visibility.Visible;
            SendTransferFormPanel.Visibility  = Visibility.Collapsed;
            TransferHistoryPanel.Visibility   = Visibility.Collapsed;
            AdminPanel.Visibility             = Visibility.Collapsed;
            LogsAndShiftsPanel.Visibility     = Visibility.Collapsed;
        }

        public async Task ShowSendTransferAsync()
        {
            try
            {
                TablesPanel.Visibility           = Visibility.Collapsed;
                SendTransferFormPanel.Visibility  = Visibility.Visible;
                TransferHistoryPanel.Visibility   = Visibility.Collapsed;
                AdminPanel.Visibility             = Visibility.Collapsed;
                LogsAndShiftsPanel.Visibility     = Visibility.Collapsed;

                if (SendTransferFormPanel != null)
                {
                    SendTransferFormPanel.LoadEmailHistory();
                    var items       = await GetCurrentShiftTransferItemsAsync();
                    var previewText = items.Count == 0
                        ? "No edited items are available for the current shift."
                        : PdfReportGenerator.BuildPreviewText(items, ShiftTimeBlock.Text);
                    SendTransferFormPanel.SetPreview(previewText);
                }
            }
            catch
            {
                TablesPanel.Visibility           = Visibility.Visible;
                SendTransferFormPanel.Visibility  = Visibility.Collapsed;
                throw;
            }
        }

        public System.Collections.IEnumerable GetReportData() => _paginatedItems;
        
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
                report.AppendLine($"{"OrderName",-15} {"Product",-55} {"DrumNo",-15} {"Qty",-8} {"Unit",-8} {"Gross",-8} {"Tare",-8} {"Nett",-8} {"ProdSpec",-12} {"Date",-12}");
                report.AppendLine("====================================================");
                
                // Add data rows
                if (ReportGrid.ItemsSource is System.Collections.IEnumerable items)
                {
                    foreach (TransferItem item in items)
                    {
                        report.AppendLine($"{item.OrderName,-15} {GetProductDisplayText(item),-55} {item.DrumNo,-15} {item.Qty,-8} {item.Unit,-8} {item.Gross,-8} {item.Tare,-8} {item.Nett,-8} {item.ProdSpec,-12} {item.TransferDate,-12}");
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

        public async Task CompleteCurrentTransfersAsync()
        {
            if (_transferService == null)
                throw new InvalidOperationException(
                    "Transfer service is not available.");

            var items        = await GetCurrentShiftTransferItemsAsync();
            var testHouseIds = items
                .Select(item => item.TestHouseId)
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (testHouseIds.Count == 0) return;

            await Task.Run(async () =>
                await _transferService.MarkItemsAsTransferredAndCreateSummaryAsync(
                    testHouseIds, _currentUserId, DateTime.Now));

            while (_pendingTransferItems.TryTake(out _)) { }
           // await LoadDataAsync();
        }

        // ─────────────────────────────────────────────────────────
        // Private helpers
        // ─────────────────────────────────────────────────────────

        private async Task EndShiftForCurrentUserAsync()
        {
            try
            {
                if (string.IsNullOrEmpty(_currentUserId) || _transferService == null)
                    return;

                var active = await Task.Run(async () =>
                    await _transferService.GetActiveShiftLogAsync(_currentUserId));

                if (active != null && active.EndTime == null)
                {
                    active.EndTime = DateTime.Now;
                    await Task.Run(async () =>
                        await _transferService.UpdateShiftLogAsync(active));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"Error ending shift: {ex.Message}\n{ex.StackTrace}");
            }
        }

        private async Task<ObservableCollection<TransferItem>>
            GetCurrentShiftTransferItemsAsync()
        {
            var pendingItems = _pendingTransferItems
                .Where(item => item != null && item.TestHouseId > 0)
                .Select(CloneTransferItem)
                .ToList();

            return await Task.FromResult(
                new ObservableCollection<TransferItem>(pendingItems));
        }

        private static TransferItem CloneTransferItem(TransferItem source)
        {
            if (source == null) return null;

            return new TransferItem
            {
                TestHouseId       = source.TestHouseId,
                OrderName         = source.OrderName,
                TransactionNumber = source.TransactionNumber,
                Shift             = source.Shift,
                ProdCode          = source.ProdCode,
                ProdSize          = source.ProdSize,
                DrumNo            = source.DrumNo,
                Qty               = source.Qty,
                Unit              = source.Unit,
                Gross             = source.Gross,
                Tare              = source.Tare,
                Nett              = source.Nett,
                ProdSpec          = source.ProdSpec,
                TransferDate      = source.TransferDate
            };
        }

        private static string GetProductDisplayText(TransferItem item)
        {
            if (item == null) return string.Empty;

            if (string.IsNullOrWhiteSpace(item.ProdSize))
                return item.ProdCode ?? string.Empty;

            if (string.IsNullOrWhiteSpace(item.ProdCode))
                return item.ProdSize ?? string.Empty;

            return $"{item.ProdCode} - {item.ProdSize}";
        }
    }

    // ─────────────────────────────────────────────────────────────
    // TransferItem model
    // ─────────────────────────────────────────────────────────────

    public class TransferItem : INotifyPropertyChanged
    {
        private int    _testHouseId;
        private string _orderName;
        private string _prodCode;
        private string _prodSize;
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

        public int    TestHouseId       { get => _testHouseId;       set { _testHouseId       = value; OnPropertyChanged(nameof(TestHouseId));       } }
        public string OrderName         { get => _orderName;         set { _orderName         = value; OnPropertyChanged(nameof(OrderName));         } }
        public string ProdCode          { get => _prodCode;          set { _prodCode          = value; OnPropertyChanged(nameof(ProdCode));          } }
        public string ProdSize          { get => _prodSize;          set { _prodSize          = value; OnPropertyChanged(nameof(ProdSize));          } }
        public string TransactionNumber { get => _transactionNumber; set { _transactionNumber = value; OnPropertyChanged(nameof(TransactionNumber)); } }
        public string Shift             { get => _shift;             set { _shift             = value; OnPropertyChanged(nameof(Shift));             } }
        public string DrumNo            { get => _drumNo;            set { _drumNo            = value; OnPropertyChanged(nameof(DrumNo));            } }
        public string Qty               { get => _qty;               set { _qty               = value; OnPropertyChanged(nameof(Qty));               } }
        public string Unit              { get => _unit;              set { _unit              = value; OnPropertyChanged(nameof(Unit));              } }
        public string Gross             { get => _gross;             set { _gross             = value; OnPropertyChanged(nameof(Gross));             } }
        public string Tare              { get => _tare;              set { _tare              = value; OnPropertyChanged(nameof(Tare));              } }
        public string Nett              { get => _nett;              set { _nett              = value; OnPropertyChanged(nameof(Nett));              } }
        public string ProdSpec          { get => _prodSpec;          set { _prodSpec          = value; OnPropertyChanged(nameof(ProdSpec));          } }
        public string TransferDate      { get => _transferDate;      set { _transferDate      = value; OnPropertyChanged(nameof(TransferDate));      } }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
