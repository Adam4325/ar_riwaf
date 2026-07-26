using Npgsql;

await using var conn = new NpgsqlConnection("Host=127.0.0.1;Port=5432;Database=alriwaf;Username=postgres");
await conn.OpenAsync();

await using (var check = new NpgsqlCommand(@"SELECT COUNT(*) FROM menus WHERE ""Url""='/Admin/KasDetail'", conn))
{
    var n = (long)(await check.ExecuteScalarAsync() ?? 0L);
    if (n == 0)
    {
        await using var ins = new NpgsqlCommand(@"
INSERT INTO menus (""Judul"", ""Url"", ""Tipe"", ""Urutan"", ""Icon"", ""IsActive"", ""CreatedAt"", ""UpdatedAt"")
VALUES ('Detail Kas', '/Admin/KasDetail', 'admin', 8, 'list', TRUE, NOW(), NOW());", conn);
        await ins.ExecuteNonQueryAsync();
        Console.WriteLine("Menu Detail Kas inserted");
    }
    else Console.WriteLine("Menu Detail Kas exists");
}

await using (var cnt = new NpgsqlCommand(@"SELECT COUNT(*) FROM kas_detail", conn))
{
    var n = (long)(await cnt.ExecuteScalarAsync() ?? 0L);
    if (n == 0)
    {
        await using var ins = new NpgsqlCommand(@"
INSERT INTO kas_detail (""Tipe"", ""Nama"", ""Tanggal"", ""Total"", ""Note"", ""IsPublished"", ""CreatedAt"", ""UpdatedAt"") VALUES
('Masuk', 'Infaq Jumat', CURRENT_DATE - 14, 12500000, 'Kotak infaq jumat minggu 1-2', TRUE, NOW(), NOW()),
('Masuk', 'Donasi Online', CURRENT_DATE - 7, 36000000, 'Transfer BSI & Mandiri', TRUE, NOW(), NOW()),
('Keluar', 'Listrik & Air', CURRENT_DATE - 10, 4200000, 'Tagihan PLN & PDAM', TRUE, NOW(), NOW()),
('Keluar', 'Program Sosial Jumat Berkah', CURRENT_DATE - 3, 14000000, 'Paket sembako & konsumsi', TRUE, NOW(), NOW());
", conn);
        await ins.ExecuteNonQueryAsync();
        Console.WriteLine("Sample kas_detail inserted");
    }
    else Console.WriteLine($"kas_detail already has {n} rows");
}
