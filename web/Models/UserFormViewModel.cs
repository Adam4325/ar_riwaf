using System.ComponentModel.DataAnnotations;

namespace AlRiwaf.Web.Models;

public class UserFormViewModel
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Required, MaxLength(150)]
    public string NamaLengkap { get; set; } = string.Empty;

    [Required]
    public string LevelAkses { get; set; } = "View";

    public bool IsActive { get; set; } = true;
}
