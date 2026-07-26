using AlRiwaf.Data.Entities;

namespace AlRiwaf.Web.Models;

public class HomeViewModel
{
    public SiteSetting Setting { get; set; } = new();
    public HeroSection? Hero { get; set; }
    public List<Menu> PublicMenus { get; set; } = [];
    public List<ProgramItem> Programs { get; set; } = [];
    public LaporanKas? LaporanKas { get; set; }
    public List<RekeningDonasi> Rekening { get; set; } = [];
    public DonasiSetting? Donasi { get; set; }
}
