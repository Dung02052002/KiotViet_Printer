using KiotVietLabelPrinter.Infrastructure.Storage;
using KiotVietLabelPrinter.Models.Labels;
using KiotVietLabelPrinter.UI.Controls;
using KiotVietLabelPrinter.UI.Theme;
using KiotVietLabelPrinter.UI;

namespace KiotVietLabelPrinter.Forms.Labels;

public class FormHistory : Form
{
    private readonly HistoryService _historyService = new();

    private readonly Label lblTitle = new();
    private readonly Label lblSummary = new();
    private readonly RoundedPanel pnlGridCard = new();
    private readonly SmoothDataGridView dgvHistory = new();
    private readonly RoundedButton btnRefresh = new();
    private readonly RoundedButton btnClose = new();

    public FormHistory()
    {
        UiKit.SetupDialog(this, "Lịch sử in tem", 1040, 620, 820, 480);
        DoubleBuffered = true;

        BuildUi();
        LoadHistory();
    }

    private void BuildUi()
    {
        UiKit.AddDialogTitle(this, lblTitle, "Lịch sử in tem", 18, 440);
        UiKit.AddDialogSummary(this, lblSummary, "Đang tải lịch sử...", 600);

        btnRefresh.Setup("Làm mới", IconGlyphs.Kind.Refresh, onClick: LoadHistory, container: AppTheme.Colors.Background)
            .SetBounds(ClientSize.Width - 244, 24, 104, 38);
        btnClose.Setup("Đóng", variant: ButtonVariant.Secondary, container: AppTheme.Colors.Background)
            .SetBounds(ClientSize.Width - 128, 24, 104, 38);
        btnRefresh.Anchor = btnClose.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        UiKit.MakeCloseButton(this, btnClose);
        Controls.AddRange(btnRefresh, btnClose);

        dgvHistory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        UiKit.StyleReadOnlyGrid(dgvHistory);
        UiKit.AddGridCard(this, pnlGridCard, dgvHistory, bottomReserve: 110);
    }

    private void LoadHistory()
    {
        try
        {
            List<PrintHistory> histories = _historyService.GetAll() ?? new List<PrintHistory>();

            var rows = histories
                .OrderByDescending(x => x.PrintTime)
                .Select(x => new
                {
                    ThoiGian = x.PrintTime.ToString("dd/MM/yyyy HH:mm:ss"),
                    LoaiTem = x.LabelName ?? "",
                    MaTem = x.LabelCode ?? "",
                    MaNhanVien = x.EmployeeCode ?? "",
                    SoSanPham = x.ProductCount,
                    TongSoTem = x.TotalLabels,
                    FileExcel = x.SourceExcelFile ?? "",
                    MayTinh = x.MachineName ?? "",
                    NguoiDung = x.UserName ?? ""
                })
                .ToList();

            dgvHistory.DataSource = null;
            dgvHistory.DataSource = rows;
            lblSummary.Text = $"{rows.Count:N0} lượt in đã được lưu · mới nhất hiển thị trước";

            (string Name, string Header, int Width)[] columns =
            [
                ("ThoiGian", "Thời gian", 125),
                ("LoaiTem", "Loại tem", 100),
                ("MaTem", "Mã tem", 78),
                ("MaNhanVien", "Mã nhân viên", 115),
                ("SoSanPham", "Số sản phẩm", 105),
                ("TongSoTem", "Tổng số tem", 100),
                ("FileExcel", "File Excel", 160),
                ("MayTinh", "Máy tính", 90),
                ("NguoiDung", "Người dùng", 90)
            ];
            UiKit.SetColumns(dgvHistory, columns);
            foreach ((string name, _, int width) in columns)
            {
                if (dgvHistory.Columns[name] is { } column)
                    column.MinimumWidth = width;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Không tải được lịch sử in tem.\n\n{ex.Message}",
                "Lỗi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
