using AlRiwaf.Upj.Data;
using AlRiwaf.Upj.Models;

namespace AlRiwaf.Upj.Services;

public static class PemasukanRepository
{
    public static List<Pemasukan> GetByRange(DateTime from, DateTime to)
    {
        var f = from.Date.ToString("yyyy-MM-dd");
        var t = to.Date.ToString("yyyy-MM-dd");
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            """
            SELECT p.Id, p.Tanggal, p.KelasId, k.NamaKelas, p.Jumlah, p.Keterangan, p.CreatedBy, p.CreatedAt
            FROM Pemasukan p
            JOIN Kelas k ON k.Id = p.KelasId
            WHERE p.Tanggal >= $f AND p.Tanggal <= $t
            ORDER BY p.Tanggal, p.Id;
            """;
        cmd.Parameters.AddWithValue("$f", f);
        cmd.Parameters.AddWithValue("$t", t);
        return ReadList(cmd);
    }

    public static List<Pemasukan> GetAll()
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            """
            SELECT p.Id, p.Tanggal, p.KelasId, k.NamaKelas, p.Jumlah, p.Keterangan, p.CreatedBy, p.CreatedAt
            FROM Pemasukan p
            JOIN Kelas k ON k.Id = p.KelasId
            ORDER BY p.Tanggal DESC, p.Id DESC;
            """;
        return ReadList(cmd);
    }

    private static List<Pemasukan> ReadList(Microsoft.Data.Sqlite.SqliteCommand cmd)
    {
        var list = new List<Pemasukan>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Pemasukan
            {
                Id = r.GetInt32(0),
                Tanggal = DateTime.Parse(r.GetString(1)),
                KelasId = r.GetInt32(2),
                NamaKelas = r.GetString(3),
                Jumlah = Convert.ToDecimal(r.GetDouble(4)),
                Keterangan = r.IsDBNull(5) ? null : r.GetString(5),
                CreatedBy = r.GetString(6),
                CreatedAt = DateTime.Parse(r.GetString(7))
            });
        }
        return list;
    }

    public static void Insert(DateTime tanggal, int kelasId, decimal jumlah, string? keterangan, string createdBy)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            """
            INSERT INTO Pemasukan (Tanggal, KelasId, Jumlah, Keterangan, CreatedBy, CreatedAt)
            VALUES ($t, $k, $j, $ket, $by, $at);
            """;
        cmd.Parameters.AddWithValue("$t", tanggal.Date.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$k", kelasId);
        cmd.Parameters.AddWithValue("$j", (double)jumlah);
        cmd.Parameters.AddWithValue("$ket", (object?)keterangan ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$by", createdBy);
        cmd.Parameters.AddWithValue("$at", DateTime.Now.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    public static void Update(int id, DateTime tanggal, int kelasId, decimal jumlah, string? keterangan)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            """
            UPDATE Pemasukan
            SET Tanggal = $t, KelasId = $k, Jumlah = $j, Keterangan = $ket
            WHERE Id = $id;
            """;
        cmd.Parameters.AddWithValue("$t", tanggal.Date.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$k", kelasId);
        cmd.Parameters.AddWithValue("$j", (double)jumlah);
        cmd.Parameters.AddWithValue("$ket", (object?)keterangan ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public static void Delete(int id)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Pemasukan WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}

public static class PengeluaranRepository
{
    public static List<Pengeluaran> GetByRange(DateTime from, DateTime to)
    {
        var f = from.Date.ToString("yyyy-MM-dd");
        var t = to.Date.ToString("yyyy-MM-dd");
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            """
            SELECT e.Id, e.Tanggal, e.CoaId, c.Nama, c.Kode, e.Jumlah, e.Keterangan, e.CreatedBy, e.CreatedAt
            FROM Pengeluaran e
            JOIN Coa c ON c.Id = e.CoaId
            WHERE e.Tanggal >= $f AND e.Tanggal <= $t
            ORDER BY e.Tanggal, e.Id;
            """;
        cmd.Parameters.AddWithValue("$f", f);
        cmd.Parameters.AddWithValue("$t", t);
        return ReadList(cmd);
    }

    public static List<Pengeluaran> GetAll()
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            """
            SELECT e.Id, e.Tanggal, e.CoaId, c.Nama, c.Kode, e.Jumlah, e.Keterangan, e.CreatedBy, e.CreatedAt
            FROM Pengeluaran e
            JOIN Coa c ON c.Id = e.CoaId
            ORDER BY e.Tanggal DESC, e.Id DESC;
            """;
        return ReadList(cmd);
    }

    private static List<Pengeluaran> ReadList(Microsoft.Data.Sqlite.SqliteCommand cmd)
    {
        var list = new List<Pengeluaran>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Pengeluaran
            {
                Id = r.GetInt32(0),
                Tanggal = DateTime.Parse(r.GetString(1)),
                CoaId = r.GetInt32(2),
                NamaCoa = r.GetString(3),
                KodeCoa = r.GetString(4),
                Jumlah = Convert.ToDecimal(r.GetDouble(5)),
                Keterangan = r.IsDBNull(6) ? null : r.GetString(6),
                CreatedBy = r.GetString(7),
                CreatedAt = DateTime.Parse(r.GetString(8))
            });
        }
        return list;
    }

    public static void Insert(DateTime tanggal, int coaId, decimal jumlah, string? keterangan, string createdBy)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            """
            INSERT INTO Pengeluaran (Tanggal, CoaId, Jumlah, Keterangan, CreatedBy, CreatedAt)
            VALUES ($t, $c, $j, $ket, $by, $at);
            """;
        cmd.Parameters.AddWithValue("$t", tanggal.Date.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$c", coaId);
        cmd.Parameters.AddWithValue("$j", (double)jumlah);
        cmd.Parameters.AddWithValue("$ket", (object?)keterangan ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$by", createdBy);
        cmd.Parameters.AddWithValue("$at", DateTime.Now.ToString("o"));
        cmd.ExecuteNonQuery();
    }

    public static void Update(int id, DateTime tanggal, int coaId, decimal jumlah, string? keterangan)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            """
            UPDATE Pengeluaran
            SET Tanggal = $t, CoaId = $c, Jumlah = $j, Keterangan = $ket
            WHERE Id = $id;
            """;
        cmd.Parameters.AddWithValue("$t", tanggal.Date.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$c", coaId);
        cmd.Parameters.AddWithValue("$j", (double)jumlah);
        cmd.Parameters.AddWithValue("$ket", (object?)keterangan ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public static void Delete(int id)
    {
        using var conn = Database.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Pengeluaran WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }
}
