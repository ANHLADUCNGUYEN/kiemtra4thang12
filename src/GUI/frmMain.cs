using System.Data;
using System.Drawing;
using System.Windows.Forms;
using BilliardsClub.BUS;
using BilliardsClub.DTO;

namespace BilliardsClub.GUI;

public class frmMain : Form
{
    private readonly BanBidaBUS _banBus = new();
    private readonly MenuDichVuBUS _menuBus = new();
    private readonly HoaDonBUS _hoaDonBus = new();

    private List<BanBidaDTO> _allTables = new();
    private List<MenuDichVuDTO> _allMenu = new();
    private BanBidaDTO? _selectedTable;
    private HoaDonDTO? _currentInvoice;
    private DataTable? _currentOrderTable;
    private readonly List<TableCardControl> _tableCards = new();

    private readonly System.Windows.Forms.Timer _realtimeTimer = new() { Interval = 1000 };
    private SplitContainer _splitMain = null!;

    // Top Header Controls
    private Label _lblClock = null!;
    private Label _lblSummaryCounts = null!;

    // Left Grid Controls
    private ComboBox _cboFilterLoaiBan = null!;
    private FlowLayoutPanel _flpTables = null!;

    // Right Detail & Order Controls
    private Label _lblTableTitle = null!;
    private Label _lblTableMeta = null!;
    private Label _lblTableStatusBadge = null!;
    private Label _lblInvoiceInfo = null!;
    private Label _lblElapsedTime = null!;
    private Label _lblProvisionalHourFee = null!;

    private Button _btnMoBan = null!;
    private Button _btnChuyenBan = null!;
    private Button _btnThanhToan = null!;
    private Button _btnBaoTri = null!;

    private ComboBox _cboDichVu = null!;
    private NumericUpDown _nudSoLuong = null!;
    private Button _btnThemMon = null!;
    private Button _btnGiamSL = null!;
    private Button _btnXoaMon = null!;
    private DataGridView _dgvDichVu = null!;

    private Label _lblTienGioFooter = null!;
    private Label _lblTienDichVuFooter = null!;
    private Label _lblTongTamTinhFooter = null!;

    public frmMain()
    {
        InitializeComponents();
        _realtimeTimer.Tick += RealtimeTimer_Tick;
        Load += FrmMain_Load;
    }

    private void FrmMain_Load(object? sender, EventArgs e)
    {
        if (_splitMain.Width > 1050)
        {
            _splitMain.Panel1MinSize = 420;
            _splitMain.Panel2MinSize = 560;
            _splitMain.SplitterDistance = _splitMain.Width - 610;
        }
        LoadMenuDropdown();
        LoadTables();
        _realtimeTimer.Start();
    }

    private void InitializeComponents()
    {
        Text = "Billiards Club Management System — Sơ đồ Bàn & Gọi Dịch vụ";
        Size = new Size(1420, 820);
        MinimumSize = new Size(1240, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(241, 245, 249);
        Font = new Font("Segoe UI", 9.5F);

        // 1. TOP HEADER BAR
        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            BackColor = Color.FromArgb(27, 58, 87),
            Padding = new Padding(16, 8, 16, 8)
        };

        var lblTitle = new Label
        {
            Text = "HỆ THỐNG QUẢN LÝ BÀN BIDA & DỊCH VỤ GIẢI TRÍ",
            UseMnemonic = false,
            Location = new Point(16, 8),
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13.5F, FontStyle.Bold)
        };

        _lblSummaryCounts = new Label
        {
            Text = "Trống: 0 | Đang chơi: 0 | Bảo trì: 0",
            Location = new Point(18, 37),
            AutoSize = true,
            ForeColor = Color.FromArgb(191, 219, 254),
            Font = new Font("Segoe UI", 9F, FontStyle.Regular)
        };

        var flpHeaderRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 4, 0, 0),
            BackColor = Color.Transparent
        };

        _lblClock = new Label
        {
            Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
            Size = new Size(195, 38),
            ForeColor = Color.FromArgb(253, 224, 71),
            Font = new Font("Consolas", 9.8F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleRight,
            Margin = new Padding(0, 0, 10, 0)
        };

        var btnMenu = CreateHeaderButton("Quản lý Menu & Kho", 0, Color.FromArgb(16, 185, 129));
        btnMenu.Anchor = AnchorStyles.None;
        btnMenu.Width = 178;
        btnMenu.UseMnemonic = false;
        btnMenu.Margin = new Padding(0, 0, 8, 0);
        btnMenu.Click += (_, _) => OpenMenuManager();

        var btnStats = CreateHeaderButton("Báo cáo & Thống kê", 0, Color.FromArgb(59, 130, 246));
        btnStats.Anchor = AnchorStyles.None;
        btnStats.Width = 178;
        btnStats.UseMnemonic = false;
        btnStats.Margin = new Padding(0, 0, 8, 0);
        btnStats.Click += (_, _) => OpenStatistics();

        var btnRefresh = CreateHeaderButton("Làm mới", 0, Color.FromArgb(100, 116, 139));
        btnRefresh.Anchor = AnchorStyles.None;
        btnRefresh.Width = 100;
        btnRefresh.Margin = new Padding(0);
        btnRefresh.Click += (_, _) =>
        {
            LoadMenuDropdown();
            LoadTables(_selectedTable?.MaBan);
        };

        flpHeaderRight.Controls.AddRange(new Control[] { _lblClock, btnMenu, btnStats, btnRefresh });
        pnlHeader.Controls.AddRange(new Control[] { lblTitle, _lblSummaryCounts, flpHeaderRight });

        // 2. MAIN SPLIT CONTAINER
        _splitMain = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterWidth = 8,
            BackColor = Color.FromArgb(226, 232, 240)
        };

        // LEFT PANEL: SƠ ĐỒ BÀN
        var pnlLeft = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(241, 245, 249),
            Padding = new Padding(12)
        };

        var pnlFilterBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            BackColor = Color.White,
            Padding = new Padding(10, 8, 10, 8)
        };

        pnlFilterBar.Controls.Add(new Label
        {
            Text = "Loại bàn:",
            Location = new Point(12, 13),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        });

        _cboFilterLoaiBan = new ComboBox
        {
            Location = new Point(85, 9),
            Width = 175,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5F)
        };
        _cboFilterLoaiBan.Items.AddRange(new object[] { "Tất cả bàn", "Pool (Lỗ)", "Carom (Phăng)", "Snooker" });
        _cboFilterLoaiBan.SelectedIndex = 0;
        _cboFilterLoaiBan.SelectedIndexChanged += (_, _) => RenderTableGrid();

        var lblLegendEmpty = CreateLegendBadge("Trống (#28A745)", Color.FromArgb(40, 167, 69), 285);
        var lblLegendPlaying = CreateLegendBadge("Đang chơi (#DC3545)", Color.FromArgb(220, 53, 69), 415);
        var lblLegendMaint = CreateLegendBadge("Bảo trì (#6C757D)", Color.FromArgb(108, 117, 125), 565);

        pnlFilterBar.Controls.AddRange(new Control[]
        {
            _cboFilterLoaiBan, lblLegendEmpty, lblLegendPlaying, lblLegendMaint
        });

        _flpTables = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(8)
        };

        pnlLeft.Controls.Add(_flpTables);
        pnlLeft.Controls.Add(pnlFilterBar);
        _splitMain.Panel1.Controls.Add(pnlLeft);

        // RIGHT PANEL: CHI TIẾT BÀN & GỌI DỊCH VỤ
        var pnlRight = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            Padding = new Padding(14)
        };

        // Card thông tin bàn đang chọn
        var pnlTableInfo = new Panel
        {
            Dock = DockStyle.Top,
            Height = 165,
            BackColor = Color.FromArgb(248, 250, 252),
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(12)
        };

        _lblTableTitle = new Label
        {
            Text = "Chưa chọn bàn",
            Location = new Point(12, 10),
            Size = new Size(340, 28),
            Font = new Font("Segoe UI", 13F, FontStyle.Bold),
            ForeColor = Color.FromArgb(15, 23, 42)
        };

        _lblTableStatusBadge = new Label
        {
            Text = "—",
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(pnlTableInfo.Width - 148, 10),
            Size = new Size(135, 26),
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(108, 117, 125),
            TextAlign = ContentAlignment.MiddleCenter
        };

        _lblTableMeta = new Label
        {
            Text = "Vui lòng chọn một bàn từ sơ đồ bên trái",
            Location = new Point(12, 40),
            Size = new Size(540, 20),
            Font = new Font("Segoe UI", 9.2F),
            ForeColor = Color.FromArgb(71, 85, 105)
        };

        _lblInvoiceInfo = new Label
        {
            Text = "Hóa đơn: —",
            Location = new Point(12, 64),
            Size = new Size(275, 22),
            Font = new Font("Segoe UI", 9.2F)
        };

        _lblElapsedTime = new Label
        {
            Text = "Thời gian chơi: 00:00:00",
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(pnlTableInfo.Width - 262, 64),
            Size = new Size(250, 22),
            Font = new Font("Consolas", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(220, 53, 69),
            TextAlign = ContentAlignment.MiddleRight
        };

        _lblProvisionalHourFee = new Label
        {
            Text = "Tiền giờ tạm tính: 0 đ",
            Location = new Point(12, 88),
            Size = new Size(540, 20),
            Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
            ForeColor = Color.FromArgb(13, 110, 253)
        };

        _btnMoBan = CreateTableActionButton("Mở bàn", 12, 118, 120, Color.FromArgb(40, 167, 69));
        _btnMoBan.Click += BtnMoBan_Click;

        _btnChuyenBan = CreateTableActionButton("Chuyển bàn", 138, 118, 126, Color.FromArgb(13, 110, 253));
        _btnChuyenBan.Click += BtnChuyenBan_Click;

        _btnThanhToan = CreateTableActionButton("Thanh toán", 270, 118, 134, Color.FromArgb(220, 53, 69));
        _btnThanhToan.Click += BtnThanhToan_Click;

        _btnBaoTri = CreateTableActionButton("Bảo trì", 410, 118, 124, Color.FromArgb(108, 117, 125));
        _btnBaoTri.Click += BtnBaoTri_Click;

        pnlTableInfo.Controls.AddRange(new Control[]
        {
            _lblTableTitle, _lblTableStatusBadge, _lblTableMeta, _lblInvoiceInfo,
            _lblElapsedTime, _lblProvisionalHourFee,
            _btnMoBan, _btnChuyenBan, _btnThanhToan, _btnBaoTri
        });

        // Khu vực gọi món (Disconnected Model)
        var pnlOrderControls = new Panel
        {
            Dock = DockStyle.Top,
            Height = 104,
            Padding = new Padding(0, 10, 0, 8)
        };

        pnlOrderControls.Controls.Add(new Label
        {
            Text = "GỌI ĐỒ UỐNG / ĐỒ ĂN / PHỤ KIỆN (MÔ HÌNH NGẮT KẾT NỐI)",
            UseMnemonic = false,
            Location = new Point(0, 8),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(27, 58, 87)
        });

        _cboDichVu = new ComboBox
        {
            Location = new Point(0, 32),
            Width = 355,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5F)
        };

        _nudSoLuong = new NumericUpDown
        {
            Location = new Point(362, 32),
            Width = 60,
            Minimum = 1,
            Maximum = 99,
            Value = 1,
            Font = new Font("Segoe UI", 9.5F)
        };

        _btnThemMon = CreateTableActionButton("+ Thêm món", 428, 30, 122, Color.FromArgb(25, 135, 84));
        _btnThemMon.Height = 30;
        _btnThemMon.Click += BtnThemMon_Click;

        _btnGiamSL = CreateTableActionButton("- Giảm SL", 0, 68, 115, Color.FromArgb(245, 158, 11));
        _btnGiamSL.Height = 29;
        _btnGiamSL.Click += BtnGiamSL_Click;

        _btnXoaMon = CreateTableActionButton("Xóa món", 124, 68, 115, Color.FromArgb(220, 53, 69));
        _btnXoaMon.Height = 29;
        _btnXoaMon.Click += BtnXoaMon_Click;

        pnlOrderControls.Controls.AddRange(new Control[]
        {
            _cboDichVu, _nudSoLuong, _btnThemMon, _btnGiamSL, _btnXoaMon
        });

        // DataGridView chi tiết dịch vụ (AutoGenerateColumns = false)
        _dgvDichVu = new DataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9F)
        };
        _dgvDichVu.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(27, 58, 87);
        _dgvDichVu.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _dgvDichVu.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _dgvDichVu.EnableHeadersVisualStyles = false;

        _dgvDichVu.Columns.Add(new DataGridViewTextBoxColumn
            { Name = "colMaDV", DataPropertyName = "MaDV", Visible = false });
        _dgvDichVu.Columns.Add(new DataGridViewTextBoxColumn
            { Name = "colTenDV", DataPropertyName = "TenDV", HeaderText = "Tên món / Dịch vụ", Width = 175 });
        _dgvDichVu.Columns.Add(new DataGridViewTextBoxColumn
            { Name = "colLoaiDV", DataPropertyName = "LoaiDV", HeaderText = "Nhóm", Width = 78 });
        _dgvDichVu.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colSoLuong",
            DataPropertyName = "SoLuong",
            HeaderText = "SL",
            Width = 42,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
        });
        _dgvDichVu.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colDonGia",
            DataPropertyName = "DonGia",
            HeaderText = "Đơn giá",
            Width = 85,
            DefaultCellStyle = new DataGridViewCellStyle
                { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvDichVu.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colThanhTien",
            DataPropertyName = "ThanhTien",
            HeaderText = "Thành tiền",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            DefaultCellStyle = new DataGridViewCellStyle
                { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });

        // Footer tổng kết tạm tính
        var pnlFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 86,
            BackColor = Color.FromArgb(248, 250, 252),
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(12, 8, 12, 8)
        };

        _lblTienGioFooter = new Label
        {
            Text = "Tiền giờ tạm tính (15p/block): 0 đ",
            Location = new Point(12, 8),
            Size = new Size(510, 20),
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(51, 65, 85)
        };

        _lblTienDichVuFooter = new Label
        {
            Text = "Tiền dịch vụ & đồ uống: 0 đ",
            UseMnemonic = false,
            Location = new Point(12, 30),
            Size = new Size(540, 20),
            Font = new Font("Segoe UI", 9.5F),
            ForeColor = Color.FromArgb(51, 65, 85)
        };

        _lblTongTamTinhFooter = new Label
        {
            Text = "TỔNG TẠM TÍNH: 0 đ",
            Location = new Point(12, 54),
            Size = new Size(540, 26),
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            ForeColor = Color.FromArgb(220, 53, 69)
        };

        pnlFooter.Controls.AddRange(new Control[]
        {
            _lblTienGioFooter, _lblTienDichVuFooter, _lblTongTamTinhFooter
        });

        // Thứ tự Add ảnh hưởng Dock layout: Fill trước, Top/Bottom sau hoặc ngược lại đúng thứ tự Dock
        pnlRight.Controls.Add(_dgvDichVu);
        pnlRight.Controls.Add(pnlOrderControls);
        pnlRight.Controls.Add(pnlTableInfo);
        pnlRight.Controls.Add(pnlFooter);

        _splitMain.Panel2.Controls.Add(pnlRight);

        Controls.Add(_splitMain);
        Controls.Add(pnlHeader);
    }

    private static Button CreateHeaderButton(string text, int x, Color bg)
    {
        var btn = new Button
        {
            Text = text,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(x, 12),
            Size = new Size(162, 38),
            BackColor = bg,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    private static Label CreateLegendBadge(string text, Color bg, int x)
    {
        return new Label
        {
            Text = text,
            Location = new Point(x, 11),
            AutoSize = true,
            BackColor = bg,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.2F, FontStyle.Bold),
            Padding = new Padding(6, 3, 6, 3)
        };
    }

    private static Button CreateTableActionButton(string text, int x, int y, int width, Color bg)
    {
        var btn = new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(width, 34),
            BackColor = bg,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    public void LoadMenuDropdown()
    {
        try
        {
            _allMenu = _menuBus.GetAllMenu();
            _cboDichVu.DataSource = null;
            _cboDichVu.DataSource = _allMenu;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể tải danh sách dịch vụ: {ex.Message}", "Lỗi CSDL",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void LoadTables(int? selectMaBan = null)
    {
        try
        {
            _allTables = _banBus.GetAllTables();

            int emptyCount = _allTables.Count(t => t.TrangThai == "Trống");
            int playingCount = _allTables.Count(t => t.TrangThai == "Đang chơi");
            int maintCount = _allTables.Count(t => t.TrangThai == "Bảo trì");
            _lblSummaryCounts.Text = $"Trống: {emptyCount}  |  Đang chơi: {playingCount}  |  Bảo trì: {maintCount}";

            RenderTableGrid();

            int targetId = selectMaBan ?? _selectedTable?.MaBan ?? (_allTables.FirstOrDefault()?.MaBan ?? 0);
            if (targetId > 0)
            {
                SelectTableById(targetId);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể kết nối CSDL BilliardsDB.\nVui lòng kiểm tra SQL Server và ScriptDB.sql.\n\nChi tiết: {ex.Message}",
                "Lỗi kết nối CSDL", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RenderTableGrid()
    {
        string filter = _cboFilterLoaiBan.SelectedItem?.ToString() ?? "Tất cả bàn";
        var filtered = filter == "Tất cả bàn"
            ? _allTables
            : _allTables.Where(t => t.LoaiBan == filter).ToList();

        _flpTables.SuspendLayout();
        _flpTables.Controls.Clear();
        _tableCards.Clear();

        foreach (var table in filtered)
        {
            var card = new TableCardControl(table);
            card.TableSelected += (_, selected) => SelectTableById(selected.MaBan);
            card.SetSelected(_selectedTable != null && _selectedTable.MaBan == table.MaBan);
            _tableCards.Add(card);
            _flpTables.Controls.Add(card);
        }

        _flpTables.ResumeLayout();
    }

    public void SelectTableById(int maBan)
    {
        _selectedTable = _allTables.FirstOrDefault(t => t.MaBan == maBan);
        foreach (var card in _tableCards)
        {
            card.SetSelected(_selectedTable != null && card.TableData.MaBan == _selectedTable.MaBan);
        }

        RefreshSelectedTablePanel();
    }

    private void RefreshSelectedTablePanel()
    {
        if (_selectedTable == null)
        {
            _lblTableTitle.Text = "Chưa chọn bàn";
            _lblTableMeta.Text = "Vui lòng chọn một bàn từ sơ đồ bên trái";
            _lblTableStatusBadge.Text = "—";
            _lblTableStatusBadge.BackColor = Color.FromArgb(108, 117, 125);
            _btnMoBan.Enabled = false;
            _btnChuyenBan.Enabled = false;
            _btnThanhToan.Enabled = false;
            _btnBaoTri.Enabled = false;
            SetOrderControlsEnabled(false);
            _dgvDichVu.DataSource = null;
            return;
        }

        _lblTableTitle.Text = _selectedTable.TenBan;
        _lblTableMeta.Text = $"Loại: {_selectedTable.LoaiBan}  |  Giá: {_selectedTable.GiaTheoGio:N0} đ/giờ";
        _lblTableStatusBadge.Text = _selectedTable.TrangThai.ToUpperInvariant();
        _lblTableStatusBadge.BackColor = _selectedTable.TrangThai switch
        {
            "Trống" => Color.FromArgb(40, 167, 69),
            "Đang chơi" => Color.FromArgb(220, 53, 69),
            _ => Color.FromArgb(108, 117, 125)
        };

        bool isEmpty = _selectedTable.TrangThai == "Trống";
        bool isPlaying = _selectedTable.TrangThai == "Đang chơi";
        bool isMaint = _selectedTable.TrangThai == "Bảo trì";

        _btnMoBan.Enabled = isEmpty; // Bàn Bảo trì hoặc Đang chơi sẽ bị vô hiệu hóa
        _btnChuyenBan.Enabled = isPlaying;
        _btnThanhToan.Enabled = isPlaying;
        _btnBaoTri.Enabled = !isPlaying;
        _btnBaoTri.Text = isMaint ? "Mở lại bàn" : "Bảo trì";

        if (isPlaying)
        {
            _currentInvoice = _hoaDonBus.GetOpenInvoiceByTable(_selectedTable.MaBan);
            if (_currentInvoice != null)
            {
                _lblInvoiceInfo.Text = $"HĐ #{_currentInvoice.MaHD} | Vào: {_currentInvoice.GioBatDau:HH:mm:ss}";
                _currentOrderTable = _hoaDonBus.GetOrderDetailsDataTable(_currentInvoice.MaHD);
                _dgvDichVu.DataSource = new DataView(_currentOrderTable);
                SetOrderControlsEnabled(true);
            }
            else
            {
                _currentOrderTable = null;
                _dgvDichVu.DataSource = null;
                SetOrderControlsEnabled(false);
            }
        }
        else
        {
            _currentInvoice = null;
            _currentOrderTable = null;
            _dgvDichVu.DataSource = null;
            _lblInvoiceInfo.Text = isMaint ? "Bàn đang bảo trì kỹ thuật" : "Bàn trống — Sẵn sàng phục vụ";
            _lblElapsedTime.Text = "Thời gian chơi: 00:00:00";
            _lblProvisionalHourFee.Text = "Tiền giờ tạm tính: 0 đ";
            SetOrderControlsEnabled(false);
        }

        UpdateLiveTotals();
    }

    private void SetOrderControlsEnabled(bool enabled)
    {
        _cboDichVu.Enabled = enabled;
        _nudSoLuong.Enabled = enabled;
        _btnThemMon.Enabled = enabled;
        _btnGiamSL.Enabled = enabled;
        _btnXoaMon.Enabled = enabled;
    }

    private void RealtimeTimer_Tick(object? sender, EventArgs e)
    {
        _lblClock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");

        foreach (var card in _tableCards)
        {
            card.UpdateElapsedDisplay();
        }

        UpdateLiveTotals();
    }

    private void UpdateLiveTotals()
    {
        decimal serviceTotal = _hoaDonBus.CalculateServiceTotal(_currentOrderTable);

        if (_selectedTable != null && _selectedTable.TrangThai == "Đang chơi" && _currentInvoice != null)
        {
            DateTime now = DateTime.Now;
            TimeSpan elapsed = now - _currentInvoice.GioBatDau;
            if (elapsed < TimeSpan.Zero)
            {
                elapsed = TimeSpan.Zero;
            }

            _lblElapsedTime.Text =
                $"Thời gian chơi: {(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";

            var (_, soGio, tienGio) = _hoaDonBus.CalculatePlayFee(
                _currentInvoice.GioBatDau, now, _selectedTable.GiaTheoGio, round15MinuteBlock: true);

            _lblProvisionalHourFee.Text = $"Tiền giờ tạm tính ({soGio:0.##}h): {tienGio:N0} đ";
            _lblTienGioFooter.Text = $"Tiền giờ tạm tính (block 15p — {soGio:0.##} giờ): {tienGio:N0} đ";
            _lblTienDichVuFooter.Text = $"Tiền dịch vụ & đồ uống: {serviceTotal:N0} đ";
            _lblTongTamTinhFooter.Text = $"TỔNG TẠM TÍNH: {(tienGio + serviceTotal):N0} đ";
        }
        else
        {
            _lblTienGioFooter.Text = "Tiền giờ tạm tính (block 15p): 0 đ";
            _lblTienDichVuFooter.Text = "Tiền dịch vụ & đồ uống: 0 đ";
            _lblTongTamTinhFooter.Text = "TỔNG TẠM TÍNH: 0 đ";
        }
    }

    private void BtnMoBan_Click(object? sender, EventArgs e)
    {
        if (_selectedTable == null)
        {
            return;
        }

        try
        {
            _hoaDonBus.OpenTable(_selectedTable.MaBan);
            LoadTables(_selectedTable.MaBan);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Không thể mở bàn", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnChuyenBan_Click(object? sender, EventArgs e)
    {
        if (_selectedTable == null || _currentInvoice == null)
        {
            return;
        }

        using var dlg = new frmChuyenBan(_selectedTable, _currentInvoice.MaHD);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            LoadTables(dlg.TargetMaBan);
        }
    }

    private void BtnThanhToan_Click(object? sender, EventArgs e)
    {
        if (_selectedTable == null || _currentInvoice == null || _currentOrderTable == null)
        {
            return;
        }

        using var dlg = new frmThanhToan(_selectedTable, _currentInvoice, _currentOrderTable);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            LoadMenuDropdown(); // Cập nhật lại tồn kho mới sau khi trừ kho
            LoadTables(_selectedTable.MaBan);
        }
    }

    private void BtnBaoTri_Click(object? sender, EventArgs e)
    {
        if (_selectedTable == null)
        {
            return;
        }

        try
        {
            bool enableMaint = _selectedTable.TrangThai != "Bảo trì";
            _banBus.ToggleMaintenance(_selectedTable.MaBan, enableMaint);
            LoadTables(_selectedTable.MaBan);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi trạng thái bàn", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnThemMon_Click(object? sender, EventArgs e)
    {
        if (_currentInvoice == null || _currentOrderTable == null || _cboDichVu.SelectedItem is not MenuDichVuDTO menu)
        {
            return;
        }

        try
        {
            int qty = (int)_nudSoLuong.Value;
            _hoaDonBus.AddOrderItem(_currentOrderTable, _currentInvoice.MaHD, menu.MaDV, qty);
            _nudSoLuong.Value = 1;
            UpdateLiveTotals();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Cảnh báo gọi món", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnGiamSL_Click(object? sender, EventArgs e)
    {
        if (_currentInvoice == null || _currentOrderTable == null || _dgvDichVu.CurrentRow == null)
        {
            return;
        }

        if (_dgvDichVu.CurrentRow.DataBoundItem is not DataRowView drv)
        {
            return;
        }

        try
        {
            int maDV = Convert.ToInt32(drv["MaDV"]);
            _hoaDonBus.AdjustOrderItemQuantity(_currentOrderTable, _currentInvoice.MaHD, maDV, -1);
            UpdateLiveTotals();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi cập nhật số lượng", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnXoaMon_Click(object? sender, EventArgs e)
    {
        if (_currentInvoice == null || _currentOrderTable == null || _dgvDichVu.CurrentRow == null)
        {
            return;
        }

        if (_dgvDichVu.CurrentRow.DataBoundItem is not DataRowView drv)
        {
            return;
        }

        string tenDV = drv["TenDV"]?.ToString() ?? "món này";
        if (MessageBox.Show($"Xóa '{tenDV}' khỏi hóa đơn #{_currentInvoice.MaHD}?", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            int maDV = Convert.ToInt32(drv["MaDV"]);
            _hoaDonBus.RemoveOrderItem(_currentOrderTable, _currentInvoice.MaHD, maDV);
            UpdateLiveTotals();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi xóa món", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    public void OpenMenuManager()
    {
        using var frm = new frmQuanLyMenu();
        frm.ShowDialog(this);
        LoadMenuDropdown();
    }

    public void OpenStatistics()
    {
        using var frm = new frmStatistics();
        frm.ShowDialog(this);
    }
}
