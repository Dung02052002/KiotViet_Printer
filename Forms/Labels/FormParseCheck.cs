using KiotVietLabelPrinter.Models.Labels;
using KiotVietLabelPrinter.Services.Labels;
using KiotVietLabelPrinter.UI.Controls;
using KiotVietLabelPrinter.UI.Theme;
using KiotVietLabelPrinter.UI;

namespace KiotVietLabelPrinter.Forms.Labels;

public class FormParseCheck : Form
{
    private readonly SmoothDataGridView dgv = new();
    private readonly RoundedPanel pnlGridCard = new();
    private readonly Label lblTitle = new();
    private readonly Label lblSummary = new();
    private readonly Label lblFooterHint = new();
    private readonly ToggleSwitch chkOnlyFlagged = new();
    private readonly RoundedButton btnClose = new();

    private readonly LabelService _labelService = new();
    private readonly LabelCatalogService _catalogService = new();

    private readonly string _sourceExcelFile;
    private readonly string _labelCode;
    private readonly string _employeeCode;

    private List<ParseCheckRow> _allRows = [];

    public FormParseCheck(
        string sourceExcelFile,
        string labelCode,
        string employeeCode)
    {
        _sourceExcelFile = sourceExcelFile;
        _labelCode = labelCode;
        _employeeCode = employeeCode;

        UiKit.SetupDialog(this, "Kiểm tra mã parse", 1250, 720, 900, 560);
        DoubleBuffered = true;

        BuildUi();
        Shown += async (_, _) => await LoadDataAsync();
    }

    private void BuildUi()
    {
        UiKit.AddDialogTitle(this, lblTitle, "Kiểm tra mã parse", 16, 520);
        UiKit.AddDialogSummary(this, lblSummary, "Đang phân tích dữ liệu...", ClientSize.Width - 340, stretch: true);

        chkOnlyFlagged.Text = "Chỉ hiện dòng nghi ngờ";
        chkOnlyFlagged.SetBounds(ClientSize.Width - 280, 24, 256, 28);
        chkOnlyFlagged.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        chkOnlyFlagged.Font = AppTheme.Fonts.Body;
        chkOnlyFlagged.ForeColor = AppTheme.Colors.TextPrimary;
        chkOnlyFlagged.ContainerColor = AppTheme.Colors.Background;
        chkOnlyFlagged.Enabled = false;
        chkOnlyFlagged.CheckedChanged += (_, _) => RenderGrid();
        Controls.Add(chkOnlyFlagged);

        dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgv.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        UiKit.StyleReadOnlyGrid(dgv);
        dgv.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        UiKit.AddGridCard(this, pnlGridCard, dgv);

        UiKit.AddFooterHint(this, lblFooterHint, "Các dòng nền hồng cần được kiểm tra trước khi in.");
        UiKit.MakeCloseButton(this, UiKit.AddFooterButton(this, btnClose, "Đóng", null, ButtonVariant.Secondary, 140, 120));
    }

    private async Task LoadDataAsync()
    {
        Cursor = Cursors.WaitCursor;

        try
        {
            _allRows = await Task.Run(() =>
            {
                List<PreviewRow> previewRows = _labelService.BuildPreview(
                    _sourceExcelFile,
                    _labelCode,
                    _employeeCode);

                return ParseCheckService.Build(previewRows);
            });

            if (IsDisposed || Disposing || !Visible)
                return;

            chkOnlyFlagged.Enabled = true;
            RenderGrid();
        }
        catch (Exception ex)
        {
            if (!IsDisposed && !Disposing && Visible)
            {
                MessageBox.Show(ex.Message, "Lỗi kiểm tra mã");
                Close();
            }
        }
        finally
        {
            if (!IsDisposed && !Disposing)
                Cursor = Cursors.Default;
        }
    }

    private void RenderGrid()
    {
        List<ParseCheckRow> shown = chkOnlyFlagged.Checked
            ? _allRows.Where(x => x.HasFlag).ToList()
            : _allRows;

        dgv.DataSource = null;

        dgv.DataSource = shown
            .Select(x => new
            {
                x.ProductName,
                x.ProductNameWithAttr,
                x.ProductCode,
                x.ParsedCode,
                x.FinalCode,
                x.Flags
            })
            .ToList();

        FormatGrid();

        for (int i = 0; i < shown.Count; i++)
        {
            if (shown[i].HasFlag)
            {
                dgv.Rows[i].DefaultCellStyle.BackColor = AppTheme.Colors.DangerLight;
            }
        }

        int total = _allRows.Count;
        int flagged = _allRows.Count(x => x.HasFlag);

        string labelName = _labelCode;
        try
        {
            labelName = _catalogService.GetByCode(_labelCode).Name;
        }
        catch
        {
            // fallback nếu chưa tìm thấy cấu hình
        }

        lblSummary.Text =
            $"Loại tem: {labelName} ({_labelCode})   |   " +
            $"Tổng: {total} dòng   |   " +
            $"Nghi ngờ: {flagged} dòng";
    }

    private void FormatGrid()
    {
        UiKit.SetColumns(dgv,
            ("ProductName", "Tên hàng", 160),
            ("ProductNameWithAttr", "Tên hàng (thuộc tính)", 220),
            ("ProductCode", "Mã hàng gốc", 90),
            ("ParsedCode", "Mã parser", 100),
            ("FinalCode", "Mã in cuối", 110),
            ("Flags", "Cờ nghi ngờ", 220));

        // Grid tắt xuống dòng chung (WrapMode = False) nên ô tên hàng dài bị
        // cắt bằng "..." - bật riêng cho 2 cột tên để hiển thị đầy đủ, hàng tự
        // giãn nhờ AutoSizeRowsMode = AllCells.
        foreach (string name in new[] { "ProductName", "ProductNameWithAttr" })
        {
            if (dgv.Columns[name] is { } column)
                column.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        }
    }
}
