using Microsoft.EntityFrameworkCore;

namespace VestAlign.Infrastructure.Persistence;

/// <summary>The single VestAlign database context (ADR-0004). Entity sets arrive with their slices.</summary>
public sealed class VestAlignDbContext(DbContextOptions<VestAlignDbContext> options) : DbContext(options)
{
    public const string Schema = "vestalign";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VestAlignDbContext).Assembly);
    }
}
