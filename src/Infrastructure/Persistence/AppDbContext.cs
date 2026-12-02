using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

// Одиниця роботи: відстежує зміни рядків і формує SQL під час SaveChanges.
// Не потокобезпечний, тому в Api реєструється як Scoped — один контекст на HTTP-запит.
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<OrderRow> Orders => Set<OrderRow>();
    public DbSet<OrderLineRow> OrderLines => Set<OrderLineRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<OrderRow>();
        order.ToTable("Orders");
        order.HasKey(o => o.Id);                                        // string-ключ ORD-XXXXXXXX
        order.Property(o => o.Id).HasMaxLength(32);
        order.Property(o => o.CustomerId).IsRequired().HasMaxLength(20);
        order.Property(o => o.CreatedAt).IsRequired();
        order.Property(o => o.Status).IsRequired().HasMaxLength(16);     // Draft / Confirmed / Cancelled
        order.HasIndex(o => o.CustomerId);                              // ліміт чернеток шукає за клієнтом

        // 1:N — у замовлення багато рядків; видалення замовлення видаляє і його рядки.
        order.HasMany(o => o.Lines)
             .WithOne(l => l.Order)
             .HasForeignKey(l => l.OrderId)
             .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OrderLineRow>(line =>
        {
            line.ToTable("OrderLines");
            line.HasKey(l => l.Id);
            line.Property(l => l.ProductId).IsRequired().HasMaxLength(20);
            line.Property(l => l.ProductName).IsRequired().HasMaxLength(200);
            line.Property(l => l.Price).IsRequired();
            line.Property(l => l.Quantity).IsRequired();
            // Номер рядка унікальний у межах одного замовлення.
            line.HasIndex(l => new { l.OrderId, l.Position }).IsUnique();
        });
    }
}