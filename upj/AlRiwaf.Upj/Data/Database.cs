using Microsoft.Data.Sqlite;

namespace AlRiwaf.Upj.Data;

public static class Database
{
    private static string? _connectionString;

    public static string DbPath { get; private set; } = "";

    public static void Initialize()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AlRiwaf.Upj");
        Directory.CreateDirectory(dir);
        DbPath = Path.Combine(dir, "upj.db");
        _connectionString = $"Data Source={DbPath}";

        using var conn = Open();
        CreateSchema(conn);
        Seed(conn);
    }

    public static SqliteConnection Open()
    {
        if (_connectionString is null)
            throw new InvalidOperationException("Database belum diinisialisasi.");
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    private static void CreateSchema(SqliteConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText =
            """
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Nama TEXT NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Kelas (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                NamaKelas TEXT NOT NULL UNIQUE,
                IsActive INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Coa (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Kode TEXT NOT NULL UNIQUE,
                Nama TEXT NOT NULL,
                Persen REAL NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1
            );

            CREATE TABLE IF NOT EXISTS Pemasukan (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Tanggal TEXT NOT NULL,
                KelasId INTEGER NOT NULL,
                Jumlah REAL NOT NULL,
                Keterangan TEXT NULL,
                CreatedBy TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                FOREIGN KEY (KelasId) REFERENCES Kelas(Id)
            );

            CREATE TABLE IF NOT EXISTS Pengeluaran (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Tanggal TEXT NOT NULL,
                CoaId INTEGER NOT NULL,
                Jumlah REAL NOT NULL,
                Keterangan TEXT NULL,
                CreatedBy TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                FOREIGN KEY (CoaId) REFERENCES Coa(Id)
            );
            """;
        cmd.ExecuteNonQuery();
    }

    private static void Seed(SqliteConnection conn)
    {
        using (var check = conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(*) FROM Users;";
            var count = Convert.ToInt64(check.ExecuteScalar());
            if (count == 0)
            {
                using var insert = conn.CreateCommand();
                insert.CommandText =
                    """
                    INSERT INTO Users (Username, PasswordHash, Nama, IsActive)
                    VALUES ($u, $p, $n, 1);
                    """;
                insert.Parameters.AddWithValue("$u", "admin");
                insert.Parameters.AddWithValue("$p", BCrypt.Net.BCrypt.HashPassword("Admin@123"));
                insert.Parameters.AddWithValue("$n", "Administrator");
                insert.ExecuteNonQuery();
            }
        }

        using (var check = conn.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(*) FROM Coa;";
            var count = Convert.ToInt64(check.ExecuteScalar());
            if (count == 0)
            {
                InsertCoa(conn, "1", "10% UTK PENGELOLA", 10);
                InsertCoa(conn, "2", "10% UTK BAZNAS", 10);
                InsertCoa(conn, "3", "50% UTK KEGIATAN KEAGAMAAN", 50);
                InsertCoa(conn, "4", "30% UTK KEGIATAN KEAGAMAAN", 30);
            }
        }

        SeedKelas(conn);
    }

    private static void SeedKelas(SqliteConnection conn)
    {
        string[] kelasList =
        [
            "INFAK KELAS VII-1",
            "INFAK KELAS VII-2",
            "INFAK KELAS VII-3",
            "INFAK KELAS VII-4",
            "INFAK KELAS VII-5",
            "INFAK KELAS VII-6",
            "INFAK KELAS VII-7",
            "INFAK KELAS VII-8",
            "INFAK KELAS VII-9",
            "INFAK KELAS VII-10",
            "INFAK KELAS VII-11"
        ];

        foreach (var nama in kelasList)
        {
            using var check = conn.CreateCommand();
            check.CommandText = "SELECT COUNT(*) FROM Kelas WHERE NamaKelas = $n;";
            check.Parameters.AddWithValue("$n", nama);
            var exists = Convert.ToInt64(check.ExecuteScalar()) > 0;
            if (exists) continue;

            using var insert = conn.CreateCommand();
            insert.CommandText = "INSERT INTO Kelas (NamaKelas, IsActive) VALUES ($n, 1);";
            insert.Parameters.AddWithValue("$n", nama);
            insert.ExecuteNonQuery();
        }

        // Nonaktifkan placeholder lama jika masih ada
        using (var deactivate = conn.CreateCommand())
        {
            deactivate.CommandText = "UPDATE Kelas SET IsActive = 0 WHERE NamaKelas = 'Kelas Umum';";
            deactivate.ExecuteNonQuery();
        }
    }

    private static void InsertCoa(SqliteConnection conn, string kode, string nama, decimal persen)
    {
        using var insert = conn.CreateCommand();
        insert.CommandText =
            """
            INSERT INTO Coa (Kode, Nama, Persen, IsActive)
            VALUES ($k, $n, $p, 1);
            """;
        insert.Parameters.AddWithValue("$k", kode);
        insert.Parameters.AddWithValue("$n", nama);
        insert.Parameters.AddWithValue("$p", (double)persen);
        insert.ExecuteNonQuery();
    }
}
