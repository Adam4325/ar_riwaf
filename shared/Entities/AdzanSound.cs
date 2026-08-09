namespace AlRiwaf.Data.Entities;

/// <summary>File suara adzan untuk Mode TV / beranda. Hanya satu baris yang IsEnabled.</summary>
public class AdzanSound
{
    public int Id { get; set; }
    public string Nama { get; set; } = string.Empty;
    /// <summary>Path publik, mis. /sounds/alarm_adzan.mp3 atau /uploads/adzan/xxx.mp3</summary>
    public string SourcePath { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
