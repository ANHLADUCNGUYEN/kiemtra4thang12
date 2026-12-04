using System.Drawing;
using System.Windows.Forms;
using BilliardsClub.DTO;

namespace BilliardsClub.GUI;

/// <summary>
/// UserControl hiển thị trực quan một bàn Bida trên sơ đồ lưới (FlowLayoutPanel).
/// </summary>
public class TableCardControl : UserControl
{
    private readonly Panel _pnlInner;
    private readonly Label _lblTitle;
    private readonly Label _lblType;
    private readonly Label _lblPrice;
    private readonly Label _lblStatus;
    private readonly Label _lblTimer;

    public BanBidaDTO TableData { get; private set; }
    private bool _isSelected;

    public event EventHandler<BanBidaDTO>? TableSelected;

    // Màu trạng thái theo đúng đặc tả bài 6.8
    private static readonly Color ColorEmpty = Color.FromArgb(40, 167, 69);       // #28A745
    private static readonly Color ColorPlaying = Color.FromArgb(220, 53, 69);     // #DC3545
    private static readonly Color ColorMaintenance = Color.FromArgb(108, 117, 125); // #6C757D

    public TableCardControl(BanBidaDTO table)
    {
        TableData = table;
        Size = new Size(198, 134);
        Margin = new Padding(8);
        Padding = new Padding(3);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;

        _pnlInner = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 8, 10, 8),
            Cursor = Cursors.Hand
        };

        _lblTitle = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Font = new Font("Segoe UI", 10.2F, FontStyle.Bold),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _lblType = new Label
        {
            Dock = DockStyle.Top,
            Height = 20,
            Font = new Font("Segoe UI", 8.8F, FontStyle.Regular),
            ForeColor = Color.FromArgb(240, 245, 250),
            TextAlign = ContentAlignment.MiddleLeft
        };

        _lblPrice = new Label
        {
            Dock = DockStyle.Top,
            Height = 20,
            Font = new Font("Segoe UI", 8.8F, FontStyle.Italic),
            ForeColor = Color.FromArgb(245, 245, 245),
            TextAlign = ContentAlignment.MiddleLeft
        };

        _lblTimer = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 22,
            Font = new Font("Consolas", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(255, 248, 190),
            TextAlign = ContentAlignment.MiddleRight
        };

        _lblStatus = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 20,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _pnlInner.Controls.Add(_lblPrice);
        _pnlInner.Controls.Add(_lblType);
        _pnlInner.Controls.Add(_lblTitle);
        _pnlInner.Controls.Add(_lblStatus);
        _pnlInner.Controls.Add(_lblTimer);
        Controls.Add(_pnlInner);

        WireClick(_pnlInner);
        BindData(table);
    }

    private void WireClick(Control root)
    {
        root.Click += (_, _) => TableSelected?.Invoke(this, TableData);
        foreach (Control child in root.Controls)
        {
            WireClick(child);
        }
    }

    public void BindData(BanBidaDTO table)
    {
        TableData = table;
        _lblTitle.Text = table.TenBan;
        _lblType.Text = table.LoaiBan;
        _lblPrice.Text = $"{table.GiaTheoGio:N0} đ/giờ";

        Color bg = table.TrangThai switch
        {
            "Trống" => ColorEmpty,
            "Đang chơi" => ColorPlaying,
            _ => ColorMaintenance
        };

        _pnlInner.BackColor = bg;

        if (table.TrangThai == "Trống")
        {
            _lblStatus.Text = "● TRỐNG";
            _lblTimer.Text = "Sẵn sàng";
            _lblTimer.ForeColor = Color.FromArgb(225, 255, 230);
        }
        else if (table.TrangThai == "Đang chơi")
        {
            _lblStatus.Text = "● ĐANG CHƠI";
            _lblTimer.ForeColor = Color.FromArgb(255, 248, 175);
            UpdateElapsedDisplay();
        }
        else
        {
            _lblStatus.Text = "● BẢO TRÌ";
            _lblTimer.Text = "Tạm ngưng";
            _lblTimer.ForeColor = Color.FromArgb(220, 224, 228);
        }
    }

    public void SetSelected(bool selected)
    {
        _isSelected = selected;
        BackColor = _isSelected ? Color.FromArgb(255, 193, 7) : Color.Transparent;
    }

    public void UpdateElapsedDisplay()
    {
        if (TableData.TrangThai != "Đang chơi" || TableData.GioBatDauHienTai == null)
        {
            return;
        }

        TimeSpan elapsed = DateTime.Now - TableData.GioBatDauHienTai.Value;
        if (elapsed < TimeSpan.Zero)
        {
            elapsed = TimeSpan.Zero;
        }

        _lblTimer.Text = $"⏱ {(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
    }
}
