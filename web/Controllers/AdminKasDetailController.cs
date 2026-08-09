using System.Globalization;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using AlRiwaf.Web.Services;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/KasDetail")]
public class AdminKasDetailController(AppDbContext db, FileUploadService uploads) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index(string? tipe = null, [FromQuery] int page = 1)
    {
        ViewBag.CanEdit = CanEdit;
        ViewBag.Tipe = tipe;
        var q = db.KasDetails.AsQueryable();
        if (!string.IsNullOrWhiteSpace(tipe))
            q = q.Where(k => k.Tipe == tipe);

        var paged = await q.OrderByDescending(k => k.Tanggal).ThenByDescending(k => k.Id).ToPagedAsync(page);
        this.SetPager(paged);
        return View("~/Views/Admin/KasDetail/Index.cshtml", paged.Items);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create(string? tipe = null) =>
        View("~/Views/Admin/KasDetail/Form.cshtml", new KasDetail
        {
            Tipe = string.IsNullOrWhiteSpace(tipe) ? KasTipe.Masuk : tipe,
            Tanggal = DateOnly.FromDateTime(DateTime.Today),
            IsPublished = true
        });

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(KasDetail model, IFormFile? lampiranFile)
    {
        var now = DateTimeOffset.UtcNow;
        model.CreatedAt = now;
        model.UpdatedAt = now;
        if (model.Tipe != KasTipe.Masuk && model.Tipe != KasTipe.Keluar)
            model.Tipe = KasTipe.Masuk;

        var saved = await uploads.SaveAsync(lampiranFile, "kas");
        if (saved is not null) model.FileName = saved;

        db.KasDetails.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Detail kas ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.CanEdit = CanEdit;
        var item = await db.KasDetails.FindAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/KasDetail/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, KasDetail model, IFormFile? lampiranFile)
    {
        var item = await db.KasDetails.FindAsync(id);
        if (item is null) return NotFound();

        item.Tipe = model.Tipe is KasTipe.Masuk or KasTipe.Keluar ? model.Tipe : item.Tipe;
        item.Nama = model.Nama;
        item.Tanggal = model.Tanggal;
        item.Total = model.Total;
        item.Note = model.Note;
        item.IsPublished = model.IsPublished;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        var saved = await uploads.SaveAsync(lampiranFile, "kas");
        if (saved is not null) item.FileName = saved;

        await db.SaveChangesAsync();
        TempData["Success"] = "Detail kas diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.KasDetails.FindAsync(id);
        if (item is not null)
        {
            db.KasDetails.Remove(item);
            await db.SaveChangesAsync();
            TempData["Success"] = "Detail kas dihapus.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Template/{tipe}")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Template(string tipe)
    {
        var isMasuk = string.Equals(tipe, KasTipe.Masuk, StringComparison.OrdinalIgnoreCase)
                      || string.Equals(tipe, "pemasukan", StringComparison.OrdinalIgnoreCase);
        var kasTipe = isMasuk ? KasTipe.Masuk : KasTipe.Keluar;
        var label = isMasuk ? "Pemasukan" : "Pengeluaran";

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(label);
        ws.Cell(1, 1).Value = "Nama";
        ws.Cell(1, 2).Value = "Tanggal";
        ws.Cell(1, 3).Value = "Total";
        ws.Cell(1, 4).Value = "Note";
        ws.Cell(1, 5).Value = "Publish";

        var header = ws.Range(1, 1, 1, 5);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = isMasuk
            ? XLColor.FromHtml("#0F6B4C")
            : XLColor.FromHtml("#B42318");
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        // Contoh baris
        ws.Cell(2, 1).Value = isMasuk ? "Infaq Jumat" : "Listrik PLN";
        ws.Cell(2, 2).Value = DateTime.Today;
        ws.Cell(2, 2).Style.DateFormat.Format = "yyyy-mm-dd";
        ws.Cell(2, 3).Value = isMasuk ? 500000 : 350000;
        ws.Cell(2, 3).Style.NumberFormat.Format = "#,##0";
        ws.Cell(2, 4).Value = isMasuk ? "Kotak amal" : "Tagihan bulan ini";
        ws.Cell(2, 5).Value = "Ya";

        ws.Cell(3, 1).Value = isMasuk ? "Donasi Anonim" : "ATK Administrasi";
        ws.Cell(3, 2).Value = DateTime.Today.AddDays(-1);
        ws.Cell(3, 2).Style.DateFormat.Format = "yyyy-mm-dd";
        ws.Cell(3, 3).Value = isMasuk ? 150000 : 75000;
        ws.Cell(3, 3).Style.NumberFormat.Format = "#,##0";
        ws.Cell(3, 4).Value = "";
        ws.Cell(3, 5).Value = "Ya";

        ws.Columns().AdjustToContents();
        ws.Column(1).Width = 28;
        ws.Column(4).Width = 36;

        // Petunjuk
        var tip = wb.Worksheets.Add("Petunjuk");
        tip.Cell(1, 1).Value = $"Template Import Kas {label} — AL-RIWAF";
        tip.Cell(1, 1).Style.Font.Bold = true;
        tip.Cell(3, 1).Value = "Kolom";
        tip.Cell(3, 2).Value = "Keterangan";
        tip.Cell(4, 1).Value = "Nama";
        tip.Cell(4, 2).Value = "Wajib. Judul transaksi.";
        tip.Cell(5, 1).Value = "Tanggal";
        tip.Cell(5, 2).Value = "Wajib. Format yyyy-mm-dd atau tanggal Excel.";
        tip.Cell(6, 1).Value = "Total";
        tip.Cell(6, 2).Value = "Wajib. Angka nominal (Rp), tanpa titik pemisah ribuan di cell angka.";
        tip.Cell(7, 1).Value = "Note";
        tip.Cell(7, 2).Value = "Opsional. Catatan.";
        tip.Cell(8, 1).Value = "Publish";
        tip.Cell(8, 2).Value = "Opsional. Ya / Tidak (default Ya).";
        tip.Cell(10, 1).Value = "Tipe data hasil import:";
        tip.Cell(10, 2).Value = kasTipe;
        tip.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        var fileName = $"template-kas-{label.ToLowerInvariant()}-{DateTime.Now:yyyyMMdd}.xlsx";
        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    [HttpPost("Import/{tipe}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Import(string tipe, IFormFile? file)
    {
        var isMasuk = string.Equals(tipe, KasTipe.Masuk, StringComparison.OrdinalIgnoreCase)
                      || string.Equals(tipe, "pemasukan", StringComparison.OrdinalIgnoreCase);
        var kasTipe = isMasuk ? KasTipe.Masuk : KasTipe.Keluar;
        var label = isMasuk ? "Pemasukan" : "Pengeluaran";

        if (file is null || file.Length == 0)
        {
            TempData["Success"] = null;
            TempData["Error"] = "Pilih file Excel (.xlsx) terlebih dahulu.";
            return RedirectToAction(nameof(Index), new { tipe = kasTipe });
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not (".xlsx" or ".xlsm"))
        {
            TempData["Error"] = "Format harus .xlsx";
            return RedirectToAction(nameof(Index), new { tipe = kasTipe });
        }

        var rows = new List<KasDetail>();
        var errors = new List<string>();
        var now = DateTimeOffset.UtcNow;

        try
        {
            await using var stream = file.OpenReadStream();
            using var wb = new XLWorkbook(stream);
            var ws = wb.Worksheets.First(w => !string.Equals(w.Name, "Petunjuk", StringComparison.OrdinalIgnoreCase));
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;

            for (var r = 2; r <= lastRow; r++)
            {
                var nama = ws.Cell(r, 1).GetString().Trim();
                if (string.IsNullOrWhiteSpace(nama))
                    continue;

                if (!TryParseDate(ws.Cell(r, 2), out var tanggal))
                {
                    errors.Add($"Baris {r}: tanggal tidak valid.");
                    continue;
                }

                if (!TryParseMoney(ws.Cell(r, 3), out var total) || total < 0)
                {
                    errors.Add($"Baris {r}: total tidak valid.");
                    continue;
                }

                var note = ws.Cell(r, 4).GetString().Trim();
                var publishRaw = ws.Cell(r, 5).GetString().Trim();
                var published = string.IsNullOrWhiteSpace(publishRaw)
                    || publishRaw.Equals("Ya", StringComparison.OrdinalIgnoreCase)
                    || publishRaw.Equals("Yes", StringComparison.OrdinalIgnoreCase)
                    || publishRaw.Equals("1")
                    || publishRaw.Equals("true", StringComparison.OrdinalIgnoreCase);

                rows.Add(new KasDetail
                {
                    Tipe = kasTipe,
                    Nama = nama,
                    Tanggal = tanggal,
                    Total = total,
                    Note = note,
                    IsPublished = published,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Gagal membaca Excel: {ex.Message}";
            return RedirectToAction(nameof(Index), new { tipe = kasTipe });
        }

        if (rows.Count == 0)
        {
            TempData["Error"] = errors.Count > 0
                ? $"Tidak ada baris valid. {string.Join(" ", errors.Take(3))}"
                : "File kosong / tidak ada data di baris 2 ke bawah.";
            return RedirectToAction(nameof(Index), new { tipe = kasTipe });
        }

        db.KasDetails.AddRange(rows);
        await db.SaveChangesAsync();

        var msg = $"Import {label}: {rows.Count} baris berhasil.";
        if (errors.Count > 0)
            msg += $" Dilewati {errors.Count} baris. {string.Join(" ", errors.Take(3))}";
        TempData["Success"] = msg;
        return RedirectToAction(nameof(Index), new { tipe = kasTipe });
    }

    private static bool TryParseDate(IXLCell cell, out DateOnly date)
    {
        date = default;
        if (cell.TryGetValue(out DateTime dt))
        {
            date = DateOnly.FromDateTime(dt);
            return true;
        }

        var raw = cell.GetString().Trim();
        if (string.IsNullOrWhiteSpace(raw)) return false;

        if (DateOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            return true;
        if (DateOnly.TryParse(raw, new CultureInfo("id-ID"), DateTimeStyles.None, out date))
            return true;
        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d2))
        {
            date = DateOnly.FromDateTime(d2);
            return true;
        }
        return false;
    }

    private static bool TryParseMoney(IXLCell cell, out decimal value)
    {
        value = 0;
        if (cell.TryGetValue(out double d))
        {
            value = Convert.ToDecimal(d);
            return true;
        }
        if (cell.TryGetValue(out decimal dec))
        {
            value = dec;
            return true;
        }

        var raw = cell.GetString().Trim()
            .Replace("Rp", "", StringComparison.OrdinalIgnoreCase)
            .Replace(" ", "")
            .Replace(".", "")
            .Replace(",", ".");
        return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
    }
}
