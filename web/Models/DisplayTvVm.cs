using AlRiwaf.Data.Entities;

namespace AlRiwaf.Web.Models;

public class DisplayTvVm
{
    public SiteSetting Setting { get; set; } = new();
    public JumatPetugas? PetugasJumat { get; set; }
    public bool IsJumat { get; set; }
    public bool AutoStart { get; set; }
}
