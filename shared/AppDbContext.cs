using AlRiwaf.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Menu> Menus => Set<Menu>();
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
    public DbSet<HeroSection> HeroSections => Set<HeroSection>();
    public DbSet<ProgramItem> Programs => Set<ProgramItem>();
    public DbSet<LaporanKas> LaporanKas => Set<LaporanKas>();
    public DbSet<RekeningDonasi> RekeningDonasi => Set<RekeningDonasi>();
    public DbSet<DonasiSetting> DonasiSettings => Set<DonasiSetting>();
    public DbSet<Berita> Berita => Set<Berita>();
    public DbSet<KasDetail> KasDetails => Set<KasDetail>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Shop> Shops => Set<Shop>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<CourierLocation> CourierLocations => Set<CourierLocation>();
    public DbSet<FcmToken> FcmTokens => Set<FcmToken>();
    public DbSet<ChatThread> ChatThreads => Set<ChatThread>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<EmailOtp> EmailOtps => Set<EmailOtp>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<WalletLedger> WalletLedgers => Set<WalletLedger>();
    public DbSet<WalletTopUp> WalletTopUps => Set<WalletTopUp>();
    public DbSet<PpobProduct> PpobProducts => Set<PpobProduct>();
    public DbSet<PpobTransaction> PpobTransactions => Set<PpobTransaction>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<DriverProfile> DriverProfiles => Set<DriverProfile>();
    public DbSet<DriverVehicle> DriverVehicles => Set<DriverVehicle>();
    public DbSet<DriverPresence> DriverPresences => Set<DriverPresence>();
    public DbSet<RideFareRule> RideFareRules => Set<RideFareRule>();
    public DbSet<RideOrder> RideOrders => Set<RideOrder>();
    public DbSet<RideLocationPing> RideLocationPings => Set<RideLocationPing>();
    public DbSet<RideInfak> RideInfaks => Set<RideInfak>();
    public DbSet<LastPosition> LastPositions => Set<LastPosition>();
    public DbSet<JumatPetugas> JumatPetugas => Set<JumatPetugas>();
    public DbSet<AdzanSound> AdzanSounds => Set<AdzanSound>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("users");
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(50).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
            e.Property(x => x.NamaLengkap).HasMaxLength(150).IsRequired();
            e.Property(x => x.LevelAkses).HasMaxLength(20).IsRequired();
        });

        modelBuilder.Entity<Menu>(e =>
        {
            e.ToTable("menus");
            e.Property(x => x.Judul).HasMaxLength(100).IsRequired();
            e.Property(x => x.Url).HasMaxLength(255).IsRequired();
            e.Property(x => x.Tipe).HasMaxLength(20).IsRequired();
            e.Property(x => x.Icon).HasMaxLength(50);
            e.HasOne(x => x.Parent)
                .WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SiteSetting>(e =>
        {
            e.ToTable("site_settings");
            e.Property(x => x.NamaMasjid).HasMaxLength(150).IsRequired();
            e.Property(x => x.Tagline).HasMaxLength(150);
            e.Property(x => x.Alamat).HasMaxLength(255);
            e.Property(x => x.Telepon).HasMaxLength(50);
            e.Property(x => x.LogoFile).HasMaxLength(255);
            e.Property(x => x.CopyrightText).HasMaxLength(255);
            e.Property(x => x.KotaShalat).HasMaxLength(100);
            e.Property(x => x.NegaraShalat).HasMaxLength(100);
            e.Property(x => x.AdzanFile).HasMaxLength(255);
            e.Property(x => x.SeoTitle).HasMaxLength(180);
            e.Property(x => x.SeoDescription).HasMaxLength(320);
            e.Property(x => x.SeoKeywords).HasMaxLength(255);
            e.Property(x => x.CanonicalBaseUrl).HasMaxLength(255);
        });

        modelBuilder.Entity<HeroSection>(e =>
        {
            e.ToTable("hero_sections");
            e.Property(x => x.BadgeText).HasMaxLength(150);
            e.Property(x => x.TeksArab).HasMaxLength(255);
            e.Property(x => x.Judul).HasMaxLength(255).IsRequired();
            e.Property(x => x.Cta1Teks).HasMaxLength(100);
            e.Property(x => x.Cta1Url).HasMaxLength(255);
            e.Property(x => x.Cta2Teks).HasMaxLength(100);
            e.Property(x => x.Cta2Url).HasMaxLength(255);
            e.Property(x => x.BackgroundFile).HasMaxLength(255);
        });

        modelBuilder.Entity<ProgramItem>(e =>
        {
            e.ToTable("programs");
            e.Property(x => x.Kategori).HasMaxLength(100);
            e.Property(x => x.Judul).HasMaxLength(200).IsRequired();
            e.Property(x => x.IconFile).HasMaxLength(255);
            e.Property(x => x.Jadwal).HasMaxLength(150);
            e.Property(x => x.Lokasi).HasMaxLength(100);
        });

        modelBuilder.Entity<LaporanKas>(e =>
        {
            e.ToTable("laporan_kas");
            e.Property(x => x.TotalMasuk).HasPrecision(18, 2);
            e.Property(x => x.TotalKeluar).HasPrecision(18, 2);
            e.Property(x => x.Saldo).HasPrecision(18, 2);
            e.Property(x => x.KetMasuk).HasMaxLength(255);
            e.Property(x => x.KetKeluar).HasMaxLength(255);
            e.Property(x => x.KetSaldo).HasMaxLength(255);
        });

        modelBuilder.Entity<RekeningDonasi>(e =>
        {
            e.ToTable("rekening_donasi");
            e.Property(x => x.NamaBank).HasMaxLength(100).IsRequired();
            e.Property(x => x.NoRekening).HasMaxLength(50).IsRequired();
            e.Property(x => x.AtasNama).HasMaxLength(150).IsRequired();
        });

        modelBuilder.Entity<DonasiSetting>(e =>
        {
            e.ToTable("donasi_settings");
            e.Property(x => x.Judul).HasMaxLength(255).IsRequired();
            e.Property(x => x.QrisFile).HasMaxLength(255);
        });

        modelBuilder.Entity<Berita>(e =>
        {
            e.ToTable("berita");
            e.Property(x => x.Judul).HasMaxLength(255).IsRequired();
            e.Property(x => x.Ringkasan).HasMaxLength(500);
            e.Property(x => x.GambarFile).HasMaxLength(255);
            e.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<KasDetail>(e =>
        {
            e.ToTable("kas_detail");
            e.Property(x => x.Tipe).HasMaxLength(20).IsRequired();
            e.Property(x => x.Nama).HasMaxLength(200).IsRequired();
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.FileName).HasMaxLength(255);
            e.HasIndex(x => x.Tanggal);
            e.HasIndex(x => x.Tipe);
        });

        modelBuilder.Entity<AppUser>(e =>
        {
            e.ToTable("app_users");
            e.HasIndex(x => x.Username).IsUnique();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Username).HasMaxLength(50).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(255).IsRequired();
            e.Property(x => x.NamaLengkap).HasMaxLength(150).IsRequired();
            e.Property(x => x.Telepon).HasMaxLength(30);
            e.Property(x => x.Role).HasMaxLength(20).IsRequired();
            e.HasOne(x => x.Shop).WithOne(x => x.Owner).HasForeignKey<Shop>(x => x.OwnerUserId);
        });

        modelBuilder.Entity<EmailOtp>(e =>
        {
            e.ToTable("email_otps");
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.Property(x => x.Purpose).HasMaxLength(40).IsRequired();
            e.Property(x => x.CodeHash).HasMaxLength(255).IsRequired();
            e.Property(x => x.RequestIp).HasMaxLength(64);
            e.HasIndex(x => new { x.Email, x.Purpose, x.CreatedAt });
            e.HasIndex(x => x.ExpiresAt);
        });

        modelBuilder.Entity<Shop>(e =>
        {
            e.ToTable("shops");
            e.Property(x => x.NamaToko).HasMaxLength(150).IsRequired();
            e.Property(x => x.Alamat).HasMaxLength(255);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.LogoFile).HasMaxLength(255);
            e.Property(x => x.CatatanAdmin).HasMaxLength(500);
            e.HasIndex(x => x.Status);
        });

        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("products");
            e.Property(x => x.Nama).HasMaxLength(200).IsRequired();
            e.Property(x => x.Harga).HasPrecision(18, 2);
            e.Property(x => x.ImageFile).HasMaxLength(255);
            e.HasOne(x => x.Shop).WithMany(x => x.Products).HasForeignKey(x => x.ShopId);
        });

        modelBuilder.Entity<StockMovement>(e =>
        {
            e.ToTable("stock_movements");
            e.Property(x => x.Tipe).HasMaxLength(20).IsRequired();
            e.Property(x => x.Note).HasMaxLength(255);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId);
        });

        modelBuilder.Entity<Order>(e =>
        {
            e.ToTable("orders");
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.AlamatKirim).HasMaxLength(255);
            e.Property(x => x.MetodeBayar).HasMaxLength(20);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.Property(x => x.Note).HasMaxLength(500);
            e.HasOne(x => x.Buyer).WithMany().HasForeignKey(x => x.BuyerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Shop).WithMany().HasForeignKey(x => x.ShopId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ChatThread).WithOne(x => x.Order).HasForeignKey<ChatThread>(x => x.OrderId);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.ToTable("order_items");
            e.Property(x => x.Harga).HasPrecision(18, 2);
            e.HasOne(x => x.Order).WithMany(x => x.Items).HasForeignKey(x => x.OrderId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CourierLocation>(e =>
        {
            e.ToTable("courier_locations");
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
            e.HasIndex(x => new { x.OrderId, x.RecordedAt });
        });

        modelBuilder.Entity<FcmToken>(e =>
        {
            e.ToTable("fcm_tokens");
            e.Property(x => x.Token).HasMaxLength(512).IsRequired();
            e.HasIndex(x => x.Token).IsUnique();
            e.HasOne(x => x.AppUser).WithMany(x => x.FcmTokens).HasForeignKey(x => x.AppUserId);
        });

        modelBuilder.Entity<ChatThread>(e =>
        {
            e.ToTable("chat_threads");
            e.HasIndex(x => x.OrderId).IsUnique();
        });

        modelBuilder.Entity<ChatMessage>(e =>
        {
            e.ToTable("chat_messages");
            e.Property(x => x.Body).HasMaxLength(2000).IsRequired();
            e.HasOne(x => x.Thread).WithMany(x => x.Messages).HasForeignKey(x => x.ThreadId);
        });

        modelBuilder.Entity<Wallet>(e =>
        {
            e.ToTable("wallets");
            e.HasIndex(x => x.AppUserId).IsUnique();
            e.Property(x => x.Balance).HasPrecision(18, 2);
            e.HasOne(x => x.AppUser).WithMany().HasForeignKey(x => x.AppUserId);
        });

        modelBuilder.Entity<WalletLedger>(e =>
        {
            e.ToTable("wallet_ledgers");
            e.Property(x => x.Type).HasMaxLength(20).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.BalanceAfter).HasPrecision(18, 2);
            e.Property(x => x.RefType).HasMaxLength(40).IsRequired();
            e.Property(x => x.RefId).HasMaxLength(80);
            e.Property(x => x.Note).HasMaxLength(255);
            e.HasOne(x => x.Wallet).WithMany(x => x.Ledgers).HasForeignKey(x => x.WalletId);
            e.HasIndex(x => new { x.WalletId, x.CreatedAt });
            e.HasIndex(x => new { x.RefType, x.RefId });
        });

        modelBuilder.Entity<WalletTopUp>(e =>
        {
            e.ToTable("wallet_topups");
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.VaNumber).HasMaxLength(40).IsRequired();
            e.Property(x => x.BankCode).HasMaxLength(20).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.ExternalRef).HasMaxLength(80);
            e.HasIndex(x => x.VaNumber);
            e.HasIndex(x => new { x.AppUserId, x.CreatedAt });
            e.HasOne(x => x.AppUser).WithMany().HasForeignKey(x => x.AppUserId);
        });

        modelBuilder.Entity<PpobProduct>(e =>
        {
            e.ToTable("ppob_products");
            e.Property(x => x.Category).HasMaxLength(40).IsRequired();
            e.Property(x => x.Brand).HasMaxLength(40).IsRequired();
            e.Property(x => x.BuyerSkuCode).HasMaxLength(80).IsRequired();
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.CostPrice).HasPrecision(18, 2);
            e.Property(x => x.SellPrice).HasPrecision(18, 2);
            e.Property(x => x.Provider).HasMaxLength(40).IsRequired();
            e.HasIndex(x => x.BuyerSkuCode).IsUnique();
            e.HasIndex(x => new { x.Category, x.IsActive });
        });

        modelBuilder.Entity<PpobTransaction>(e =>
        {
            e.ToTable("ppob_transactions");
            e.Property(x => x.CustomerNo).HasMaxLength(40).IsRequired();
            e.Property(x => x.CustomerName).HasMaxLength(150);
            e.Property(x => x.MeterNo).HasMaxLength(40);
            e.Property(x => x.SegmentPower).HasMaxLength(80);
            e.Property(x => x.RefId).HasMaxLength(80).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.CostPrice).HasPrecision(18, 2);
            e.Property(x => x.SellPrice).HasPrecision(18, 2);
            e.Property(x => x.Sn).HasMaxLength(255);
            e.Property(x => x.ProviderMessage).HasMaxLength(255);
            e.HasIndex(x => x.RefId).IsUnique();
            e.HasIndex(x => new { x.AppUserId, x.CreatedAt });
            e.HasOne(x => x.AppUser).WithMany().HasForeignKey(x => x.AppUserId);
            e.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InboxMessage>(e =>
        {
            e.ToTable("inbox_messages");
            e.Property(x => x.Type).HasMaxLength(40).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.RefType).HasMaxLength(40);
            e.Property(x => x.RefId).HasMaxLength(80);
            e.HasIndex(x => new { x.AppUserId, x.CreatedAt });
            e.HasOne(x => x.AppUser).WithMany().HasForeignKey(x => x.AppUserId);
        });

        modelBuilder.Entity<UserProfile>(e =>
        {
            e.ToTable("user_profiles");
            e.HasKey(x => x.AppUserId);
            e.Property(x => x.FotoProfilFile).HasMaxLength(255);
            e.Property(x => x.FotoKtpFile).HasMaxLength(255);
            e.Property(x => x.AlamatKtp).HasMaxLength(500);
            e.Property(x => x.JenisKelamin).HasMaxLength(5);
            e.Property(x => x.Nik).HasMaxLength(20);
            e.HasOne(x => x.AppUser).WithOne(x => x.Profile).HasForeignKey<UserProfile>(x => x.AppUserId);
        });

        modelBuilder.Entity<DriverProfile>(e =>
        {
            e.ToTable("driver_profiles");
            e.HasKey(x => x.AppUserId);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.CatatanAdmin).HasMaxLength(500);
            e.HasIndex(x => x.Status);
            e.HasOne(x => x.AppUser).WithOne(x => x.DriverProfile).HasForeignKey<DriverProfile>(x => x.AppUserId);
        });

        modelBuilder.Entity<DriverVehicle>(e =>
        {
            e.ToTable("driver_vehicles");
            e.HasKey(x => x.AppUserId);
            e.Property(x => x.Jenis).HasMaxLength(20).IsRequired();
            e.Property(x => x.NomorPolisi).HasMaxLength(20).IsRequired();
            e.Property(x => x.Merk).HasMaxLength(80);
            e.Property(x => x.Tipe).HasMaxLength(80);
            e.Property(x => x.Warna).HasMaxLength(40);
            e.Property(x => x.NomorRangka).HasMaxLength(80);
            e.Property(x => x.NomorMesin).HasMaxLength(80);
            e.Property(x => x.FotoStnkFile).HasMaxLength(255);
            e.HasOne(x => x.Driver).WithOne(x => x.Vehicle).HasForeignKey<DriverVehicle>(x => x.AppUserId);
        });

        modelBuilder.Entity<DriverPresence>(e =>
        {
            e.ToTable("driver_presences");
            e.HasKey(x => x.AppUserId);
            e.HasIndex(x => new { x.IsOnline, x.UpdatedAt });
            e.HasOne(x => x.Driver).WithOne(x => x.Presence).HasForeignKey<DriverPresence>(x => x.AppUserId);
        });

        modelBuilder.Entity<RideFareRule>(e =>
        {
            e.ToTable("ride_fare_rules");
            e.Property(x => x.Name).HasMaxLength(80).IsRequired();
            e.Property(x => x.BaseFare).HasPrecision(18, 2);
            e.Property(x => x.PerKm).HasPrecision(18, 2);
            e.Property(x => x.MinFare).HasPrecision(18, 2);
        });

        modelBuilder.Entity<RideOrder>(e =>
        {
            e.ToTable("ride_orders");
            e.Property(x => x.PickupLabel).HasMaxLength(255).IsRequired();
            e.Property(x => x.DestLabel).HasMaxLength(255).IsRequired();
            e.Property(x => x.FareAmount).HasPrecision(18, 2);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.PaymentMethod).HasMaxLength(20).IsRequired();
            e.HasIndex(x => new { x.Status, x.CreatedAt });
            e.HasIndex(x => new { x.PassengerId, x.CreatedAt });
            e.HasIndex(x => new { x.DriverId, x.CreatedAt });
            e.HasOne(x => x.Passenger).WithMany().HasForeignKey(x => x.PassengerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Driver).WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RideLocationPing>(e =>
        {
            e.ToTable("ride_location_pings");
            e.HasOne(x => x.RideOrder).WithMany(x => x.LocationPings).HasForeignKey(x => x.RideOrderId);
            e.HasIndex(x => new { x.RideOrderId, x.RecordedAt });
        });

        modelBuilder.Entity<RideInfak>(e =>
        {
            e.ToTable("ride_infaks");
            e.HasKey(x => x.RideOrderId);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasOne(x => x.RideOrder).WithOne(x => x.Infak).HasForeignKey<RideInfak>(x => x.RideOrderId);
        });

        modelBuilder.Entity<LastPosition>(e =>
        {
            e.ToTable("last_position");
            e.Property(x => x.DriverId).HasColumnName("driver_id");
            e.Property(x => x.OrderId).HasColumnName("order_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.JenisKendaraan).HasColumnName("jenis_kendaraan").HasMaxLength(20).IsRequired();
            e.Property(x => x.Lat).HasColumnName("lat");
            e.Property(x => x.Lon).HasColumnName("lon");
            e.Property(x => x.GpsTime).HasColumnName("gps_time");
            e.Property(x => x.Addr).HasColumnName("addr").HasMaxLength(500);
            e.Property(x => x.Speed).HasColumnName("speed");
            e.HasIndex(x => new { x.DriverId, x.GpsTime });
            e.HasIndex(x => new { x.OrderId, x.GpsTime });
        });

        modelBuilder.Entity<JumatPetugas>(e =>
        {
            e.ToTable("jumat_petugas");
            e.Property(x => x.Imam).HasMaxLength(150).IsRequired();
            e.Property(x => x.Bilal).HasMaxLength(150).IsRequired();
            e.Property(x => x.Muadzin).HasMaxLength(150).IsRequired();
            e.Property(x => x.Catatan).HasMaxLength(500);
            e.HasIndex(x => x.Tanggal).IsUnique();
        });

        modelBuilder.Entity<AdzanSound>(e =>
        {
            e.ToTable("adzan_sounds");
            e.Property(x => x.Nama).HasMaxLength(150).IsRequired();
            e.Property(x => x.SourcePath).HasMaxLength(255).IsRequired();
            e.HasIndex(x => x.IsEnabled);
        });
    }
}
