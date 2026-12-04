using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using BilliardsClub.BUS;
using BilliardsClub.DTO;

namespace BilliardsClub.GUI;

public class frmStatistics : Form
{
    private readonly ThongKeBUS _bus = new();

    private DateTimePicker _dtpTuNgay = null!;
    private DateTimePicker _dtpDenNgay = null!;
    private ComboBox _cboLoaiBan = null!;
    private TabControl _tabMain = null!;

    // KPI Labels
    private Label _lblKpiTotalValue = null!;
    private Label _lblKpiTotalSub = null!;
    private Label _lblKpiHourValue = null!;
    private Label _lblKpiHourSub = null!;
    private Label _lblKpiServiceValue = null!;
    private Label _lblKpiServiceSub = null!;
    private Label _lblKpiCountValue = null!;
    private Label _lblKpiCountSub = null!;

    // Charts & Grids Tab 1
    private Chart _chartDailyRevenue = null!;
    private Chart _chartTableType = null!;
    private DataGridView _dgvHieuSuatBan = null!;
    private DataGridView _dgvDoanhThuNgay = null!;

    // Charts & Grids Tab 2
    private Chart _chartTopServices = null!;
    private Chart _chartGoldenHours = null!;
    private DataGridView _dgvCanhBaoTonKho = null!;

    // Cached current report data for CSV export
    private RevenueSummaryDTO _currentSummary = new();
    private List<DailyRevenueDTO> _currentDaily = new();
    private List<TableUtilizationDTO> _currentTableUtil = new();
    private List<LowStockItemDTO> _currentLowStock = new();

    public frmStatistics()
    {
        InitializeComponents();
        Load += (_, _) => LoadStatistics();
    }

    public void SelectTab(int index)
    {
        if (index >= 0 && index < _tabMain.TabPages.Count)
        {
            _tabMain.SelectedIndex = index;
        }
    }

    private void InitializeComponents()
    {
        Text = "Billiards Club Management System — Báo cáo & Thống kê Doanh thu";
        Size = new Size(1320, 820);
        MinimumSize = new Size(1120, 720);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(241, 245, 249);
        Font = new Font("Segoe UI", 9.5F);

        // Header
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 48,
            BackColor = Color.FromArgb(27, 58, 87),
            Padding = new Padding(16, 0, 16, 0)
        };
        pnlHeader.Controls.Add(new Label
        {
            Text = "PHÂN HỆ BÁO CÁO & THỐNG KÊ VẬN HÀNH KINH DOANH",
            UseMnemonic = false,
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        });

        // Filter Bar
        var pnlFilter = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(16, 10, 16, 10)
        };

        pnlFilter.Controls.Add(new Label { Text = "Từ ngày:", Location = new Point(16, 17), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
        _dtpTuNgay = new DateTimePicker
        {
            Location = new Point(88, 13),
            Width = 135,
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today.AddDays(-6)
        };

        pnlFilter.Controls.Add(new Label { Text = "Đến ngày:", Location = new Point(240, 17), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
        _dtpDenNgay = new DateTimePicker
        {
            Location = new Point(318, 13),
            Width = 135,
            Format = DateTimePickerFormat.Short,
            Value = DateTime.Today
        };

        pnlFilter.Controls.Add(new Label { Text = "Loại bàn:", Location = new Point(472, 17), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
        _cboLoaiBan = new ComboBox
        {
            Location = new Point(546, 13),
            Width = 165,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _cboLoaiBan.Items.AddRange(new object[] { "Tất cả bàn", "Pool (Lỗ)", "Carom (Phăng)", "Snooker" });
        _cboLoaiBan.SelectedIndex = 0;

        var flpFilterButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 1, 0, 0),
            BackColor = Color.Transparent
        };

        var btnFilter = new Button
        {
            Text = "Thống kê",
            Size = new Size(145, 34),
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Margin = new Padding(0, 0, 10, 0),
            Cursor = Cursors.Hand
        };
        btnFilter.FlatAppearance.BorderSize = 0;
        btnFilter.Click += (_, _) => LoadStatistics();

        var btnExport = new Button
        {
            Text = "Xuất Excel / CSV",
            Size = new Size(165, 34),
            BackColor = Color.FromArgb(25, 135, 84),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Margin = new Padding(0),
            Cursor = Cursors.Hand
        };
        btnExport.FlatAppearance.BorderSize = 0;
        btnExport.Click += BtnExportRevenueCsv_Click;

        flpFilterButtons.Controls.AddRange(new Control[] { btnFilter, btnExport });

        pnlFilter.Controls.AddRange(new Control[]
        {
            _dtpTuNgay, _dtpDenNgay, _cboLoaiBan, flpFilterButtons
        });

        // Main TabControl
        _tabMain = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9.8F, FontStyle.Bold),
            Padding = new Point(14, 6)
        };

        var tabRevenue = new TabPage("Cơ cấu Doanh thu & Hiệu suất Bàn")
        {
            BackColor = Color.FromArgb(241, 245, 249),
            Padding = new Padding(10)
        };
        BuildRevenueTab(tabRevenue);

        var tabServiceStock = new TabPage("Top Dịch vụ, Khung giờ Vàng & Cảnh báo Tồn kho")
        {
            BackColor = Color.FromArgb(241, 245, 249),
            Padding = new Padding(10)
        };
        BuildServiceAndStockTab(tabServiceStock);

        _tabMain.TabPages.Add(tabRevenue);
        _tabMain.TabPages.Add(tabServiceStock);

        Controls.Add(_tabMain);
        Controls.Add(pnlFilter);
        Controls.Add(pnlHeader);
    }

    private void BuildRevenueTab(TabPage tab)
    {
        // Root table layout: Row 0 = KPI cards (102px), Row 1 = Charts (50%), Row 2 = DataGridView (50%)
        var tlpRoot = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 106));
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 46));

        // Row 0: 4 KPI Cards
        var tlpKpi = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 8)
        };
        for (int i = 0; i < 4; i++)
        {
            tlpKpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        }

        tlpKpi.Controls.Add(CreateKpiCard("TỔNG DOANH THU", Color.FromArgb(232, 241, 252),
            Color.FromArgb(13, 110, 253), out _lblKpiTotalValue, out _lblKpiTotalSub), 0, 0);
        tlpKpi.Controls.Add(CreateKpiCard("DOANH THU TIỀN GIỜ", Color.FromArgb(232, 248, 238),
            Color.FromArgb(25, 135, 84), out _lblKpiHourValue, out _lblKpiHourSub), 1, 0);
        tlpKpi.Controls.Add(CreateKpiCard("DOANH THU DỊCH VỤ", Color.FromArgb(253, 237, 236),
            Color.FromArgb(220, 53, 69), out _lblKpiServiceValue, out _lblKpiServiceSub), 2, 0);
        tlpKpi.Controls.Add(CreateKpiCard("TỔNG LƯỢT KHÁCH", Color.FromArgb(255, 248, 225),
            Color.FromArgb(180, 83, 9), out _lblKpiCountValue, out _lblKpiCountSub), 3, 0);

        // Row 1: Two Charts (Left 64%, Right 36%)
        var tlpCharts = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 8)
        };
        tlpCharts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        tlpCharts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));

        _chartDailyRevenue = CreateBaseChart("BIỂU ĐỒ DOANH THU THEO NGÀY (TIỀN GIỜ VS. DỊCH VỤ)");
        var pnlDailyChart = WrapCard("BIỂU ĐỒ DOANH THU THEO NGÀY (TIỀN GIỜ VS. DỊCH VỤ)", _chartDailyRevenue);

        _chartTableType = CreateBaseChart("TỶ TRỌNG DOANH THU THEO LOẠI BÀN");
        var pnlPieChart = WrapCard("TỶ TRỌNG DOANH THU THEO LOẠI BÀN", _chartTableType);

        tlpCharts.Controls.Add(pnlDailyChart, 0, 0);
        tlpCharts.Controls.Add(pnlPieChart, 1, 0);

        // Row 2: Bottom TabControl with dgvHieuSuatBan & dgvDoanhThuNgay
        var tabBottom = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };

        var tpTables = new TabPage("Chi tiết hiệu suất khai thác từng bàn Bida (dgvHieuSuatBan)") { BackColor = Color.White };
        _dgvHieuSuatBan = CreateStyledGrid();
        _dgvHieuSuatBan.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "MaBan", HeaderText = "Mã Bàn", Width = 75 });
        _dgvHieuSuatBan.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "TenBan", HeaderText = "Tên Bàn", Width = 170 });
        _dgvHieuSuatBan.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "LoaiBan", HeaderText = "Loại Bàn", Width = 140 });
        _dgvHieuSuatBan.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "SoLuotMo",
            HeaderText = "Số Lượt Mở",
            Width = 110,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
        });
        _dgvHieuSuatBan.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "TongGioChoi",
            HeaderText = "Tổng Giờ Chơi",
            Width = 125,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N2", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvHieuSuatBan.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "DoanhThuGio",
            HeaderText = "Doanh Thu Giờ",
            Width = 155,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvHieuSuatBan.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "DoanhThuDichVu",
            HeaderText = "Doanh Thu Dịch Vụ",
            Width = 165,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvHieuSuatBan.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "TongCong",
            HeaderText = "Tổng Cộng",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Format = "N0",
                Alignment = DataGridViewContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            }
        });
        tpTables.Controls.Add(_dgvHieuSuatBan);

        var tpDaily = new TabPage("Bảng thống kê doanh thu theo từng ngày (dgvDoanhThuNgay)") { BackColor = Color.White };
        _dgvDoanhThuNgay = CreateStyledGrid();
        _dgvDoanhThuNgay.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "Ngay",
            HeaderText = "Ngày",
            Width = 130,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" }
        });
        _dgvDoanhThuNgay.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "SoHoaDon",
            HeaderText = "Số Hóa Đơn",
            Width = 120,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
        });
        _dgvDoanhThuNgay.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "TienGioChoi",
            HeaderText = "Tiền Giờ Chơi",
            Width = 180,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvDoanhThuNgay.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "TienDichVu",
            HeaderText = "Tiền Dịch Vụ",
            Width = 180,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvDoanhThuNgay.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "GiamGia",
            HeaderText = "Giảm Giá",
            Width = 140,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvDoanhThuNgay.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "TongDoanhThu",
            HeaderText = "Tổng Doanh Thu",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Format = "N0",
                Alignment = DataGridViewContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            }
        });
        tpDaily.Controls.Add(_dgvDoanhThuNgay);

        tabBottom.TabPages.Add(tpTables);
        tabBottom.TabPages.Add(tpDaily);

        tlpRoot.Controls.Add(tlpKpi, 0, 0);
        tlpRoot.Controls.Add(tlpCharts, 0, 1);
        tlpRoot.Controls.Add(tabBottom, 0, 2);
        tab.Controls.Add(tlpRoot);
    }

    private void BuildServiceAndStockTab(TabPage tab)
    {
        var tlpRoot = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        tlpRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

        var tlpCharts = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 8)
        };
        tlpCharts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tlpCharts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _chartTopServices = CreateBaseChart("TOP 5 DỊCH VỤ & ĐỒ UỐNG BÁN CHẠY NHẤT");
        var pnlTopServices = WrapCard("TOP 5 DỊCH VỤ & ĐỒ UỐNG BÁN CHẠY NHẤT", _chartTopServices);

        _chartGoldenHours = CreateBaseChart("PHÂN BỐ LƯỢT KHÁCH THEO KHUNG GIỜ TRONG NGÀY");
        var pnlGoldenHours = WrapCard("PHÂN BỐ LƯỢT KHÁCH THEO KHUNG GIỜ TRONG NGÀY", _chartGoldenHours);

        tlpCharts.Controls.Add(pnlTopServices, 0, 0);
        tlpCharts.Controls.Add(pnlGoldenHours, 1, 0);

        // Bottom: Low Stock Warning
        var pnlStockCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(10)
        };

        var pnlStockTop = new Panel
        {
            Dock = DockStyle.Top,
            Height = 40
        };

        pnlStockTop.Controls.Add(new Label
        {
            Text = "⚠ DANH SÁCH CẢNH BÁO TỒN KHO DƯỚI ĐỊNH MỨC (TonKho <= 10) - dgvCanhBaoTonKho",
            Location = new Point(4, 9),
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(185, 28, 28)
        });

        var btnExportStock = new Button
        {
            Text = "Xuất Phiếu Nhập Kho (CSV)",
            Dock = DockStyle.Right,
            Width = 225,
            BackColor = Color.FromArgb(220, 53, 69),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnExportStock.FlatAppearance.BorderSize = 0;
        btnExportStock.Click += BtnExportStockCsv_Click;
        pnlStockTop.Controls.Add(btnExportStock);

        _dgvCanhBaoTonKho = CreateStyledGrid();
        _dgvCanhBaoTonKho.ColumnHeadersHeight = 38;
        _dgvCanhBaoTonKho.CellFormatting += DgvCanhBaoTonKho_CellFormatting;
        _dgvCanhBaoTonKho.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "MaDV",
            HeaderText = "Mã DV",
            Width = 80,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
        });
        _dgvCanhBaoTonKho.Columns.Add(new DataGridViewTextBoxColumn
            { DataPropertyName = "TenDV", HeaderText = "Tên Dịch Vụ / Mặt Hàng", Width = 260 });
        _dgvCanhBaoTonKho.Columns.Add(new DataGridViewTextBoxColumn
            { DataPropertyName = "LoaiDV", HeaderText = "Nhóm Hàng", Width = 125 });
        _dgvCanhBaoTonKho.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "DonGia",
            HeaderText = "Đơn Giá Bán",
            Width = 130,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvCanhBaoTonKho.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "TonKho",
            HeaderText = "Tồn Kho Hiện Tại",
            Width = 150,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            }
        });
        _dgvCanhBaoTonKho.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "DinhMucToiThieu",
            HeaderText = "Định Mức Tối Thiểu",
            Width = 165,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
        });
        _dgvCanhBaoTonKho.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "TrangThaiCanhBao",
            HeaderText = "Trạng Thái Cảnh Báo",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            }
        });

        pnlStockCard.Controls.Add(_dgvCanhBaoTonKho);
        pnlStockCard.Controls.Add(pnlStockTop);

        tlpRoot.Controls.Add(tlpCharts, 0, 0);
        tlpRoot.Controls.Add(pnlStockCard, 0, 1);
        tab.Controls.Add(tlpRoot);
    }

    private static Panel CreateKpiCard(
        string title,
        Color bg,
        Color accent,
        out Label lblValue,
        out Label lblSub)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = bg,
            Margin = new Padding(4),
            Padding = new Padding(14, 10, 14, 10),
            BorderStyle = BorderStyle.FixedSingle
        };

        var lblTitle = new Label
        {
            Text = title,
            Dock = DockStyle.Top,
            Height = 20,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105)
        };

        lblValue = new Label
        {
            Text = "0 đ",
            Dock = DockStyle.Top,
            Height = 36,
            Font = new Font("Segoe UI", 17F, FontStyle.Bold),
            ForeColor = accent,
            TextAlign = ContentAlignment.MiddleLeft
        };

        lblSub = new Label
        {
            Text = "—",
            Dock = DockStyle.Bottom,
            Height = 20,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
            ForeColor = Color.FromArgb(71, 85, 105)
        };

        card.Controls.Add(lblSub);
        card.Controls.Add(lblValue);
        card.Controls.Add(lblTitle);
        return card;
    }

    private static Panel WrapCard(string title, Control inner)
    {
        var card = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(4),
            Padding = new Padding(8)
        };

        var lbl = new Label
        {
            Text = title,
            UseMnemonic = false,
            Dock = DockStyle.Top,
            Height = 24,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(27, 58, 87),
            TextAlign = ContentAlignment.MiddleCenter
        };

        inner.Dock = DockStyle.Fill;
        card.Controls.Add(inner);
        card.Controls.Add(lbl);
        return card;
    }

    private static Chart CreateBaseChart(string name)
    {
        var chart = new Chart
        {
            BackColor = Color.White,
            AntiAliasing = AntiAliasingStyles.All,
            TextAntiAliasingQuality = TextAntiAliasingQuality.High
        };
        var area = new ChartArea("MainArea")
        {
            BackColor = Color.White
        };
        area.AxisX.MajorGrid.LineColor = Color.FromArgb(235, 240, 245);
        area.AxisY.MajorGrid.LineColor = Color.FromArgb(235, 240, 245);
        area.AxisX.LabelStyle.Font = new Font("Segoe UI", 8.5F);
        area.AxisY.LabelStyle.Font = new Font("Segoe UI", 8.5F);
        chart.ChartAreas.Add(area);
        chart.Legends.Add(new Legend("MainLegend")
        {
            Docking = Docking.Top,
            Alignment = StringAlignment.Near,
            Font = new Font("Segoe UI", 8.5F)
        });
        return chart;
    }

    private static DataGridView CreateStyledGrid()
    {
        var dgv = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9F),
            RowTemplate = { Height = 28 }
        };
        dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(27, 58, 87);
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        dgv.ColumnHeadersHeight = 32;
        dgv.EnableHeadersVisualStyles = false;
        return dgv;
    }

    public void LoadStatistics()
    {
        try
        {
            DateTime from = _dtpTuNgay.Value.Date;
            DateTime to = _dtpDenNgay.Value.Date;
            string? loaiBan = _cboLoaiBan.SelectedItem?.ToString();

            _currentSummary = _bus.GetRevenueSummary(from, to, loaiBan);
            _currentDaily = _bus.GetDailyRevenue(from, to, loaiBan);
            var byType = _bus.GetRevenueByTableType(from, to);
            _currentTableUtil = _bus.GetTableUtilization(from, to, loaiBan);
            var goldenHours = _bus.GetGoldenHours(from, to, loaiBan);
            var topServices = _bus.GetTopSellingServices(from, to, 5);
            _currentLowStock = _bus.GetLowStockItems(10);

            BindKpis(_currentSummary);
            BindDailyChart(_currentDaily);
            BindTableTypePieChart(byType);

            _dgvHieuSuatBan.DataSource = null;
            _dgvHieuSuatBan.DataSource = _currentTableUtil;

            _dgvDoanhThuNgay.DataSource = null;
            _dgvDoanhThuNgay.DataSource = _currentDaily;

            BindTopServicesChart(topServices);
            BindGoldenHoursChart(goldenHours);

            _dgvCanhBaoTonKho.DataSource = null;
            _dgvCanhBaoTonKho.DataSource = _currentLowStock;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi tải báo cáo thống kê", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BindKpis(RevenueSummaryDTO s)
    {
        _lblKpiTotalValue.Text = $"{s.TongDoanhThu:N0} đ";
        if (s.DoanhThuKyTruoc > 0)
        {
            decimal growth = Math.Round((s.TongDoanhThu - s.DoanhThuKyTruoc) * 100m / s.DoanhThuKyTruoc, 1);
            string sign = growth >= 0 ? "+" : "";
            _lblKpiTotalSub.Text = $"{sign}{growth:0.0}% so với kỳ trước";
        }
        else
        {
            _lblKpiTotalSub.Text = $"Giảm giá đã áp dụng: {s.TongGiamGia:N0} đ";
        }

        _lblKpiHourValue.Text = $"{s.TongTienGioChoi:N0} đ";
        _lblKpiHourSub.Text = $"Chiếm {s.TyLeTienGio:0.0}% tổng thu";

        _lblKpiServiceValue.Text = $"{s.TongTienDichVu:N0} đ";
        _lblKpiServiceSub.Text = $"Chiếm {s.TyLeDichVu:0.0}% tổng thu";

        _lblKpiCountValue.Text = $"{s.SoLuotKhach} Hóa đơn";
        _lblKpiCountSub.Text = $"Trung bình {s.TrungBinhMoiHoaDon:N0} đ/hóa đơn";
    }

    private void BindDailyChart(List<DailyRevenueDTO> daily)
    {
        _chartDailyRevenue.Series.Clear();
        var area = _chartDailyRevenue.ChartAreas[0];
        area.AxisX.CustomLabels.Clear();
        area.AxisX.Title = "Ngày";
        area.AxisY.Title = "Doanh thu (Nghìn VNĐ)";
        area.AxisX.Interval = 1;
        area.AxisX.Minimum = 0.4;
        area.AxisX.Maximum = Math.Max(1.6, daily.Count + 0.6);

        var sHour = new Series("Tiền giờ chơi (Nghìn đ)")
        {
            ChartType = SeriesChartType.StackedColumn,
            Color = Color.FromArgb(46, 96, 158),
            IsValueShownAsLabel = false
        };
        sHour["PointWidth"] = "0.55";

        var sService = new Series("Tiền dịch vụ & đồ uống (Nghìn đ)")
        {
            ChartType = SeriesChartType.StackedColumn,
            Color = Color.FromArgb(242, 140, 40),
            IsValueShownAsLabel = true,
            Font = new Font("Segoe UI", 8.2F, FontStyle.Bold)
        };
        sService["PointWidth"] = "0.55";

        for (int i = 0; i < daily.Count; i++)
        {
            var d = daily[i];
            int xVal = i + 1;
            string label = d.Ngay.ToString("dd/MM");
            decimal hourK = Math.Round(d.TienGioChoi / 1000m, 0);
            decimal svcK = Math.Round(d.TienDichVu / 1000m, 0);
            decimal totalK = Math.Round(d.TongDoanhThu / 1000m, 0);

            sHour.Points.AddXY(xVal, hourK);
            int idx2 = sService.Points.AddXY(xVal, svcK);
            sService.Points[idx2].Label = $"{totalK:N0}k";
            area.AxisX.CustomLabels.Add(xVal - 0.5, xVal + 0.5, label);
        }

        _chartDailyRevenue.Series.Add(sHour);
        _chartDailyRevenue.Series.Add(sService);
    }

    private void BindTableTypePieChart(List<TableTypeRevenueDTO> types)
    {
        _chartTableType.Series.Clear();
        _chartTableType.Legends[0].Docking = Docking.Bottom;
        _chartTableType.Legends[0].Alignment = StringAlignment.Center;
        _chartTableType.Legends[0].Font = new Font("Segoe UI", 8.2F);

        var series = new Series("Tỷ trọng loại bàn")
        {
            ChartType = SeriesChartType.Pie,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            LabelForeColor = Color.White
        };
        series["PieLabelStyle"] = "Inside";
        series["PieStartAngle"] = "270";

        Color[] palette =
        {
            Color.FromArgb(62, 114, 196),
            Color.FromArgb(112, 173, 71),
            Color.FromArgb(255, 192, 0),
            Color.FromArgb(156, 39, 176)
        };

        decimal grandTotal = types.Sum(x => x.TongDoanhThu);
        for (int i = 0; i < types.Count; i++)
        {
            var item = types[i];
            int idx = series.Points.AddXY(i + 1, item.TongDoanhThu);
            series.Points[idx].Color = palette[i % palette.Length];
            decimal pct = grandTotal > 0 ? Math.Round(item.TongDoanhThu * 100m / grandTotal, 1) : 0m;
            series.Points[idx].Label = pct > 0 ? $"{pct:0.0}%" : "";
            series.Points[idx].LegendText = $"{item.LoaiBan} ({item.SoBan}): {item.TongDoanhThu / 1000m:N0}k";
        }

        _chartTableType.Series.Add(series);
    }

    private void BindTopServicesChart(List<TopServiceDTO> topList)
    {
        _chartTopServices.Series.Clear();
        _chartTopServices.Legends[0].Enabled = false;
        var area = _chartTopServices.ChartAreas[0];
        area.AxisX.CustomLabels.Clear();
        area.AxisX.Interval = 1;
        area.AxisX.Minimum = 0.4;
        area.AxisX.Maximum = Math.Max(1.6, topList.Count + 0.6);
        area.AxisX.Title = "";
        area.AxisY.Title = "Số lượng bán ra (Đơn vị)";

        var series = new Series("Top 5 dịch vụ")
        {
            ChartType = SeriesChartType.Bar,
            IsValueShownAsLabel = true,
            Font = new Font("Segoe UI", 8.8F, FontStyle.Bold)
        };
        series["PointWidth"] = "0.6";

        Color[] colors =
        {
            Color.FromArgb(220, 53, 69),
            Color.FromArgb(245, 130, 32),
            Color.FromArgb(59, 118, 214),
            Color.FromArgb(32, 156, 238),
            Color.FromArgb(108, 117, 125)
        };

        // Đảo thứ tự để món bán chạy nhất nằm trên cùng của Horizontal Bar Chart
        var ordered = topList.AsEnumerable().Reverse().ToList();
        decimal maxQty = ordered.Count > 0 ? ordered.Max(x => x.TongSoLuong) : 10;
        area.AxisY.Maximum = (double)(maxQty * 1.32m);

        for (int i = 0; i < ordered.Count; i++)
        {
            var item = ordered[i];
            int xVal = i + 1;
            int idx = series.Points.AddXY(xVal, item.TongSoLuong);
            series.Points[idx].Color = colors[(ordered.Count - 1 - i) % colors.Length];
            series.Points[idx].Label = $"{item.TongSoLuong} ({item.TongDoanhThu:N0} đ)";
            area.AxisX.CustomLabels.Add(xVal - 0.5, xVal + 0.5, item.TenDV);
        }

        _chartTopServices.Series.Add(series);
    }

    private void BindGoldenHoursChart(List<GoldenHourDTO> slots)
    {
        _chartGoldenHours.Series.Clear();
        _chartGoldenHours.Legends[0].Enabled = false;
        var area = _chartGoldenHours.ChartAreas[0];
        area.AxisX.CustomLabels.Clear();
        area.AxisX.Interval = 1;
        area.AxisX.Minimum = 0.4;
        area.AxisX.Maximum = Math.Max(1.6, slots.Count + 0.6);
        area.AxisY.Title = "Số lượt mở bàn (Hóa đơn)";

        var series = new Series("Khung giờ vàng")
        {
            ChartType = SeriesChartType.Column,
            IsValueShownAsLabel = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold)
        };
        series["PointWidth"] = "0.52";

        Color[] slotColors =
        {
            Color.FromArgb(148, 163, 184),
            Color.FromArgb(56, 163, 226),
            Color.FromArgb(220, 53, 69),
            Color.FromArgb(124, 58, 237)
        };

        int maxCount = slots.Count > 0 ? slots.Max(x => x.SoLuotMo) : 5;
        area.AxisY.Maximum = Math.Ceiling(maxCount * 1.2);

        for (int i = 0; i < slots.Count; i++)
        {
            var slot = slots[i];
            int xVal = i + 1;
            int idx = series.Points.AddXY(xVal, slot.SoLuotMo);
            series.Points[idx].Color = slotColors[i % slotColors.Length];
            series.Points[idx].Label = $"{slot.SoLuotMo} lượt";
            area.AxisX.CustomLabels.Add(xVal - 0.5, xVal + 0.5, slot.KhungGio);
        }

        _chartGoldenHours.Series.Add(series);
    }

    private void DgvCanhBaoTonKho_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _dgvCanhBaoTonKho.Rows[e.RowIndex].DataBoundItem is not LowStockItemDTO item)
        {
            return;
        }

        var row = _dgvCanhBaoTonKho.Rows[e.RowIndex];
        if (item.TonKho <= 5)
        {
            row.DefaultCellStyle.BackColor = Color.FromArgb(253, 232, 232);
            row.DefaultCellStyle.ForeColor = Color.FromArgb(185, 28, 28);
            row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(248, 180, 180);
            row.DefaultCellStyle.SelectionForeColor = Color.FromArgb(127, 29, 29);
        }
        else
        {
            row.DefaultCellStyle.BackColor = Color.FromArgb(255, 241, 242);
            row.DefaultCellStyle.ForeColor = Color.FromArgb(190, 18, 60);
            row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(254, 205, 211);
            row.DefaultCellStyle.SelectionForeColor = Color.FromArgb(136, 19, 55);
        }
    }

    private void BtnExportRevenueCsv_Click(object? sender, EventArgs e)
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"BaoCaoDoanhThu_{_dtpTuNgay.Value:yyyyMMdd}_{_dtpDenNgay.Value:yyyyMMdd}.csv"
        };

        if (sfd.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _bus.ExportRevenueReportCsv(
                sfd.FileName,
                _dtpTuNgay.Value.Date,
                _dtpDenNgay.Value.Date,
                _currentSummary,
                _currentDaily,
                _currentTableUtil);
            MessageBox.Show($"Đã xuất báo cáo doanh thu thành công:\n{sfd.FileName}", "Xuất CSV",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi xuất CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnExportStockCsv_Click(object? sender, EventArgs e)
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            FileName = $"PhieuNhapKho_CanhBao_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };

        if (sfd.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _bus.ExportLowStockCsv(sfd.FileName, _currentLowStock);
            MessageBox.Show($"Đã xuất phiếu đề xuất nhập kho thành công:\n{sfd.FileName}", "Xuất CSV",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi xuất CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
