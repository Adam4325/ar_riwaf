using System.Text;
using System.Xml.Linq;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

public class SeoController(AppDbContext db) : Controller
{
    [HttpGet("/robots.txt")]
    [ResponseCache(Duration = 3600)]
    public async Task<IActionResult> Robots()
    {
        var baseUrl = await ResolveBaseUrlAsync();
        var sb = new StringBuilder();
        sb.AppendLine("User-agent: *");
        sb.AppendLine("Allow: /");
        sb.AppendLine("Disallow: /Admin");
        sb.AppendLine("Disallow: /Account");
        sb.AppendLine("Disallow: /display");
        sb.AppendLine("Disallow: /Home/Display");
        sb.AppendLine();
        sb.AppendLine($"Sitemap: {baseUrl}/sitemap.xml");
        return Content(sb.ToString(), "text/plain", Encoding.UTF8);
    }

    [HttpGet("/sitemap.xml")]
    [ResponseCache(Duration = 1800)]
    public async Task<IActionResult> SitemapXml()
    {
        var baseUrl = await ResolveBaseUrlAsync();
        var urls = await BuildUrlsAsync(baseUrl);

        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var urlset = new XElement(ns + "urlset",
            urls.Select(u => new XElement(ns + "url",
                new XElement(ns + "loc", u.Loc),
                u.LastMod is null ? null : new XElement(ns + "lastmod", u.LastMod.Value.ToString("yyyy-MM-dd")),
                new XElement(ns + "changefreq", u.ChangeFreq),
                new XElement(ns + "priority", u.Priority)
            )));

        var doc = new XDocument(new XDeclaration("1.0", "utf-8", "yes"), urlset);
        return Content(doc.ToString(), "application/xml", Encoding.UTF8);
    }

    [HttpGet("/sitemap")]
    public async Task<IActionResult> SitemapHtml()
    {
        var setting = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync()
                      ?? new SiteSetting { NamaMasjid = "Jami Royyuf", Tagline = "Masjid Jami Ciomas Hills" };
        var baseUrl = await ResolveBaseUrlAsync(setting);
        var urls = await BuildUrlsAsync(baseUrl);
        var menus = await db.Menus.AsNoTracking()
            .Where(m => m.IsActive && m.Tipe == MenuTypes.Public)
            .OrderBy(m => m.Urutan)
            .ToListAsync();

        ViewBag.Setting = setting;
        ViewBag.PublicMenus = menus;
        ViewData["Title"] = "Peta Situs";
        ViewData["Seo"] = SeoMetaVm.FromSetting(setting, baseUrl, "/sitemap",
            titleOverride: $"Peta Situs · {setting.NamaMasjid}",
            descriptionOverride: $"Daftar halaman publik {setting.NamaMasjid}.");

        return View("~/Views/Home/Sitemap.cshtml", urls);
    }

    private async Task<string> ResolveBaseUrlAsync(SiteSetting? setting = null)
    {
        setting ??= await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync();
        var configured = SeoMetaVm.NormalizeBase(setting?.CanonicalBaseUrl);
        if (!string.IsNullOrEmpty(configured)) return configured;

        var req = $"{Request.Scheme}://{Request.Host.Value}";
        return SeoMetaVm.NormalizeBase(req) ?? req;
    }

    private async Task<List<SitemapEntry>> BuildUrlsAsync(string baseUrl)
    {
        var list = new List<SitemapEntry>
        {
            new(baseUrl + "/", null, "daily", "1.0"),
            new(baseUrl + "/Portal", null, "daily", "0.9"),
            new(baseUrl + "/sitemap", null, "weekly", "0.3"),
        };

        var berita = await db.Berita.AsNoTracking()
            .Where(b => b.IsPublished)
            .OrderByDescending(b => b.UpdatedAt)
            .Select(b => new { b.Id, b.UpdatedAt })
            .Take(500)
            .ToListAsync();

        foreach (var b in berita)
            list.Add(new(baseUrl + "/Portal/" + b.Id, b.UpdatedAt, "weekly", "0.7"));

        // Menu publik yang absolute-path (bukan hash-only)
        var menus = await db.Menus.AsNoTracking()
            .Where(m => m.IsActive && m.Tipe == MenuTypes.Public)
            .Select(m => m.Url)
            .ToListAsync();

        foreach (var url in menus)
        {
            if (string.IsNullOrWhiteSpace(url)) continue;
            if (url.StartsWith('#')) continue;
            if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) continue;
            if (!url.StartsWith('/')) continue;
            var path = url.Split('#', 2)[0];
            if (string.IsNullOrEmpty(path) || path == "/") continue;
            if (path.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase)) continue;
            if (path.StartsWith("/Account", StringComparison.OrdinalIgnoreCase)) continue;
            if (path.StartsWith("/display", StringComparison.OrdinalIgnoreCase)) continue;

            var loc = baseUrl + path;
            if (list.All(x => !string.Equals(x.Loc, loc, StringComparison.OrdinalIgnoreCase)))
                list.Add(new(loc, null, "weekly", "0.6"));
        }

        return list;
    }
}

public record SitemapEntry(string Loc, DateTimeOffset? LastMod, string ChangeFreq, string Priority);
