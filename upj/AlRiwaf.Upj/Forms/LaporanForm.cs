using System.Diagnostics;
using System.Drawing.Printing;
using AlRiwaf.Upj.Helpers;
using AlRiwaf.Upj.Models;
using AlRiwaf.Upj.Services;

namespace AlRiwaf.Upj.Forms;

public sealed class LaporanForm : Form
{
    private readonly DateTimePicker _from = new() { Format = DateTimePickerFormat.Short, Width = 120, Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1) };
    private readonly DateTimePicker _to = new() { Format = DateTimePickerFormat.Short, Width = 120, Value = DateTime.Today };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoGenerateColumns = false, AllowUserToAddRows = false };
    private readonly Label _summary = new() { Dock = DockStyle.Bottom, Height = 90, Padding = new Padding(12), Font = new Font("Segoe UI", 10F) };
    private List<Pengeluaran> _rows = [];
    private BalanceSummary _balance = new();
    private int _printIndex;

    public LaporanForm()
    {
        Text = "Cetak Laporan Periode";
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 88, Padding = new Padding(8) };
        top.Controls.Add(new Label { Text = "Dari", AutoSize = true, Margin = new Padding(3, 10, 4, 0) });
        top.Controls.Add(_from);
        top.Controls.Add(new Label { Text = "Sampai", AutoSize = true, Margin = new Padding(8, 10, 4, 0) });
        top.Controls.Add(_to);
        var btnLoad = new Button { Text = "Tampilkan", Width = 100 };
        var btnPreview = new Button { Text = "Preview Cetak", Width = 120 };
        var btnPrint = new Button { Text = "Print", Width = 90 };
        var btnPdf = new Button { Text = "Export PDF", Width = 110, BackColor = Color.FromArgb(185, 28, 28), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        var btnXlsx = new Button { Text = "Export XLSX", Width = 110, BackColor = Color.FromArgb(21, 128, 61), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        btnPdf.FlatAppearance.BorderSize = 0;
        btnXlsx.FlatAppearance.BorderSize = 0;
        btnLoad.Click += (_, _) => LoadReport();
        btnPreview.Click += (_, _) => Preview();
        btnPrint.Click += (_, _) => Print();
        btnPdf.Click += (_, _) => ExportPdf();
        btnXlsx.Click += (_, _) => ExportXlsx();
        top.Controls.Add(btnLoad);
        top.Controls.Add(btnPreview);
        top.Controls.Add(btnPrint);
        top.Controls.Add(btnPdf);
        top.Controls.Add(btnXlsx);

        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "No", HeaderText = "No", Width = 50 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Tanggal", HeaderText = "Tanggal", Width = 100, DefaultCellStyle = new DataGridViewCellStyle { Format = "dd/MM/yyyy" } });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "NamaCoa", HeaderText = "Nama Pengeluaran", Width = 320 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = "Jumlah", HeaderText = "Jumlah", Width = 140, DefaultCellStyle = new DataGridViewCellStyle { Format = "N0" } });

        Controls.Add(_grid);
        Controls.Add(_summary);
        Controls.Add(top);
        LoadReport();
    }

    private void LoadReport()
    {
        if (_from.Value.Date > _to.Value.Date)
        {
            MessageBox.Show("Tanggal dari tidak boleh lebih besar dari sampai.");
            return;
        }

        _rows = PengeluaranRepository.GetByRange(_from.Value, _to.Value);
        _balance = BalanceService.GetSummary(_from.Value, _to.Value);

        var display = _rows.Select((r, i) => new
        {
            No = i + 1,
            r.Tanggal,
            r.NamaCoa,
            r.Jumlah
        }).ToList();
        _grid.DataSource = display;

        _summary.Text =
            $"Total Pengeluaran Periode: {MoneyFormat.Rp(_balance.PengeluaranPeriode)}\n" +
            $"Total Pemasukan Periode: {MoneyFormat.Rp(_balance.PemasukanPeriode)} · Saldo Awal Periode: {MoneyFormat.Rp(_balance.SaldoAwalPeriode)}\n" +
            $"Saldo On Book: {MoneyFormat.Rp(_balance.SaldoOnBook)}    |    Saldo Periode (akhir): {MoneyFormat.Rp(_balance.SaldoAkhirPeriode)}";
    }

    private void ExportPdf()
    {
        LoadReport();
        using var dlg = new SaveFileDialog
        {
            Filter = "PDF (*.pdf)|*.pdf",
            FileName = $"Laporan_UPJ_{_from.Value:yyyyMMdd}_{_to.Value:yyyyMMdd}.pdf",
            Title = "Export PDF"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            LaporanExporter.ExportPdf(dlg.FileName, _from.Value, _to.Value, _rows, _balance);
            OpenExported(dlg.FileName, "PDF berhasil diexport.");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Gagal export PDF:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportXlsx()
    {
        LoadReport();
        using var dlg = new SaveFileDialog
        {
            Filter = "Excel (*.xlsx)|*.xlsx",
            FileName = $"Laporan_UPJ_{_from.Value:yyyyMMdd}_{_to.Value:yyyyMMdd}.xlsx",
            Title = "Export XLSX"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            LaporanExporter.ExportXlsx(dlg.FileName, _from.Value, _to.Value, _rows, _balance);
            OpenExported(dlg.FileName, "Excel berhasil diexport.");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Gagal export Excel:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OpenExported(string path, string message)
    {
        var open = MessageBox.Show(this, message + "\n\nBuka file sekarang?", "Sukses",
            MessageBoxButtons.YesNo, MessageBoxIcon.Information);
        if (open != DialogResult.Yes) return;
        Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
    }

    private PrintDocument CreateDocument()
    {
        var doc = new PrintDocument();
        doc.DocumentName = "Laporan Pengeluaran UPJ";
        _printIndex = 0;
        doc.PrintPage += DocOnPrintPage;
        return doc;
    }

    private void DocOnPrintPage(object sender, PrintPageEventArgs e)
    {
        var g = e.Graphics!;
        var left = e.MarginBounds.Left;
        var top = e.MarginBounds.Top;
        var width = e.MarginBounds.Width;
        float y = top;

        using var fontTitle = new Font("Segoe UI Semibold", 14F);
        using var font = new Font("Segoe UI", 10F);
        using var fontBold = new Font("Segoe UI Semibold", 10F);

        g.DrawString("APLIKASI LAPORAN UPJ", fontTitle, Brushes.Black, left, y);
        y += 28;
        g.DrawString("Laporan Pengeluaran Infak", fontBold, Brushes.Black, left, y);
        y += 22;
        g.DrawString($"Periode: {_from.Value:dd/MM/yyyy} s/d {_to.Value:dd/MM/yyyy}", font, Brushes.Black, left, y);
        y += 28;

        g.DrawString("No", fontBold, Brushes.Black, left, y);
        g.DrawString("Nama Pengeluaran", fontBold, Brushes.Black, left + 40, y);
        g.DrawString("Jumlah", fontBold, Brushes.Black, left + width - 140, y);
        y += 18;
        g.DrawLine(Pens.Black, left, y, left + width, y);
        y += 8;

        const float lineHeight = 22f;
        while (_printIndex < _rows.Count)
        {
            if (y + lineHeight > e.MarginBounds.Bottom - 120)
            {
                e.HasMorePages = true;
                return;
            }

            var row = _rows[_printIndex];
            var no = _printIndex + 1;
            g.DrawString($"{no}.", font, Brushes.Black, left, y);
            var nama = string.IsNullOrWhiteSpace(row.Keterangan)
                ? row.NamaCoa
                : $"{row.NamaCoa} ({row.Keterangan})";
            g.DrawString($"{row.Tanggal:dd/MM/yyyy} — {nama}", font, Brushes.Black, left + 40, y);
            g.DrawString(MoneyFormat.Rp(row.Jumlah), font, Brushes.Black, left + width - 140, y);
            y += lineHeight;
            _printIndex++;
        }

        y += 10;
        g.DrawLine(Pens.Black, left, y, left + width, y);
        y += 12;
        g.DrawString($"Total Pengeluaran: {MoneyFormat.Rp(_balance.PengeluaranPeriode)}", fontBold, Brushes.Black, left, y);
        y += 24;
        g.DrawString($"Total Pemasukan Periode: {MoneyFormat.Rp(_balance.PemasukanPeriode)}", font, Brushes.Black, left, y);
        y += 20;
        g.DrawString($"Saldo On Book: {MoneyFormat.Rp(_balance.SaldoOnBook)}", fontBold, Brushes.Black, left, y);
        y += 20;
        g.DrawString($"Saldo Periode: {MoneyFormat.Rp(_balance.SaldoAkhirPeriode)}", fontBold, Brushes.Black, left, y);
        y += 20;
        g.DrawString($"(Saldo Akhir = Pemasukan − Pengeluaran; On Book = seluruh buku, Periode = posisi di akhir filter)", font, Brushes.Gray, left, y);

        e.HasMorePages = false;
        _printIndex = 0;
    }

    private void Preview()
    {
        LoadReport();
        using var doc = CreateDocument();
        using var dlg = new PrintPreviewDialog
        {
            Document = doc,
            Width = 900,
            Height = 700,
            StartPosition = FormStartPosition.CenterParent
        };
        dlg.ShowDialog(this);
    }

    private void Print()
    {
        LoadReport();
        using var doc = CreateDocument();
        using var dlg = new PrintDialog { Document = doc, UseEXDialog = true };
        if (dlg.ShowDialog(this) == DialogResult.OK)
            doc.Print();
    }
}
