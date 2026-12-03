using KiotVietLabelPrinter.Models.Labels;
using KiotVietLabelPrinter.Services.Labels;
using KiotVietLabelPrinter.UI.Controls;
using KiotVietLabelPrinter.UI.Theme;
using KiotVietLabelPrinter.UI;

namespace KiotVietLabelPrinter.Forms.Labels;
public class FormPreview : Form
{
    private readonly SmoothDataGridView dgvPreview = new();
    private readonly RoundedPanel pnlGridCard = new();
    private readonly Label lblTitle = new();
    private readonly Label lblSummary = new();
    private readonly Label lblFooterHint = new();
    private readonly RoundedButton btnPrint = new();
    private readonly RoundedButton btnClose = new();

    private readonly LabelService _labelService = new();
    private readonly LabelCatalogService _catalogService = new();

    private bool _printing;

    // Dấu file Excel lúc dựng Xem trước. Lệnh In đọc lại file Excel từ đầu,
    // nên nếu file bị sửa/xuất lại sau khi xem thì tem in ra sẽ khác bảng
    // người dùng vừa kiểm tra — phải phát hiện và bắt xem lại.
    private (DateTime WriteTimeUtc, long Length)? _previewStamp;

    private readonly string _sourceExcelFile;
    private readonly string _labelCode;
    private readonly string _employeeCode;
    private readonly PriceOverride? _priceOverride;
    private readonly Dictionary<string, string>? _nameOverrides;

    public FormPreview(
        string sourceExcelFile,
        string labelCode,
        string employeeCode,
        PriceOverride? priceOverride = null,
        Dictionary<string, string>? nameOverrides = null)
    {
        _sourceExcelFile = sourceExcelFile;
        _labelCode = labelCode;
        _employeeCode = employeeCode;
        _priceOverride = priceOverride;
        _nameOverrides = nameOverrides;

        UiKit.SetupDialog(this, "Xem trước dữ liệu in tem", 1250, 720, 900, 560);
        DoubleBuffered = true;

        BuildUi();
        Shown += async (_, _) => await LoadPreviewAsync();
    }

    private void BuildUi()
    {
        UiKit.AddDialogTitle(this, lblTitle, "Xem trước dữ liệu", 16, 520);
        UiKit.AddDialogSummary(this, lblSummary, "Đang chuẩn bị dữ liệu xem trước...", ClientSize.Width - 52, stretch: true);

        dgvPreview.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        UiKit.StyleReadOnlyGrid(dgvPreview);
        UiKit.AddGridCard(this, pnlGridCard, dgvPreview);

        UiKit.AddFooterHint(this, lblFooterHint, "Kiểm tra tên hàng, mã và số lượng trước khi gửi lệnh in.");
        UiKit.AddFooterButton(this, btnPrint, "IN TEM", IconGlyphs.Kind.Printer, ButtonVariant.Primary, 316, 164).Enabled = false;
        btnPrint.Click += BtnPrint_Click;
        UiKit.MakeCloseButton(this, UiKit.AddFooterButton(this, btnClose, "Đóng", null, ButtonVariant.Secondary, 140, 120));
    }

    private async Task LoadPreviewAsync()
    {
        Cursor = Cursors.WaitCursor;
        btnPrint.Enabled = false;

        try
        {
            _previewStamp = GetSourceStamp();

            List<PreviewRow> rows = await Task.Run(() => _labelService.BuildPreview(
                    _sourceExcelFile,
                    _labelCode,
                    _employeeCode));

            if (IsDisposed || Disposing || !Visible)
                return;

            // Phản ánh đúng giá đã chỉnh ở màn hình in (nếu có) - chỉ đổi
            // giá trị hiển thị trên dòng preview, không đụng tới file Excel nguồn.
            if (_priceOverride != null)
            {
                foreach (PreviewRow row in rows)
                {
                    if (_priceOverride.TryResolve(row.ProductCode, out double overriddenPrice))
                        row.Price = overriddenPrice;
                }
            }

            // Phản ánh đúng tên hàng đã sửa ở modal "Sửa tên hàng" (nếu có) -
            // chỉ đổi giá trị hiển thị trên dòng preview, không đụng tới file
            // Excel nguồn. Ưu tiên tên đã sửa, nếu không có thì giữ tên gốc.
            if (_nameOverrides != null)
            {
                foreach (PreviewRow row in rows)
                {
                    if (!string.IsNullOrWhiteSpace(row.ProductCode) &&
                        _nameOverrides.TryGetValue(row.ProductCode, out string? overriddenName) &&
                        !string.IsNullOrWhiteSpace(overriddenName))
                    {
                        row.ProductName = overriddenName;
                        row.ProductNameWithAttr = overriddenName;
                    }
                }
            }

            dgvPreview.DataSource = null;
            dgvPreview.DataSource = rows;

            FormatGrid();

            int totalProducts = rows.Count;
            double totalLabels = rows.Sum(x => x.Quantity);

            string labelName = _labelCode;
            try
            {
                labelName = _catalogService.GetByCode(_labelCode).Name;
            }
            catch
            {
                // fallback nếu chưa tìm thấy cấu hình
            }

            string priceNote = _priceOverride?.Mode switch
            {
                PriceOverrideMode.Uniform => "   |   Giá bán: đã sửa (1 giá chung)",
                PriceOverrideMode.PerProduct => "   |   Giá bán: đã sửa một số sản phẩm",
                _ => ""
            };

            string nameNote = _nameOverrides != null && _nameOverrides.Count > 0
                ? $"   |   Tên hàng: đã sửa {_nameOverrides.Count} sản phẩm"
                : "";

            lblSummary.Text =
                $"Loại tem: {labelName} ({_labelCode})   |   " +
                $"Sản phẩm: {totalProducts}   |   " +
                $"Tổng tem theo số lượng: {totalLabels}   |   " +
                $"Mã NV: {(_employeeCode == "" ? "(trống)" : _employeeCode)}" +
                priceNote +
                nameNote;

            btnPrint.Enabled = true;
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !Disposing && Visible)
            {
                MessageBox.Show(ex.Message, "Lỗi tải preview");
                Close();
            }
        }
        finally
        {
            if (!IsDisposed && !Disposing)
                Cursor = Cursors.Default;
        }
    }

    private void FormatGrid()
    {
        UiKit.SetColumns(dgvPreview,
            ("ProductCode", "Mã hàng", 90),
            ("ProductName", "Tên hàng", 150),
            ("ProductNameWithAttr", "Tên hàng (thuộc tính)", 220),
            ("ParsedBarcodeCode", "Mã parser", 110),
            ("FinalBarcodeCode", "Mã in cuối", 140),
            ("Quantity", "Số lượng", 70),
            ("Price", "Giá", 90));

        foreach (string hidden in new[] { "IsFullLabel", "IsBarcodeLabel" })
        {
            if (dgvPreview.Columns[hidden] is { } column)
                column.Visible = false;
        }

        // Tên hàng/nội dung dài phải xuống dòng và hiển thị đầy đủ, không cắt
        // chữ, không dấu "..." - AllCells tự tăng chiều cao hàng theo nội dung
        // dài nhất, các hàng phía dưới tự dịch xuống theo (xem yêu cầu Xem
        // trước hiển thị đầy đủ tên hàng dài).
        dgvPreview.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        dgvPreview.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
    }

    // Nút Đóng bị khoá khi in, nhưng X / Alt+F4 / Esc vẫn đóng được cửa sổ:
    // lệnh in chạy tiếp ngầm, người dùng không biết khi nào xong hay lỗi.
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_printing && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            MessageBox.Show(
                "Đang in, vui lòng chờ lệnh in hoàn tất rồi mới đóng cửa sổ.",
                "Đang in", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        base.OnFormClosing(e);
    }

    private (DateTime WriteTimeUtc, long Length)? GetSourceStamp()
    {
        try
        {
            var info = new FileInfo(_sourceExcelFile);
            return info.Exists ? (info.LastWriteTimeUtc, info.Length) : null;
        }
        catch
        {
            return null;
        }
    }

    private async void BtnPrint_Click(object? sender, EventArgs e)
    {
        if (_previewStamp != null && GetSourceStamp() != _previewStamp)
        {
            MessageBox.Show(
                "File Excel đã thay đổi sau khi mở Xem trước.\n\n" +
                "Xem trước sẽ được tải lại theo dữ liệu mới — vui lòng kiểm tra lại rồi bấm In.",
                "File Excel đã thay đổi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            await LoadPreviewAsync();
            return;
        }

        // In số lượng lớn có thể mất nhiều phút (phải chờ máy in xử lý
        // xong từng mã trước khi in mã kế tiếp — xem BarTenderService).
        // Chạy trên UI thread sẽ làm app "Not Responding", khiến người
        // dùng tưởng treo rồi tắt app giữa chừng → mất tem đã in dở.
        btnPrint.Enabled = false;
        btnClose.Enabled = false;
        string originalText = btnPrint.Text;
        btnPrint.Text = "Đang in...";
        Cursor = Cursors.WaitCursor;
        _printing = true;

        try
        {
            int total = await Task.Run(() => _labelService.Print(
                _sourceExcelFile,
                _labelCode,
                _employeeCode,
                _priceOverride,
                _nameOverrides));

            ToastForm.ShowSuccess($"Đã xử lý {total} sản phẩm.");

            if (_labelService.LastWarning is string warning)
                MessageBox.Show(warning, "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _printing = false;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi in tem");
        }
        finally
        {
            _printing = false;
            Cursor = Cursors.Default;
            btnPrint.Text = originalText;
            btnPrint.Enabled = true;
            btnClose.Enabled = true;
        }
    }
}
