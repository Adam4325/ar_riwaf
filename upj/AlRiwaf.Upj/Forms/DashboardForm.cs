using AlRiwaf.Upj.Helpers;
using AlRiwaf.Upj.Services;

namespace AlRiwaf.Upj.Forms;

public sealed class DashboardForm : Form
{
    private readonly DateTimePicker _from = new() { Format = DateTimePickerFormat.Short, Width = 120, Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1) };
    private readonly DateTimePicker _to = new() { Format = DateTimePickerFormat.Short, Width = 120, Value = DateTime.Today };
    private readonly Label _lblOnBook = new() { AutoSize = true, Font = new Font("Segoe UI Semibold", 12F) };
    private readonly Label _lblPeriod = new() { AutoSize = true, Font = new Font("Segoe UI Semibold", 12F) };
    private readonly Label _lblStats = new() { AutoSize = true };
    private readonly DataGridView _gridIn = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, AllowUserToAddRows = false };
    private readonly DataGridView _gridOut = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, AllowUserToAddRows = false };

    public DashboardForm()
    {
        Text = "Dashboard";
        var filter = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8) };
        filter.Controls.Add(new Label { Text = "Dari", AutoSize = true, Margin = new Padding(3, 10, 4, 0) });
        filter.Controls.Add(_from);
        filter.Controls.Add(new Label { Text = "Sampai", AutoSize = true, Margin = new Padding(8, 10, 4, 0) });
        filter.Controls.Add(_to);
        var btn = new Button { Text = "Tampilkan", Width = 100 };
        btn.Click += (_, _) => RefreshData();
        filter.Controls.Add(btn);

        var cards = new Panel { Dock = DockStyle.Top, Height = 110, Padding = new Padding(12) };
        _lblOnBook.Location = new Point(12, 8);
        _lblPeriod.Location = new Point(12, 40);
        _lblStats.Location = new Point(12, 72);
        cards.Controls.AddRange([_lblOnBook, _lblPeriod, _lblStats]);

        _gridIn.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Tanggal", HeaderText = "Tanggal", Width = 100, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" } });
        _gridIn.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "NamaKelas", HeaderText = "Kelas", Width = 140 });
        _gridIn.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Jumlah", HeaderText = "Jumlah", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
        _gridIn.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Keterangan", HeaderText = "Keterangan", Width = 200 });

        _gridOut.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Tanggal", HeaderText = "Tanggal", Width = 100, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" } });
        _gridOut.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "NamaCoa", HeaderText = "Nama Pengeluaran", Width = 240 });
        _gridOut.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Jumlah", HeaderText = "Jumlah", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });
        _gridOut.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Keterangan", HeaderText = "Keterangan", Width = 180 });

        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 480 };
        var left = new Panel { Dock = DockStyle.Fill };
        left.Controls.Add(_gridIn);
        left.Controls.Add(new Label { Text = "Detail Pemasukan Periode", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI Semibold", 10F), Padding = new Padding(8, 6, 0, 0) });
        var right = new Panel { Dock = DockStyle.Fill };
        right.Controls.Add(_gridOut);
        right.Controls.Add(new Label { Text = "Detail Pengeluaran Periode", Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI Semibold", 10F), Padding = new Padding(8, 6, 0, 0) });
        split.Panel1.Controls.Add(left);
        split.Panel2.Controls.Add(right);

        Controls.Add(split);
        Controls.Add(cards);
        Controls.Add(filter);
        RefreshData();
    }

    private void RefreshData()
    {
        if (_from.Value.Date > _to.Value.Date)
        {
            MessageBox.Show("Tanggal dari tidak boleh lebih besar dari sampai.");
            return;
        }

        var s = BalanceService.GetSummary(_from.Value, _to.Value);
        _lblOnBook.Text = $"Saldo On Book: {MoneyFormat.Rp(s.SaldoOnBook)}  (Pemasukan {MoneyFormat.Rp(s.TotalPemasukanAll)} − Pengeluaran {MoneyFormat.Rp(s.TotalPengeluaranAll)})";
        _lblPeriod.Text = $"Saldo Periode: {MoneyFormat.Rp(s.SaldoAkhirPeriode)}  (Awal {MoneyFormat.Rp(s.SaldoAwalPeriode)} + In {MoneyFormat.Rp(s.PemasukanPeriode)} − Out {MoneyFormat.Rp(s.PengeluaranPeriode)})";
        _lblStats.Text = $"Periode {_from.Value:dd/MM/yyyy} – {_to.Value:dd/MM/yyyy}: Pemasukan {MoneyFormat.Rp(s.PemasukanPeriode)} · Pengeluaran {MoneyFormat.Rp(s.PengeluaranPeriode)}";

        _gridIn.DataSource = PemasukanRepository.GetByRange(_from.Value, _to.Value);
        _gridOut.DataSource = PengeluaranRepository.GetByRange(_from.Value, _to.Value);
    }
}
