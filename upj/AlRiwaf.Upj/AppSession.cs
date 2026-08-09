namespace AlRiwaf.Upj;

public static class AppSession
{
    public static int UserId { get; set; }
    public static string Username { get; set; } = "";
    public static string Nama { get; set; } = "";

    public static void Clear()
    {
        UserId = 0;
        Username = "";
        Nama = "";
    }
}
