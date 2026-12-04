using System.Drawing;
using System.Windows.Forms;
using BilliardsClub.BUS;
using BilliardsClub.DTO;

namespace BilliardsClub.GUI;

public class frmQuanLyMenu : Form
{
    private readonly MenuDichVuBUS _menuBus = new();
    private List<MenuDichVuDTO> _allItems = new();
    private int _selectedMaDV;

    private TextBox _txtSearch = null!;
    private DataGridView _dgvMenu = null!;
    private TextBox _txtTenDV = null!;
    private ComboBox _cboLoaiDV = null!;
    private NumericUpDown _nudDonGia = null!;
    private NumericUpDown _nudTonKho = null!;
    private NumericUpDown _nudNhapThem = null!;

    public frmQuanLyMenu()
    {
        InitializeComponents();
        LoadMenuData();
    }

    private void InitializeComponents()
    {
        Text = "Quản lý Thực đơn & Tồn kho dịch vụ";
        Size = new Size(940, 580);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(245, 247, 250);
        Font = new Font("Segoe UI", 9.5F);

        var pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = Color.FromArgb(27, 58, 87),
            Padding = new Padding(16, 0, 16, 0)
        };
        pnlHeader.Controls.Add(new Label
        {
            Text = "QUẢN LÝ MENU ĐỒ UỐNG, ĐỒ ĂN & PHỤ KIỆN",
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 12F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        });

        var pnlSearch = new Panel
        {
            Location = new Point(16, 66),
            Size = new Size(575, 42),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        pnlSearch.Controls.Add(new Label
        {
            Text = "Tìm kiếm:",
            Location = new Point(10, 10),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        });
        _txtSearch = new TextBox
        {
            Location = new Point(90, 8),
            Width = 470,
            Font = new Font("Segoe UI", 9.5F)
        };
        _txtSearch.TextChanged += (_, _) => ApplyFilter();
        pnlSearch.Controls.Add(_txtSearch);

        _dgvMenu = new DataGridView
        {
            Location = new Point(16, 116),
            Size = new Size(575, 405),
            AutoGenerateColumns = false,
            AllowUserToAddRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        _dgvMenu.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(27, 58, 87);
        _dgvMenu.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _dgvMenu.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _dgvMenu.EnableHeadersVisualStyles = false;
        _dgvMenu.CellFormatting += DgvMenu_CellFormatting;
        _dgvMenu.SelectionChanged += DgvMenu_SelectionChanged;

        _dgvMenu.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "MaDV", HeaderText = "Mã", Width = 50 });
        _dgvMenu.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "TenDV", HeaderText = "Tên dịch vụ", Width = 225 });
        _dgvMenu.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "LoaiDV", HeaderText = "Nhóm hàng", Width = 105 });
        _dgvMenu.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "DonGia",
            HeaderText = "Đơn giá",
            Width = 105,
            DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _dgvMenu.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = "TonKho",
            HeaderText = "Tồn kho",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
        });

        // Right panel: Editor
        var grpEdit = new GroupBox
        {
            Text = "Thông tin mặt hàng",
            Location = new Point(604, 66),
            Size = new Size(308, 455),
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        };

        int y = 32;
        grpEdit.Controls.Add(new Label { Text = "Tên dịch vụ / Món:", Location = new Point(16, y), AutoSize = true, Font = new Font("Segoe UI", 9F) });
        _txtTenDV = new TextBox { Location = new Point(16, y + 22), Width = 274, Font = new Font("Segoe UI", 9.5F) };

        y += 62;
        grpEdit.Controls.Add(new Label { Text = "Loại dịch vụ:", Location = new Point(16, y), AutoSize = true, Font = new Font("Segoe UI", 9F) });
        _cboLoaiDV = new ComboBox
        {
            Location = new Point(16, y + 22),
            Width = 274,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5F)
        };
        _cboLoaiDV.Items.AddRange(new object[] { "Đồ uống", "Đồ ăn", "Phụ kiện" });
        _cboLoaiDV.SelectedIndex = 0;

        y += 62;
        grpEdit.Controls.Add(new Label { Text = "Đơn giá (VNĐ):", Location = new Point(16, y), AutoSize = true, Font = new Font("Segoe UI", 9F) });
        _nudDonGia = new NumericUpDown
        {
            Location = new Point(16, y + 22),
            Width = 274,
            Maximum = 100000000,
            Increment = 1000,
            ThousandsSeparator = true,
            Font = new Font("Segoe UI", 9.5F)
        };

        y += 62;
        grpEdit.Controls.Add(new Label { Text = "Tồn kho hiện tại:", Location = new Point(16, y), AutoSize = true, Font = new Font("Segoe UI", 9F) });
        _nudTonKho = new NumericUpDown
        {
            Location = new Point(16, y + 22),
            Width = 274,
            Maximum = 100000,
            Font = new Font("Segoe UI", 9.5F)
        };

        y += 66;
        var btnAdd = CreateActionBtn("Thêm mới", 16, y, 132, Color.FromArgb(40, 167, 69));
        btnAdd.Click += (_, _) => SaveItem(isNew: true);
        var btnUpdate = CreateActionBtn("Cập nhật", 158, y, 132, Color.FromArgb(13, 110, 253));
        btnUpdate.Click += (_, _) => SaveItem(isNew: false);

        y += 44;
        var btnDelete = CreateActionBtn("Xóa món", 16, y, 132, Color.FromArgb(220, 53, 69));
        btnDelete.Click += BtnDelete_Click;
        var btnClear = CreateActionBtn("Làm trắng", 158, y, 132, Color.FromArgb(108, 117, 125));
        btnClear.Click += (_, _) => ClearInputs();

        y += 58;
        grpEdit.Controls.Add(new Label
        {
            Text = "Nhập nhanh thêm vào kho:",
            Location = new Point(16, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            ForeColor = Color.FromArgb(27, 58, 87)
        });
        _nudNhapThem = new NumericUpDown
        {
            Location = new Point(16, y + 24),
            Width = 110,
            Minimum = 1,
            Maximum = 10000,
            Value = 20,
            Font = new Font("Segoe UI", 9.5F)
        };
        var btnRestock = CreateActionBtn("+ Nhập kho", 136, y + 22, 154, Color.FromArgb(25, 135, 84));
        btnRestock.Height = 30;
        btnRestock.Click += BtnRestock_Click;

        grpEdit.Controls.AddRange(new Control[]
        {
            _txtTenDV, _cboLoaiDV, _nudDonGia, _nudTonKho,
            btnAdd, btnUpdate, btnDelete, btnClear, _nudNhapThem, btnRestock
        });

        Controls.AddRange(new Control[] { pnlHeader, pnlSearch, _dgvMenu, grpEdit });
    }

    private static Button CreateActionBtn(string text, int x, int y, int width, Color bg)
    {
        var btn = new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(width, 35),
            BackColor = bg,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    private void LoadMenuData()
    {
        _allItems = _menuBus.GetAllMenu();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        string kw = _txtSearch.Text.Trim();
        var filtered = string.IsNullOrEmpty(kw)
            ? _allItems
            : _allItems.Where(x => x.TenDV.Contains(kw, StringComparison.OrdinalIgnoreCase)
                                || x.LoaiDV.Contains(kw, StringComparison.OrdinalIgnoreCase)).ToList();
        _dgvMenu.DataSource = null;
        _dgvMenu.DataSource = filtered;
    }

    private void DgvMenu_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _dgvMenu.Rows[e.RowIndex].DataBoundItem is not MenuDichVuDTO item)
        {
            return;
        }

        if (item.CoTruTonKho && item.TonKho <= 10)
        {
            _dgvMenu.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(253, 236, 234);
            _dgvMenu.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(183, 28, 28);
        }
    }

    private void DgvMenu_SelectionChanged(object? sender, EventArgs e)
    {
        if (_dgvMenu.CurrentRow?.DataBoundItem is not MenuDichVuDTO item)
        {
            return;
        }

        _selectedMaDV = item.MaDV;
        _txtTenDV.Text = item.TenDV;
        _cboLoaiDV.SelectedItem = item.LoaiDV;
        _nudDonGia.Value = Math.Min(_nudDonGia.Maximum, item.DonGia);
        _nudTonKho.Value = Math.Min(_nudTonKho.Maximum, item.TonKho);
    }

    private void ClearInputs()
    {
        _selectedMaDV = 0;
        _txtTenDV.Clear();
        _cboLoaiDV.SelectedIndex = 0;
        _nudDonGia.Value = 0;
        _nudTonKho.Value = 0;
        _txtTenDV.Focus();
    }

    private void SaveItem(bool isNew)
    {
        try
        {
            if (!isNew && _selectedMaDV <= 0)
            {
                MessageBox.Show("Vui lòng chọn mặt hàng cần cập nhật.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var dto = new MenuDichVuDTO
            {
                MaDV = isNew ? 0 : _selectedMaDV,
                TenDV = _txtTenDV.Text,
                LoaiDV = _cboLoaiDV.SelectedItem?.ToString() ?? "Đồ uống",
                DonGia = _nudDonGia.Value,
                TonKho = (int)_nudTonKho.Value
            };

            _menuBus.SaveMenuItem(dto);
            LoadMenuData();
            if (isNew)
            {
                ClearInputs();
            }

            MessageBox.Show(isNew ? "Đã thêm mặt hàng mới." : "Đã cập nhật thông tin mặt hàng.", "Thành công",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi lưu dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnDelete_Click(object? sender, EventArgs e)
    {
        if (_selectedMaDV <= 0)
        {
            return;
        }

        if (MessageBox.Show($"Bạn có chắc muốn xóa '{_txtTenDV.Text}'?", "Xác nhận xóa",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        try
        {
            _menuBus.DeleteMenuItem(_selectedMaDV);
            LoadMenuData();
            ClearInputs();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Không thể xóa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnRestock_Click(object? sender, EventArgs e)
    {
        if (_selectedMaDV <= 0)
        {
            MessageBox.Show("Vui lòng chọn mặt hàng trên bảng trước khi nhập kho.", "Thông báo",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _menuBus.Restock(_selectedMaDV, (int)_nudNhapThem.Value);
            LoadMenuData();
            MessageBox.Show("Đã cộng thêm số lượng vào tồn kho.", "Nhập kho thành công",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi nhập kho", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
