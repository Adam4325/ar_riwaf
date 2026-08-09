using AlRiwaf.Upj.Helpers;
using AlRiwaf.Upj.Models;
using AlRiwaf.Upj.Services;

namespace AlRiwaf.Upj.Forms;

public sealed class PemasukanForm : Form
{
    private readonly DateTimePicker _dt = new() { Format = DateTimePickerFormat.Short, Width = 120 };
    private readonly ComboBox _cboKelas = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly TextBox _txtJumlah = new() { Width = 160 };
    private readonly TextBox _txtKet = new() { Width = 260 };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AllowUserToAddRows = false };
    private int? _editId;

    public PemasukanForm()
    {
        Text = "Input Pemasukan Infak";
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 120, Padding = new Padding(8) };
        top.Controls.Add(Lbl("Tanggal"));
        top.Controls.Add(_dt);
        top.Controls.Add(Lbl("Kelas"));
        top.Controls.Add(_cboKelas);
        top.Controls.Add(Lbl("Jumlah"));
        top.Controls.Add(_txtJumlah);
        top.Controls.Add(Lbl("Keterangan"));
        top.Controls.Add(_txtKet);
        var btnSave = new Button { Text = "Simpan", Width = 90 };
        var btnNew = new Button { Text = "Baru", Width = 80 };
        var btnDel = new Button { Text = "Hapus", Width = 80 };
        btnSave.Click += (_, _) => Save();
        btnNew.Click += (_, _) => ClearEdit();
        btnDel.Click += (_, _) => Delete();
        top.Controls.Add(btnSave);
        top.Controls.Add(btnNew);
        top.Controls.Add(btnDel);

        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Id", HeaderText = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Tanggal", HeaderText = "Tanggal", Width = 100, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "NamaKelas", HeaderText = "Kelas", Width = 160 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Jumlah", HeaderText = "Jumlah", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Keterangan", HeaderText = "Keterangan", Width = 220 });
        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_grid.Rows[e.RowIndex].DataBoundItem is not Pemasukan p) return;
            _editId = p.Id;
            _dt.Value = p.Tanggal;
            _cboKelas.SelectedValue = p.KelasId;
            _txtJumlah.Text = p.Jumlah.ToString("0");
            _txtKet.Text = p.Keterangan ?? "";
        };

        Controls.Add(_grid);
        Controls.Add(top);
        LoadKelas();
        LoadData();
    }

    private static Label Lbl(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(3, 10, 4, 0) };

    private void LoadKelas()
    {
        var data = KelasRepository.GetAll(activeOnly: true);
        _cboKelas.DataSource = data;
        _cboKelas.DisplayMember = nameof(Kelas.NamaKelas);
        _cboKelas.ValueMember = nameof(Kelas.Id);
    }

    private void LoadData() => _grid.DataSource = PemasukanRepository.GetAll();

    private void ClearEdit()
    {
        _editId = null;
        _dt.Value = DateTime.Today;
        _txtJumlah.Clear();
        _txtKet.Clear();
    }

    private void Save()
    {
        if (_cboKelas.SelectedValue is null)
        {
            MessageBox.Show("Pilih kelas.");
            return;
        }
        if (!MoneyFormat.TryParse(_txtJumlah.Text, out var jumlah) || jumlah <= 0)
        {
            MessageBox.Show("Jumlah tidak valid.");
            return;
        }

        var kelasId = (int)_cboKelas.SelectedValue;
        var ket = string.IsNullOrWhiteSpace(_txtKet.Text) ? null : _txtKet.Text.Trim();
        if (_editId is null)
            PemasukanRepository.Insert(_dt.Value, kelasId, jumlah, ket, AppSession.Username);
        else
            PemasukanRepository.Update(_editId.Value, _dt.Value, kelasId, jumlah, ket);
        ClearEdit();
        LoadData();
    }

    private void Delete()
    {
        if (_editId is null) return;
        if (MessageBox.Show("Hapus pemasukan ini?", "Konfirmasi", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;
        PemasukanRepository.Delete(_editId.Value);
        ClearEdit();
        LoadData();
    }
}

public sealed class PengeluaranForm : Form
{
    private readonly DateTimePicker _dt = new() { Format = DateTimePickerFormat.Short, Width = 120 };
    private readonly ComboBox _cboCoa = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 360 };
    private readonly TextBox _txtJumlah = new() { Width = 160 };
    private readonly TextBox _txtKet = new() { Width = 240 };
    private readonly Label _hint = new() { AutoSize = true, ForeColor = Color.DimGray };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AllowUserToAddRows = false };
    private int? _editId;

    public PengeluaranForm()
    {
        Text = "Input Pengeluaran";
        var top = new Panel { Dock = DockStyle.Top, Height = 140, Padding = new Padding(8) };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 90, WrapContents = true };
        flow.Controls.Add(Lbl("Tanggal"));
        flow.Controls.Add(_dt);
        flow.Controls.Add(Lbl("COA"));
        flow.Controls.Add(_cboCoa);
        flow.Controls.Add(Lbl("Jumlah"));
        flow.Controls.Add(_txtJumlah);
        flow.Controls.Add(Lbl("Keterangan"));
        flow.Controls.Add(_txtKet);
        var btnSave = new Button { Text = "Simpan", Width = 90 };
        var btnNew = new Button { Text = "Baru", Width = 80 };
        var btnDel = new Button { Text = "Hapus", Width = 80 };
        btnSave.Click += (_, _) => Save();
        btnNew.Click += (_, _) => ClearEdit();
        btnDel.Click += (_, _) => Delete();
        flow.Controls.Add(btnSave);
        flow.Controls.Add(btnNew);
        flow.Controls.Add(btnDel);
        _hint.Location = new Point(12, 100);
        _cboCoa.SelectedIndexChanged += (_, _) => UpdateHint();
        top.Controls.Add(_hint);
        top.Controls.Add(flow);

        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Id", HeaderText = "Id", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Tanggal", HeaderText = "Tanggal", Width = 100, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "KodeCoa", HeaderText = "Kode", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "NamaCoa", HeaderText = "Nama Pengeluaran", Width = 280 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Jumlah", HeaderText = "Jumlah", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Keterangan", HeaderText = "Keterangan", Width = 200 });
        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_grid.Rows[e.RowIndex].DataBoundItem is not Pengeluaran p) return;
            _editId = p.Id;
            _dt.Value = p.Tanggal;
            _cboCoa.SelectedValue = p.CoaId;
            _txtJumlah.Text = p.Jumlah.ToString("0");
            _txtKet.Text = p.Keterangan ?? "";
            UpdateHint();
        };

        Controls.Add(_grid);
        Controls.Add(top);
        LoadCoa();
        LoadData();
        UpdateHint();
    }

    private static Label Lbl(string t) => new() { Text = t, AutoSize = true, Margin = new Padding(3, 10, 4, 0) };

    private void LoadCoa()
    {
        var data = CoaRepository.GetAll(activeOnly: true);
        _cboCoa.DataSource = data;
        _cboCoa.DisplayMember = nameof(Coa.Display);
        _cboCoa.ValueMember = nameof(Coa.Id);
    }

    private void LoadData() => _grid.DataSource = PengeluaranRepository.GetAll();

    private void UpdateHint()
    {
        if (_cboCoa.SelectedItem is not Coa coa)
        {
            _hint.Text = "";
            return;
        }
        var summary = BalanceService.GetSummary(DateTime.Today.AddYears(-50), DateTime.Today.AddYears(50));
        var suggest = Math.Round(summary.TotalPemasukanAll * coa.Persen / 100m, 0);
        var available = BalanceService.GetAvailableForExpense(_editId);
        _hint.Text =
            $"Panduan {coa.Persen:0.##}% dari total pemasukan ({MoneyFormat.Rp(summary.TotalPemasukanAll)}) ≈ {MoneyFormat.Rp(suggest)}. " +
            $"Sisa saldo tersedia: {MoneyFormat.Rp(available)}";
    }

    private void ClearEdit()
    {
        _editId = null;
        _dt.Value = DateTime.Today;
        _txtJumlah.Clear();
        _txtKet.Clear();
        UpdateHint();
    }

    private void Save()
    {
        if (_cboCoa.SelectedValue is null)
        {
            MessageBox.Show("Pilih COA.");
            return;
        }
        if (!MoneyFormat.TryParse(_txtJumlah.Text, out var jumlah) || jumlah <= 0)
        {
            MessageBox.Show("Jumlah tidak valid.");
            return;
        }

        var available = BalanceService.GetAvailableForExpense(_editId);
        if (jumlah > available)
        {
            MessageBox.Show(
                $"Pengeluaran tidak boleh melebihi pemasukan.\n\n" +
                $"Sisa saldo tersedia: {MoneyFormat.Rp(available)}\n" +
                $"Jumlah diajukan: {MoneyFormat.Rp(jumlah)}",
                "Saldo tidak cukup",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        var coaId = (int)_cboCoa.SelectedValue;
        var ket = string.IsNullOrWhiteSpace(_txtKet.Text) ? null : _txtKet.Text.Trim();
        if (_editId is null)
            PengeluaranRepository.Insert(_dt.Value, coaId, jumlah, ket, AppSession.Username);
        else
            PengeluaranRepository.Update(_editId.Value, _dt.Value, coaId, jumlah, ket);
        ClearEdit();
        LoadData();
        UpdateHint();
    }

    private void Delete()
    {
        if (_editId is null) return;
        if (MessageBox.Show("Hapus pengeluaran ini?", "Konfirmasi", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;
        PengeluaranRepository.Delete(_editId.Value);
        ClearEdit();
        LoadData();
        UpdateHint();
    }
}
