using AlRiwaf.Data.Entities;
using AlRiwaf.Web.Services;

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
    public string AdzanUrl { get; set; } = "/sounds/alarm_adzan.mp3";
    public bool SoundEnabled { get; set; }

    /// <summary>Data Mode TV (modal fullscreen di beranda).</summary>
    public JumatPetugas? PetugasJumat { get; set; }
    public string? RunningCatatan { get; set; }
    public bool IsJumat { get; set; }

    /// <summary>Jadwal shalat hari ini (dari proxy cache) agar UI tidak menunggu fetch browser.</summary>
    public PrayerTimesDto? PrayerTimes { get; set; }
}
