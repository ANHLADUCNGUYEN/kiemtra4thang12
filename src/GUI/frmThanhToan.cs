using System.Data;
using System.Drawing;
using System.Windows.Forms;
using BilliardsClub.BUS;
using BilliardsClub.DTO;

namespace BilliardsClub.GUI;

public class frmThanhToan : Form
{
    private readonly HoaDonBUS _hoaDonBus = new();
    private readonly BanBidaDTO _table;
    private readonly HoaDonDTO _invoice;
    private readonly DataTable _orderDetails;
    private readonly DateTime _checkoutTime;

    private RadioButton _rbBlock15 = null!;
    private RadioButton _rbExactMinute = null!;
    private Label _lblPlayDuration = null!;
    private Label _lblBillableHours = null!;
    private Label _lblTienGio = null!;
    private Label _lblTienDichVu = null!;
    private Label _lblTongThanhToan = null!;
    private NumericUpDown _nudGiamGia = null!;
    private DataGridView _dgvChiTiet = null!;

    private decimal _tienGioChoi;
    private decimal _tienDichVu;

    public frmThanhToan(BanBidaDTO table, HoaDonDTO invoice, DataTable orderDetails)
    {
        _table = table;
        _invoice = invoice;
        _orderDetails = orderDetails;
        _checkoutTime = DateTime.Now;
        InitializeComponents();
        BindOrderItems();
        RecalculateTotals();
    }

    private void InitializeComponents()
    {
        Text = $"Xác nhận thanh toán - {_table.TenBan}";
        Size = new Size(760, 620);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 9.5F);

        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = Color.FromArgb(27, 58, 87),
            Padding = new Padding(16, 0, 16, 0)
        };
        var lblHeader = new Label
        {
            Text = $"THANH TOÁN HÓA ĐƠN #{_invoice.MaHD} — {_table.TenBan} ({_table.LoaiBan})",
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
        pnlHeader.Controls.Add(lblHeader);

        // Card thông tin thời gian chơi
        var grpTime = new GroupBox
        {
            Text = "1. Chi tiết tiền giờ chơi",
            Location = new Point(16, 68),
            Size = new Size(712, 145),
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        };

        var lblStart = new Label
        {
            Text = $"Giờ vào: {_invoice.GioBatDau:dd/MM/yyyy HH:mm:ss}",
            Location = new Point(16, 28),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular)
        };
        var lblEnd = new Label
        {
            Text = $"Giờ ra: {_checkoutTime:dd/MM/yyyy HH:mm:ss}",
            Location = new Point(280, 28),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular)
        };
        var lblRate = new Label
        {
            Text = $"Đơn giá: {_table.GiaTheoGio:N0} đ/giờ",
            Location = new Point(530, 28),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(27, 58, 87)
        };

        _rbBlock15 = new RadioButton
        {
            Text = "Làm tròn block 15 phút (tối thiểu 0.25 giờ)",
            Location = new Point(16, 58),
            AutoSize = true,
            Checked = true,
            Font = new Font("Segoe UI", 9.2F, FontStyle.Regular)
        };
        _rbExactMinute = new RadioButton
        {
            Text = "Tính chính xác theo từng phút",
            Location = new Point(370, 58),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.2F, FontStyle.Regular)
        };
        _rbBlock15.CheckedChanged += (_, _) => RecalculateTotals();
        _rbExactMinute.CheckedChanged += (_, _) => RecalculateTotals();

        _lblPlayDuration = new Label
        {
            Location = new Point(16, 94),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular)
        };
        _lblBillableHours = new Label
        {
            Location = new Point(250, 94),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular)
        };
        _lblTienGio = new Label
        {
            Location = new Point(490, 92),
            Size = new Size(205, 28),
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = Color.FromArgb(13, 110, 253)
        };

        grpTime.Controls.AddRange(new Control[]
        {
            lblStart, lblEnd, lblRate, _rbBlock15, _rbExactMinute,
            _lblPlayDuration, _lblBillableHours, _lblTienGio
        });

        // Card chi tiết dịch vụ
        var grpService = new GroupBox
        {
            Text = "2. Chi tiết đồ uống, đồ ăn && phụ kiện đã gọi",
            Location = new Point(16, 222),
            Size = new Size(712, 195),
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        };

        _dgvChiTiet = new DataGridView
        {
            Location = new Point(14, 24),
            Size = new Size(684, 130),
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9F)
        };
        _dgvChiTiet.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(27, 58, 87);
        _dgvChiTiet.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _dgvChiTiet.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _dgvChiTiet.EnableHeadersVisualStyles = false;

        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn
            { DataPropertyName = "TenDV", HeaderText = "Tên dịch vụ / Món", Width = 250 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn
            { DataPropertyName = "LoaiDV", HeaderText = "Nhóm", Width = 110 });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "SoLuong",
            HeaderText = "SL",
            Width = 70,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
        });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "DonGia",
            HeaderText = "Đơn giá",
            Width = 115,
            DefaultCellStyle = new DataGridViewCellStyle
                { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvChiTiet.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "ThanhTien",
            HeaderText = "Thành tiền",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            DefaultCellStyle = new DataGridViewCellStyle
                { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });

        _lblTienDichVu = new Label
        {
            Location = new Point(420, 160),
            Size = new Size(278, 26),
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(217, 119, 6)
        };

        grpService.Controls.AddRange(new Control[] { _dgvChiTiet, _lblTienDichVu });

        // Card tổng thanh toán & giảm giá
        var pnlSummary = new Panel
        {
            Location = new Point(16, 426),
            Size = new Size(712, 92),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var lblDiscount = new Label
        {
            Text = "Giảm giá (Giờ vàng / VIP):",
            Location = new Point(16, 16),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        };

        _nudGiamGia = new NumericUpDown
        {
            Location = new Point(225, 13),
            Width = 135,
            Maximum = 100000000,
            Increment = 5000,
            ThousandsSeparator = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold)
        };
        _nudGiamGia.ValueChanged += (_, _) => UpdateFinalAmount();

        var btn0 = CreateQuickDiscountButton("0%", 16, 50, 0m);
        var btn10 = CreateQuickDiscountButton("10%", 80, 50, 0.10m);
        var btn20 = CreateQuickDiscountButton("20%", 144, 50, 0.20m);

        var lblFinalCaption = new Label
        {
            Text = "TỔNG KHÁCH CẦN TRẢ:",
            Location = new Point(365, 14),
            Size = new Size(330, 22),
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(100, 116, 139)
        };

        _lblTongThanhToan = new Label
        {
            Location = new Point(365, 38),
            Size = new Size(330, 40),
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            ForeColor = Color.FromArgb(220, 53, 69)
        };

        pnlSummary.Controls.AddRange(new Control[]
        {
            lblDiscount, _nudGiamGia, btn0, btn10, btn20, lblFinalCaption, _lblTongThanhToan
        });

        var btnConfirm = new Button
        {
            Text = "Xác nhận thanh toán & Trừ kho",
            UseMnemonic = false,
            Location = new Point(318, 528),
            Size = new Size(282, 42),
            BackColor = Color.FromArgb(40, 167, 69),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnConfirm.FlatAppearance.BorderSize = 0;
        btnConfirm.Click += BtnConfirm_Click;

        var btnCancel = new Button
        {
            Text = "Hủy bỏ",
            Location = new Point(610, 528),
            Size = new Size(118, 42),
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderSize = 0;

        Controls.AddRange(new Control[] { pnlHeader, grpTime, grpService, pnlSummary, btnConfirm, btnCancel });
        CancelButton = btnCancel;
    }

    private Button CreateQuickDiscountButton(string text, int x, int y, decimal percent)
    {
        var btn = new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(58, 28),
            BackColor = Color.FromArgb(238, 242, 247),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.Click += (_, _) =>
        {
            decimal gross = _tienGioChoi + _tienDichVu;
            decimal discount = Math.Round(gross * percent / 1000m, 0) * 1000m;
            _nudGiamGia.Value = Math.Min(_nudGiamGia.Maximum, discount);
        };
        return btn;
    }

    private void BindOrderItems()
    {
        var view = new DataView(_orderDetails);
        _dgvChiTiet.DataSource = view;
        _tienDichVu = _hoaDonBus.CalculateServiceTotal(_orderDetails);
        _lblTienDichVu.Text = $"Tổng tiền dịch vụ: {_tienDichVu:N0} đ";
    }

    private void RecalculateTotals()
    {
        var (tongPhut, soGio, tienGio) = _hoaDonBus.CalculatePlayFee(
            _invoice.GioBatDau,
            _checkoutTime,
            _table.GiaTheoGio,
            _rbBlock15.Checked);

        _tienGioChoi = tienGio;
        _lblPlayDuration.Text = $"Thực tế: {tongPhut:N1} phút";
        _lblBillableHours.Text = $"Giờ tính tiền: {soGio:0.##} giờ";
        _lblTienGio.Text = $"Tiền giờ: {_tienGioChoi:N0} đ";
        UpdateFinalAmount();
    }

    private void UpdateFinalAmount()
    {
        decimal gross = _tienGioChoi + _tienDichVu;
        decimal discount = _nudGiamGia.Value;
        decimal net = Math.Max(0m, gross - discount);
        _lblTongThanhToan.Text = $"{net:N0} đ";
    }

    private void BtnConfirm_Click(object? sender, EventArgs e)
    {
        decimal gross = _tienGioChoi + _tienDichVu;
        decimal discount = _nudGiamGia.Value;
        if (discount > gross)
        {
            MessageBox.Show("Tiền giảm giá không được lớn hơn tổng tiền hóa đơn.", "Cảnh báo",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _hoaDonBus.Checkout(_invoice.MaHD, _table.MaBan, _tienGioChoi, _tienDichVu, discount);
            MessageBox.Show(
                $"Thanh toán thành công hóa đơn #{_invoice.MaHD} ({_table.TenBan})!\n" +
                $"Tổng thu: {(gross - discount):N0} đ",
                "Hoàn tất thanh toán",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Giao dịch đã được Rollback an toàn.\nChi tiết lỗi: {ex.Message}",
                "Lỗi thanh toán (SqlTransaction)",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
