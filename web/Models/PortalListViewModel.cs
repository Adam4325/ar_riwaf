using AlRiwaf.Data.Entities;

namespace AlRiwaf.Web.Models;

public class PortalListViewModel
{
    public SiteSetting Setting { get; set; } = new();
    public List<Menu> PublicMenus { get; set; } = [];
    public List<Berita> Items { get; set; } = [];
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 6;
    public int TotalItems { get; set; }
    public int TotalPages => PageSize <= 0 ? 1 : (int)Math.Ceiling(TotalItems / (double)PageSize);
}
