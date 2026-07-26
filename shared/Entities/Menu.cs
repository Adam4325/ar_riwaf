namespace AlRiwaf.Data.Entities;

public class Menu
{
    public int Id { get; set; }
    public string Judul { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    /// <summary>public | admin</summary>
    public string Tipe { get; set; } = MenuTypes.Public;
    public int? ParentId { get; set; }
    public Menu? Parent { get; set; }
    public ICollection<Menu> Children { get; set; } = new List<Menu>();
    public int Urutan { get; set; }
    public string? Icon { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public static class MenuTypes
{
    public const string Public = "public";
    public const string Admin = "admin";
}
