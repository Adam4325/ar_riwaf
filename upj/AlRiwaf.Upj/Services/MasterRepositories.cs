using AlRiwaf.Upj.Data;
using AlRiwaf.Upj.Models;

namespace AlRiwaf.Upj.Services;

public static class KelasRepository
{
    public static List<Kelas> GetAll(bool activeOnly = false)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = activeOnly
            ? "SELECT Id, NamaKelas, IsActive FROM Kelas WHERE IsActive = 1 ORDER BY NamaKelas;"
            : "SELECT Id, NamaKelas, IsActive FROM Kelas ORDER BY NamaKelas;";
        var list = new List<Kelas>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Kelas
            {
                Id = r.GetInt32(0),
                NamaKelas = r.GetString(1),
                IsActive = r.GetInt32(2) == 1
            });
        }
        return list;
    }

    public static void Insert(string nama)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Kelas (NamaKelas, IsActive) VALUES ($n, 1);";
        cmd.Parameters.AddWithValue("$n", nama.Trim());
        cmd.ExecuteNonQuery();
    }

    public static void Update(int id, string nama, bool isActive)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Kelas SET NamaKelas = $n, IsActive = $a WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$n", nama.Trim());
        cmd.Parameters.AddWithValue("$a", isActive ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public static void Delete(int id)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Kelas WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}

public static class CoaRepository
{
    public static List<Coa> GetAll(bool activeOnly = false)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = activeOnly
            ? "SELECT Id, Kode, Nama, Persen, IsActive FROM Coa WHERE IsActive = 1 ORDER BY Kode;"
            : "SELECT Id, Kode, Nama, Persen, IsActive FROM Coa ORDER BY Kode;";
        var list = new List<Coa>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Coa
            {
                Id = r.GetInt32(0),
                Kode = r.GetString(1),
                Nama = r.GetString(2),
                Persen = Convert.ToDecimal(r.GetDouble(3)),
                IsActive = r.GetInt32(4) == 1
            });
        }
        return list;
    }

    public static void Insert(string kode, string nama, decimal persen)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "INSERT INTO Coa (Kode, Nama, Persen, IsActive) VALUES ($k, $n, $p, 1);";
        cmd.Parameters.AddWithValue("$k", kode.Trim());
        cmd.Parameters.AddWithValue("$n", nama.Trim());
        cmd.Parameters.AddWithValue("$p", (double)persen);
        cmd.ExecuteNonQuery();
    }

    public static void Update(int id, string kode, string nama, decimal persen, bool isActive)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Coa SET Kode = $k, Nama = $n, Persen = $p, IsActive = $a WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$k", kode.Trim());
        cmd.Parameters.AddWithValue("$n", nama.Trim());
        cmd.Parameters.AddWithValue("$p", (double)persen);
        cmd.Parameters.AddWithValue("$a", isActive ? 1 : 0);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public static void Delete(int id)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Coa WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}
