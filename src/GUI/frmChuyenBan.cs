using System.Drawing;
using System.Windows.Forms;
using BilliardsClub.BUS;
using BilliardsClub.DTO;

namespace BilliardsClub.GUI;

public class frmChuyenBan : Form
{
    private readonly HoaDonBUS _hoaDonBus = new();
    private readonly BanBidaBUS _banBus = new();
    private readonly BanBidaDTO _sourceTable;
    private readonly int _maHD;

    private ComboBox _cboTargetTable = null!;
    private Button _btnConfirm = null!;

    public int TargetMaBan { get; private set; }

    public frmChuyenBan(BanBidaDTO sourceTable, int maHD)
    {
        _sourceTable = sourceTable;
        _maHD = maHD;
        InitializeComponents();
        LoadEmptyTables();
    }

    private void InitializeComponents()
    {
        Text = "Chuyển bàn Bida";
        Size = new Size(420, 235);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5F);

        var lblHeader = new Label
        {
            Text = $"CHUYỂN TỪ: {_sourceTable.TenBan} (HĐ #{_maHD})",
            Dock = DockStyle.Top,
            Height = 46,
            BackColor = Color.FromArgb(27, 58, 87),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(14, 0, 0, 0)
        };

        var lblPrompt = new Label
        {
            Text = "Chọn bàn trống muốn chuyển đến:",
            Location = new Point(20, 65),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
        };

        _cboTargetTable = new ComboBox
        {
            Location = new Point(20, 92),
            Width = 362,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10F)
        };

        _btnConfirm = new Button
        {
            Text = "Xác nhận chuyển",
            Location = new Point(160, 140),
            Size = new Size(135, 36),
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnConfirm.FlatAppearance.BorderSize = 0;
        _btnConfirm.Click += BtnConfirm_Click;

        var btnCancel = new Button
        {
            Text = "Hủy",
            Location = new Point(304, 140),
            Size = new Size(78, 36),
            BackColor = Color.FromArgb(108, 117, 125),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        btnCancel.FlatAppearance.BorderSize = 0;

        Controls.AddRange(new Control[] { lblHeader, lblPrompt, _cboTargetTable, _btnConfirm, btnCancel });
        CancelButton = btnCancel;
    }

    private void LoadEmptyTables()
    {
        var emptyTables = _banBus.GetEmptyTables();
        _cboTargetTable.DataSource = emptyTables;
        _cboTargetTable.DisplayMember = "TenBan";
        _cboTargetTable.ValueMember = "MaBan";

        if (emptyTables.Count == 0)
        {
            _btnConfirm.Enabled = false;
            MessageBox.Show("Hiện không có bàn trống nào để chuyển đến.", "Thông báo",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void BtnConfirm_Click(object? sender, EventArgs e)
    {
        if (_cboTargetTable.SelectedItem is not BanBidaDTO target)
        {
            return;
        }

        try
        {
            _hoaDonBus.TransferTable(_maHD, _sourceTable.MaBan, target.MaBan);
            TargetMaBan = target.MaBan;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Lỗi chuyển bàn", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
