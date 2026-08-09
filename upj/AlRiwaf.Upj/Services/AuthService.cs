using AlRiwaf.Upj.Data;
using AlRiwaf.Upj.Models;

namespace AlRiwaf.Upj.Services;

public static class AuthService
{
    public static User? Login(string username, string password)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            """
            SELECT Id, Username, PasswordHash, Nama, IsActive
            FROM Users
            WHERE Username = $u
            LIMIT 1;
            """;
        cmd.Parameters.AddWithValue("$u", username.Trim());
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return null;

        var user = new User
        {
            Id = r.GetInt32(0),
            Username = r.GetString(1),
            PasswordHash = r.GetString(2),
            Nama = r.GetString(3),
            IsActive = r.GetInt32(4) == 1
        };

        if (!user.IsActive) return null;
        if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash)) return null;
        return user;
    }
}
