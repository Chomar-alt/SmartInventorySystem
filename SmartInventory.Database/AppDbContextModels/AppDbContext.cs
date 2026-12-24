using Microsoft.EntityFrameworkCore;

namespace SmartInventory.Database.AppDbContextModels;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public virtual DbSet<TblBusiness> TblBusinesses { get; set; }
    public virtual DbSet<TblCategory> TblCategories { get; set; }
    public virtual DbSet<TblLocation> TblLocations { get; set; }
    public virtual DbSet<TblLocationStock> TblLocationStocks { get; set; }
    public virtual DbSet<TblLowStockAlert> TblLowStockAlerts { get; set; }
    public virtual DbSet<TblProduct> TblProducts { get; set; }
    public virtual DbSet<TblStockTransaction> TblStockTransactions { get; set; }
    public virtual DbSet<TblSupplier> TblSuppliers { get; set; }
    public virtual DbSet<TblUnit> TblUnits { get; set; }
    public virtual DbSet<TblUser> TblUsers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TblBusiness>(entity =>
        {
            entity.ToTable("TblBusinesses");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.BusinessType).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Currency).HasMaxLength(10).HasDefaultValue("MMK");
            entity.Property(e => e.TelegramChatId).HasMaxLength(100);
            entity.Property(e => e.AlertEmailAddress).HasMaxLength(150);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
        });

        modelBuilder.Entity<TblLocation>(entity =>
        {
            entity.ToTable("TblLocations");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.TelegramChatId).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.HasOne(d => d.Business).WithMany(p => p.TblLocations)
                .HasForeignKey(d => d.BusinessId).OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TblUser>(entity =>
        {
            entity.ToTable("TblUsers");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.FullName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(150).IsRequired();
            entity.Property(e => e.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Role).HasMaxLength(20).IsRequired();
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.HasOne(d => d.Business).WithMany(p => p.TblUsers)
                .HasForeignKey(d => d.BusinessId).OnDelete(DeleteBehavior.ClientSetNull);
            entity.HasOne(d => d.Location).WithMany(p => p.TblUsers)
                .HasForeignKey(d => d.LocationId).OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TblCategory>(entity =>
        {
            entity.ToTable("TblCategories");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
            entity.HasOne(d => d.Business).WithMany(p => p.TblCategories)
                .HasForeignKey(d => d.BusinessId).OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TblUnit>(entity =>
        {
            entity.ToTable("TblUnits");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(50).IsRequired();
            entity.Property(e => e.ShortName).HasMaxLength(20).IsRequired();
            entity.HasOne(d => d.Business).WithMany(p => p.TblUnits)
                .HasForeignKey(d => d.BusinessId).OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TblSupplier>(entity =>
        {
            entity.ToTable("TblSuppliers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.HasOne(d => d.Business).WithMany(p => p.TblSuppliers)
                .HasForeignKey(d => d.BusinessId).OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TblProduct>(entity =>
        {
            entity.ToTable("TblProducts");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.BusinessId, e.Sku }).IsUnique();
            entity.Property(e => e.Sku).HasMaxLength(100).IsRequired();
            entity.Property(e => e.BarcodeValue).HasMaxLength(150).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
            entity.Property(e => e.CostPrice).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.SellingPrice).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Specifications).HasMaxLength(300);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");

            entity.HasOne(d => d.Business).WithMany(p => p.TblProducts)
                .HasForeignKey(d => d.BusinessId).OnDelete(DeleteBehavior.ClientSetNull);
            entity.HasOne(d => d.Category).WithMany(p => p.TblProducts)
                .HasForeignKey(d => d.CategoryId).OnDelete(DeleteBehavior.ClientSetNull);
            entity.HasOne(d => d.Unit).WithMany(p => p.TblProducts)
                .HasForeignKey(d => d.UnitId).OnDelete(DeleteBehavior.ClientSetNull);
            entity.HasOne(d => d.Supplier).WithMany(p => p.TblProducts)
                .HasForeignKey(d => d.SupplierId).OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TblLocationStock>(entity =>
        {
            entity.ToTable("TblLocationStocks");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.LocationId, e.ProductId }).IsUnique();
            entity.Property(e => e.MinThreshold).HasDefaultValue(10);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(getutcdate())");
            entity.HasOne(d => d.Location).WithMany(p => p.TblLocationStocks)
                .HasForeignKey(d => d.LocationId).OnDelete(DeleteBehavior.ClientSetNull);
            entity.HasOne(d => d.Product).WithMany(p => p.TblLocationStocks)
                .HasForeignKey(d => d.ProductId).OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TblStockTransaction>(entity =>
        {
            entity.ToTable("TblStockTransactions");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TransactionType).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Reason).HasMaxLength(30).IsRequired();
            entity.Property(e => e.Notes).HasMaxLength(300);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.HasOne(d => d.Business).WithMany(p => p.TblStockTransactions)
                .HasForeignKey(d => d.BusinessId).OnDelete(DeleteBehavior.ClientSetNull);
            entity.HasOne(d => d.Location).WithMany(p => p.TblStockTransactions)
                .HasForeignKey(d => d.LocationId).OnDelete(DeleteBehavior.ClientSetNull);
            entity.HasOne(d => d.Product).WithMany(p => p.TblStockTransactions)
                .HasForeignKey(d => d.ProductId).OnDelete(DeleteBehavior.ClientSetNull);
            entity.HasOne(d => d.User).WithMany(p => p.TblStockTransactions)
                .HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TblLowStockAlert>(entity =>
        {
            entity.ToTable("TblLowStockAlerts");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("Active");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getutcdate())");
            entity.HasOne(d => d.Business).WithMany(p => p.TblLowStockAlerts)
                .HasForeignKey(d => d.BusinessId).OnDelete(DeleteBehavior.ClientSetNull);
            entity.HasOne(d => d.Location).WithMany(p => p.TblLowStockAlerts)
                .HasForeignKey(d => d.LocationId).OnDelete(DeleteBehavior.ClientSetNull);
            entity.HasOne(d => d.Product).WithMany(p => p.TblLowStockAlerts)
                .HasForeignKey(d => d.ProductId).OnDelete(DeleteBehavior.ClientSetNull);
        });
    }
}
