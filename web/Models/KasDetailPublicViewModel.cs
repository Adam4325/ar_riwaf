using AlRiwaf.Data.Entities;

namespace AlRiwaf.Web.Models;

public class KasDetailPublicViewModel
{
    public SiteSetting Setting { get; set; } = new();
    public List<Menu> PublicMenus { get; set; } = [];
    public DateOnly Start { get; set; }
    public DateOnly End { get; set; }
    public List<KasDetail> Pemasukan { get; set; } = [];
    public List<KasDetail> Pengeluaran { get; set; } = [];
    public decimal TotalMasuk => Pemasukan.Sum(x => x.Total);
    public decimal TotalKeluar => Pengeluaran.Sum(x => x.Total);
    public decimal Saldo => TotalMasuk - TotalKeluar;
    public bool HasFilter { get; set; }
}
