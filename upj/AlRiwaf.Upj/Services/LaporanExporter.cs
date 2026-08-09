using AlRiwaf.Upj.Helpers;
using AlRiwaf.Upj.Models;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AlRiwaf.Upj.Services;

public static class LaporanExporter
{
    static LaporanExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static void ExportXlsx(
        string path,
        DateTime from,
        DateTime to,
        IReadOnlyList<Pengeluaran> rows,
        BalanceSummary balance)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Pengeluaran");

        ws.Cell(1, 1).Value = "APLIKASI LAPORAN UPJ";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Range(1, 1, 1, 4).Merge();

        ws.Cell(2, 1).Value = "Laporan Pengeluaran Infak";
        ws.Cell(2, 1).Style.Font.Bold = true;
        ws.Range(2, 1, 2, 4).Merge();

        ws.Cell(3, 1).Value = $"Periode: {from:dd/MM/yyyy} s/d {to:dd/MM/yyyy}";
        ws.Range(3, 1, 3, 4).Merge();

        const int headerRow = 5;
        ws.Cell(headerRow, 1).Value = "No";
        ws.Cell(headerRow, 2).Value = "Tanggal";
        ws.Cell(headerRow, 3).Value = "Nama Pengeluaran";
        ws.Cell(headerRow, 4).Value = "Jumlah";
        ws.Range(headerRow, 1, headerRow, 4).Style.Font.Bold = true;
        ws.Range(headerRow, 1, headerRow, 4).Style.Fill.BackgroundColor = XLColor.LightGray;

        var r = headerRow + 1;
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var nama = string.IsNullOrWhiteSpace(row.Keterangan)
                ? row.NamaCoa
                : $"{row.NamaCoa} ({row.Keterangan})";
            ws.Cell(r, 1).Value = i + 1;
            ws.Cell(r, 2).Value = row.Tanggal;
            ws.Cell(r, 2).Style.DateFormat.Format = "dd/MM/yyyy";
            ws.Cell(r, 3).Value = nama;
            ws.Cell(r, 4).Value = row.Jumlah;
            ws.Cell(r, 4).Style.NumberFormat.Format = "#,##0";
            r++;
        }

        ws.Cell(r, 3).Value = "Total Pengeluaran";
        ws.Cell(r, 3).Style.Font.Bold = true;
        ws.Cell(r, 4).Value = balance.PengeluaranPeriode;
        ws.Cell(r, 4).Style.NumberFormat.Format = "#,##0";
        ws.Cell(r, 4).Style.Font.Bold = true;
        r += 2;

        ws.Cell(r, 1).Value = "Total Pemasukan Periode";
        ws.Cell(r, 3).Value = balance.PemasukanPeriode;
        ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0";
        r++;
        ws.Cell(r, 1).Value = "Saldo Awal Periode";
        ws.Cell(r, 3).Value = balance.SaldoAwalPeriode;
        ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0";
        r++;
        ws.Cell(r, 1).Value = "Saldo On Book";
        ws.Cell(r, 1).Style.Font.Bold = true;
        ws.Cell(r, 3).Value = balance.SaldoOnBook;
        ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0";
        ws.Cell(r, 3).Style.Font.Bold = true;
        r++;
        ws.Cell(r, 1).Value = "Saldo Periode (akhir)";
        ws.Cell(r, 1).Style.Font.Bold = true;
        ws.Cell(r, 3).Value = balance.SaldoAkhirPeriode;
        ws.Cell(r, 3).Style.NumberFormat.Format = "#,##0";
        ws.Cell(r, 3).Style.Font.Bold = true;

        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
    }

    public static void ExportPdf(
        string path,
        DateTime from,
        DateTime to,
        IReadOnlyList<Pengeluaran> rows,
        BalanceSummary balance)
    {
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Segoe UI"));

                page.Header().Column(col =>
                {
                    col.Item().Text("APLIKASI LAPORAN UPJ").SemiBold().FontSize(16);
                    col.Item().Text("Laporan Pengeluaran Infak").SemiBold().FontSize(12);
                    col.Item().Text($"Periode: {from:dd/MM/yyyy} s/d {to:dd/MM/yyyy}").FontColor(Colors.Grey.Darken2);
                    col.Item().PaddingBottom(8);
                });

                page.Content().Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(36);
                            c.RelativeColumn(2);
                            c.RelativeColumn(4);
                            c.RelativeColumn(2);
                        });

                        table.Header(h =>
                        {
                            h.Cell().Element(HeaderCell).Text("No");
                            h.Cell().Element(HeaderCell).Text("Tanggal");
                            h.Cell().Element(HeaderCell).Text("Nama Pengeluaran");
                            h.Cell().Element(HeaderCell).AlignRight().Text("Jumlah");
                        });

                        for (var i = 0; i < rows.Count; i++)
                        {
                            var row = rows[i];
                            var nama = string.IsNullOrWhiteSpace(row.Keterangan)
                                ? row.NamaCoa
                                : $"{row.NamaCoa} ({row.Keterangan})";
                            table.Cell().Element(BodyCell).Text($"{i + 1}.");
                            table.Cell().Element(BodyCell).Text($"{row.Tanggal:dd/MM/yyyy}");
                            table.Cell().Element(BodyCell).Text(nama);
                            table.Cell().Element(BodyCell).AlignRight().Text(MoneyFormat.Rp(row.Jumlah));
                        }
                    });

                    col.Item().PaddingTop(12).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                    col.Item().PaddingTop(8).Text($"Total Pengeluaran: {MoneyFormat.Rp(balance.PengeluaranPeriode)}").SemiBold();
                    col.Item().Text($"Total Pemasukan Periode: {MoneyFormat.Rp(balance.PemasukanPeriode)}");
                    col.Item().Text($"Saldo Awal Periode: {MoneyFormat.Rp(balance.SaldoAwalPeriode)}");
                    col.Item().PaddingTop(6).Text($"Saldo On Book: {MoneyFormat.Rp(balance.SaldoOnBook)}").SemiBold();
                    col.Item().Text($"Saldo Periode: {MoneyFormat.Rp(balance.SaldoAkhirPeriode)}").SemiBold();
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Halaman ");
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        }).GeneratePdf(path);

        static IContainer HeaderCell(IContainer c) =>
            c.DefaultTextStyle(x => x.SemiBold())
                .PaddingVertical(4)
                .BorderBottom(1)
                .BorderColor(Colors.Grey.Medium);

        static IContainer BodyCell(IContainer c) =>
            c.PaddingVertical(3).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2);
    }
}
