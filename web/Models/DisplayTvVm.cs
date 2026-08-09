using AlRiwaf.Data.Entities;

namespace AlRiwaf.Web.Models;

public class DisplayTvVm
{
    public SiteSetting Setting { get; set; } = new();
    public JumatPetugas? PetugasJumat { get; set; }
    /// <summary>Catatan running text dari baris paling atas (OrderBy Tanggal ASC) yang punya catatan.</summary>
    public string? RunningCatatan { get; set; }
    public bool IsJumat { get; set; }
    /// <summary>URL audio dari baris AdzanSound yang enabled.</summary>
    public string AdzanUrl { get; set; } = "/sounds/alarm_adzan.mp3";
    /// <summary>True jika ada suara enabled di DB — Mode TV langsung ON.</summary>
    public bool SoundEnabled { get; set; }
}
