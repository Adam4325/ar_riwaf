using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/JumatPetugas")]
public class AdminJumatPetugasController(AppDbContext db) : Controller
{
    private bool CanEdit =>
        string.Equals(User.FindFirst("level_akses")?.Value, AccessLevels.Edit, StringComparison.OrdinalIgnoreCase);

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int page = 1)
    {
        ViewData["Title"] = "Petugas Jumat";
        ViewData["Subtitle"] = "Jumat: petugas per tanggal · Catatan TV: baris ASC teratas · Iqamah 10 mnt (Jumat) / 5 mnt";
        ViewBag.CanEdit = CanEdit;

        var paged = await db.JumatPetugas.AsNoTracking()
            .OrderBy(x => x.Tanggal)
            .ToPagedAsync(page);
        this.SetPager(paged);
        return View("~/Views/Admin/JumatPetugas/Index.cshtml", paged.Items);
    }

    [HttpGet("Export")]
    public async Task<IActionResult> Export()
    {
        var items = await db.JumatPetugas.AsNoTracking()
            .OrderBy(x => x.Tanggal)
            .ToListAsync();

        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.Worksheets.Add("Petugas Jumat");
        ws.Cell(1, 1).Value = "Jadwal Petugas Jumat";
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Range(1, 1, 1, 5).Merge();

        ws.Cell(2, 1).Value = $"Diexport: {DateTime.Now:dd/MM/yyyy HH:mm}";
        ws.Range(2, 1, 2, 5).Merge();

        const int header = 4;
        ws.Cell(header, 1).Value = "Tanggal";
        ws.Cell(header, 2).Value = "Imam";
        ws.Cell(header, 3).Value = "Bilal";
        ws.Cell(header, 4).Value = "Muadzin";
        ws.Cell(header, 5).Value = "Catatan";
        ws.Range(header, 1, header, 5).Style.Font.Bold = true;
        ws.Range(header, 1, header, 5).Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.LightGray;

        var r = header + 1;
        foreach (var x in items)
        {
            ws.Cell(r, 1).Value = x.Tanggal.ToDateTime(TimeOnly.MinValue);
            ws.Cell(r, 1).Style.DateFormat.Format = "dd/MM/yyyy";
            ws.Cell(r, 2).Value = x.Imam;
            ws.Cell(r, 3).Value = x.Bilal;
            ws.Cell(r, 4).Value = x.Muadzin;
            ws.Cell(r, 5).Value = x.Catatan ?? "";
            r++;
        }

        ws.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        wb.SaveAs(stream);
        var bytes = stream.ToArray();
        var fileName = $"petugas-jumat-{DateTime.Now:yyyyMMdd}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet("Create")]
    [Authorize(Policy = "CanEdit")]
    public IActionResult Create()
    {
        ViewData["Title"] = "Tambah Petugas Jumat";
        ViewBag.CanEdit = true;
        return View("~/Views/Admin/JumatPetugas/Form.cshtml", new JumatPetugas
        {
            Tanggal = NextFriday(DateOnly.FromDateTime(DateTime.Now))
        });
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Create(JumatPetugas model)
    {
        if (model.Tanggal.DayOfWeek != DayOfWeek.Friday)
            ModelState.AddModelError(nameof(model.Tanggal), "Tanggal harus hari Jumat.");

        if (await db.JumatPetugas.AnyAsync(x => x.Tanggal == model.Tanggal))
            ModelState.AddModelError(nameof(model.Tanggal), "Jadwal untuk Jumat ini sudah ada. Edit saja.");

        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Tambah Petugas Jumat";
            ViewBag.CanEdit = true;
            return View("~/Views/Admin/JumatPetugas/Form.cshtml", model);
        }

        var now = DateTimeOffset.UtcNow;
        model.Imam = model.Imam.Trim();
        model.Bilal = model.Bilal.Trim();
        model.Muadzin = model.Muadzin.Trim();
        model.Catatan = string.IsNullOrWhiteSpace(model.Catatan) ? null : model.Catatan.Trim();
        model.CreatedAt = now;
        model.UpdatedAt = now;
        db.JumatPetugas.Add(model);
        await db.SaveChangesAsync();
        TempData["Success"] = "Jadwal petugas Jumat ditambahkan.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewData["Title"] = "Edit Petugas Jumat";
        ViewBag.CanEdit = CanEdit;
        var item = await db.JumatPetugas.FindAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/JumatPetugas/Form.cshtml", item);
    }

    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Edit(int id, JumatPetugas model)
    {
        var item = await db.JumatPetugas.FindAsync(id);
        if (item is null) return NotFound();

        if (model.Tanggal.DayOfWeek != DayOfWeek.Friday)
            ModelState.AddModelError(nameof(model.Tanggal), "Tanggal harus hari Jumat.");

        if (await db.JumatPetugas.AnyAsync(x => x.Tanggal == model.Tanggal && x.Id != id))
            ModelState.AddModelError(nameof(model.Tanggal), "Sudah ada jadwal lain di tanggal itu.");

        if (!ModelState.IsValid)
        {
            ViewData["Title"] = "Edit Petugas Jumat";
            ViewBag.CanEdit = true;
            model.Id = id;
            return View("~/Views/Admin/JumatPetugas/Form.cshtml", model);
        }

        item.Tanggal = model.Tanggal;
        item.Imam = model.Imam.Trim();
        item.Bilal = model.Bilal.Trim();
        item.Muadzin = model.Muadzin.Trim();
        item.Catatan = string.IsNullOrWhiteSpace(model.Catatan) ? null : model.Catatan.Trim();
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "Jadwal petugas Jumat diperbarui.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("Delete/{id:int}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "CanEdit")]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.JumatPetugas.FindAsync(id);
        if (item is null) return NotFound();
        db.JumatPetugas.Remove(item);
        await db.SaveChangesAsync();
        TempData["Success"] = "Jadwal petugas dihapus.";
        return RedirectToAction(nameof(Index));
    }

    private static DateOnly NextFriday(DateOnly from)
    {
        var d = from;
        while (d.DayOfWeek != DayOfWeek.Friday)
            d = d.AddDays(1);
        return d;
    }
}
