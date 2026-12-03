using KiotVietLabelPrinter.UI.Controls;

namespace KiotVietLabelPrinter.UI.Theme;

// Helper dựng UI dùng chung, thay cho các khối gán từng thuộc tính một dòng
// (Text, Icon, Variant, ContainerColor, Click…) lặp lại ở mọi view/form.
internal static class UiKit
{
    // Nút bo góc: chữ + icon + kiểu + Click. Nền ngoài mặc định SurfaceElevated
    // (màu card) vì gần như mọi nút đều nằm trên card.
    public static RoundedButton Setup(this RoundedButton btn, string text, IconGlyphs.Kind? icon = null,
        ButtonVariant variant = ButtonVariant.Outline, Action? onClick = null, Color? container = null)
    {
        btn.Text = text;
        btn.Icon = icon;
        btn.Variant = variant;
        btn.ContainerColor = container ?? AppTheme.Colors.SurfaceElevated;
        if (onClick != null)
            btn.Click += (_, _) => onClick();
        return btn;
    }

    public static T Style<T>(this T label, Font font, Color foreColor, string? text = null) where T : Label
    {
        label.Font = font;
        label.ForeColor = foreColor;
        if (text != null)
            label.Text = text;
        return label;
    }

    public static Label NewLabel(string text, Font font, Color foreColor, int left, int top, int width, int height = 0)
    {
        Label label = new() { Left = left, Top = top, Width = width };
        if (height > 0)
            label.Height = height;
        return label.Style(font, foreColor, text);
    }

    // Card nền phủ kín màn hình (bo 22, viền + bóng) — khung chung của mọi view.
    public static RoundedPanel StyleViewCard(RoundedPanel card, bool autoScroll = true)
    {
        card.Dock = DockStyle.Fill;
        card.CornerRadius = 22;
        card.FillColor = AppTheme.Colors.SurfaceElevated;
        card.BorderColor = AppTheme.Colors.Border;
        card.BorderThickness = 1;
        card.ShadowEnabled = true;
        card.AutoScroll = autoScroll;
        return card;
    }

    // Lưới chỉ để xem: không sửa/thêm/xóa dòng, chọn nguyên 1 dòng.
    public static void StyleReadOnlyGrid(DataGridView grid)
    {
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        AppTheme.StyleGrid(grid);
    }

    // Ô vuông bo góc nền xanh nhạt chứa một line icon (badge đầu header/card).
    public static RoundedPanel StyleIconBadge(RoundedPanel badge, IconGlyph glyph, IconGlyphs.Kind kind,
        int cornerRadius = 13, Color? container = null)
    {
        badge.CornerRadius = cornerRadius;
        badge.FillColor = AppTheme.Colors.PrimaryLight;
        badge.BorderThickness = 0;
        badge.ContainerColor = container ?? AppTheme.Colors.SurfaceElevated;

        glyph.Dock = DockStyle.Fill;
        glyph.Kind = kind;
        glyph.IconColor = AppTheme.Colors.Primary;
        glyph.ContainerColor = AppTheme.Colors.PrimaryLight;
        badge.Controls.Add(glyph);
        return badge;
    }

    // Đường kẻ ngang 1px, neo giãn theo chiều ngang của control cha.
    public static Panel StyleDivider(Panel divider, int left, int top, int width)
    {
        divider.SetBounds(left, top, Math.Max(0, width), 1);
        divider.BackColor = AppTheme.Colors.Border;
        divider.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        return divider;
    }

    // Header chuẩn của các màn hình card: badge icon 44×44 + tiêu đề + mô tả +
    // đường kẻ ngang ở y = 96. Trả về đường kẻ để view nào tự xếp lại thì giữ.
    public static Panel AddCardHeader(Control card, IconGlyphs.Kind icon, string title, string subtitle,
        int subtitleWidth = 500, bool anchorDivider = true)
    {
        RoundedPanel badge = StyleIconBadge(new RoundedPanel(), new IconGlyph(), icon);
        badge.SetBounds(32, 32, 44, 44);

        Panel divider = anchorDivider
            ? StyleDivider(new Panel(), 32, 96, card.Width - 64)
            : new Panel { Height = 1, BackColor = AppTheme.Colors.Border };

        card.Controls.Add(badge);
        card.Controls.Add(NewLabel(title, AppTheme.Fonts.SectionTitle, AppTheme.Colors.TextPrimary, 88, 32, 500, 26));
        card.Controls.Add(NewLabel(subtitle, AppTheme.Fonts.Hint, AppTheme.Colors.TextMuted, 88, 58, subtitleWidth, 18));
        card.Controls.Add(divider);
        return divider;
    }

    // Đổi tiêu đề + tỉ lệ rộng các cột tự sinh (DataSource) theo tên property.
    // Cột không tồn tại thì bỏ qua.
    public static void SetColumns(DataGridView grid, params (string Name, string Header, int FillWeight)[] columns)
    {
        foreach ((string name, string header, int fillWeight) in columns)
        {
            if (grid.Columns[name] is not { } column)
                continue;
            column.HeaderText = header;
            column.FillWeight = fillWeight;
        }
    }

    #region Dialog dạng bảng (Xem trước, Lịch sử, Sửa tên/giá…)
    // Bố cục chung: tiêu đề + tóm tắt ở trên, card bo góc chứa lưới ở giữa,
    // chú thích + nút ở đáy. DoubleBuffered là protected nên form tự set.
    public static void SetupDialog(Form form, string text, int width, int height, int minWidth, int minHeight)
    {
        form.Text = text;
        form.Size = new Size(width, height);
        form.StartPosition = FormStartPosition.CenterParent;
        form.FormBorderStyle = FormBorderStyle.Sizable;
        form.MinimumSize = new Size(minWidth, minHeight);
        AppTheme.StyleForm(form);
    }

    public static void AddDialogTitle(Form form, Label title, string text, int top, int width)
    {
        title.Style(AppTheme.Fonts.Title, AppTheme.Colors.TextPrimary, text).SetBounds(24, top, width, 32);
        form.Controls.Add(title);
    }

    public static void AddDialogSummary(Form form, Label summary, string text, int width, bool stretch = false)
    {
        summary.Style(AppTheme.Fonts.Subtitle, AppTheme.Colors.TextSecondary, text).SetBounds(26, 52, width, 22);
        if (stretch)
            summary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        form.Controls.Add(summary);
    }

    // Card ở giữa (từ y = 90, chừa bottomReserve px ở đáy) với lưới phủ kín bên trong.
    public static void AddGridCard(Form form, RoundedPanel card, DataGridView grid, int bottomReserve = 166)
    {
        const AnchorStyles all = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        Size client = form.ClientSize;

        card.SetBounds(20, 90, client.Width - 40, client.Height - bottomReserve);
        card.Anchor = all;
        card.CornerRadius = 16;
        card.FillColor = AppTheme.Colors.SurfaceElevated;
        card.BorderColor = AppTheme.Colors.Border;
        card.BorderThickness = 1;
        card.ContainerColor = AppTheme.Colors.Background;
        form.Controls.Add(card);

        grid.SetBounds(1, 1, card.Width - 2, card.Height - 2);
        grid.Anchor = all;
        card.Controls.Add(grid);
    }

    public static void AddFooterHint(Form form, Label hint, string text)
    {
        hint.Style(AppTheme.Fonts.Hint, AppTheme.Colors.TextMuted, text)
            .SetBounds(24, form.ClientSize.Height - 54, 620, 22);
        hint.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        form.Controls.Add(hint);
    }

    // Nút ở đáy, neo góc phải dưới. rightOffset = khoảng từ mép trái nút tới mép phải form.
    public static RoundedButton AddFooterButton(Form form, RoundedButton btn, string text, IconGlyphs.Kind? icon,
        ButtonVariant variant, int rightOffset, int width)
    {
        btn.Setup(text, icon, variant, container: AppTheme.Colors.Background)
            .SetBounds(form.ClientSize.Width - rightOffset, form.ClientSize.Height - 62, width, 44);
        btn.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        if (variant == ButtonVariant.Primary)
            btn.Font = AppTheme.Fonts.ButtonLarge;
        form.Controls.Add(btn);
        return btn;
    }

    // Nút Đóng/Hủy: đóng form, đồng thời là CancelButton (phím Esc).
    public static void MakeCloseButton(Form form, RoundedButton btn)
    {
        btn.DialogResult = DialogResult.Cancel;
        btn.Click += (_, _) => form.Close();
        form.CancelButton = btn;
    }
    #endregion
}
