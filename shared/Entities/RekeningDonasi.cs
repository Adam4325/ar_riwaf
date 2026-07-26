namespace AlRiwaf.Data.Entities;

public class RekeningDonasi
{
    public int Id { get; set; }
    public string NamaBank { get; set; } = string.Empty;
    public string NoRekening { get; set; } = string.Empty;
    public string AtasNama { get; set; } = string.Empty;
    public int Urutan { get; set; }
    public bool IsActive { get; set; } = true;
}
