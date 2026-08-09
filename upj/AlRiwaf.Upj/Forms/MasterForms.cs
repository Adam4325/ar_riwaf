using AlRiwaf.Upj.Models;
using AlRiwaf.Upj.Services;

namespace AlRiwaf.Upj.Forms;

public sealed class KelasForm : Form
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AllowUserToAddRows = false };
    private readonly TextBox _txtNama = new() { Width = 260 };
    private readonly CheckBox _chkActive = new() { Text = "Aktif", Checked = true, AutoSize = true };
    private int? _editId;

    public KelasForm()
    {
        Text = "Master Kelas";
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 90, Padding = new Padding(8), WrapContents = false };
        top.Controls.Add(new Label { Text = "Nama Kelas", AutoSize = true, Margin = new Padding(3, 10, 8, 0) });
        top.Controls.Add(_txtNama);
        top.Controls.Add(_chkActive);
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
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "NamaKelas", HeaderText = "Nama Kelas", Width = 280 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { DataPropertyName = "IsActive", HeaderText = "Aktif", Width = 60 });
        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_grid.Rows[e.RowIndex].DataBoundItem is not Kelas k) return;
            _editId = k.Id;
            _txtNama.Text = k.NamaKelas;
            _chkActive.Checked = k.IsActive;
        };

        Controls.Add(_grid);
        Controls.Add(top);
        LoadData();
    }

    private void LoadData() => _grid.DataSource = KelasRepository.GetAll();

    private void ClearEdit()
    {
        _editId = null;
        _txtNama.Clear();
        _chkActive.Checked = true;
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_txtNama.Text))
        {
            MessageBox.Show("Nama kelas wajib diisi.");
            return;
        }

        try
        {
            if (_editId is null)
                KelasRepository.Insert(_txtNama.Text);
            else
                KelasRepository.Update(_editId.Value, _txtNama.Text, _chkActive.Checked);
            ClearEdit();
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Gagal simpan");
        }
    }

    private void Delete()
    {
        if (_editId is null) return;
        if (MessageBox.Show("Hapus kelas ini?", "Konfirmasi", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;
        try
        {
            KelasRepository.Delete(_editId.Value);
            ClearEdit();
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Tidak bisa hapus (mungkin masih dipakai transaksi).\n" + ex.Message);
        }
    }
}

public sealed class CoaForm : Form
{
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AllowUserToAddRows = false };
    private readonly TextBox _txtKode = new() { Width = 80 };
    private readonly TextBox _txtNama = new() { Width = 280 };
    private readonly NumericUpDown _numPersen = new() { DecimalPlaces = 2, Maximum = 100, Width = 80 };
    private readonly CheckBox _chkActive = new() { Text = "Aktif", Checked = true, AutoSize = true };
    private int? _editId;

    public CoaForm()
    {
        Text = "Master COA";
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(8) };
        top.Controls.Add(new Label { Text = "Kode", AutoSize = true, Margin = new Padding(3, 10, 4, 0) });
        top.Controls.Add(_txtKode);
        top.Controls.Add(new Label { Text = "Nama", AutoSize = true, Margin = new Padding(8, 10, 4, 0) });
        top.Controls.Add(_txtNama);
        top.Controls.Add(new Label { Text = "%", AutoSize = true, Margin = new Padding(8, 10, 4, 0) });
        top.Controls.Add(_numPersen);
        top.Controls.Add(_chkActive);
        var btnSave = new Button { Text = "Simpan", Width = 90 };
        var btnNew = new Button { Text = "Baru", Width = 80 };
        var btnDel = new Button { Text = "Hapus", Width = 80 };
        btnSave.Click += (_, _) => Save();
        btnNew.Click += (_, _) => ClearEdit();
        btnDel.Click += (_, _) => Delete();
        top.Controls.Add(btnSave);
        top.Controls.Add(btnNew);
        top.Controls.Add(btnDel);

        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Id", HeaderText = "Id", Width = 40 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Kode", HeaderText = "Kode", Width = 60 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Nama", HeaderText = "Nama", Width = 320 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Persen", HeaderText = "%", Width = 70 });
        _grid.Columns.Add(new DataGridViewCheckBoxColumn { DataPropertyName = "IsActive", HeaderText = "Aktif", Width = 60 });
        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_grid.Rows[e.RowIndex].DataBoundItem is not Coa c) return;
            _editId = c.Id;
            _txtKode.Text = c.Kode;
            _txtNama.Text = c.Nama;
            _numPersen.Value = c.Persen;
            _chkActive.Checked = c.IsActive;
        };

        Controls.Add(_grid);
        Controls.Add(top);
        LoadData();
    }

    private void LoadData() => _grid.DataSource = CoaRepository.GetAll();

    private void ClearEdit()
    {
        _editId = null;
        _txtKode.Clear();
        _txtNama.Clear();
        _numPersen.Value = 0;
        _chkActive.Checked = true;
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_txtKode.Text) || string.IsNullOrWhiteSpace(_txtNama.Text))
        {
            MessageBox.Show("Kode dan nama wajib.");
            return;
        }

        try
        {
            if (_editId is null)
                CoaRepository.Insert(_txtKode.Text, _txtNama.Text, _numPersen.Value);
            else
                CoaRepository.Update(_editId.Value, _txtKode.Text, _txtNama.Text, _numPersen.Value, _chkActive.Checked);
            ClearEdit();
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Gagal simpan");
        }
    }

    private void Delete()
    {
        if (_editId is null) return;
        if (MessageBox.Show("Hapus COA ini?", "Konfirmasi", MessageBoxButtons.YesNo) != DialogResult.Yes)
            return;
        try
        {
            CoaRepository.Delete(_editId.Value);
            ClearEdit();
            LoadData();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Tidak bisa hapus (mungkin masih dipakai).\n" + ex.Message);
        }
    }
}
