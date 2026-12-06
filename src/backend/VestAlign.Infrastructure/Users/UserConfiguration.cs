using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VestAlign.Domain.Users;

namespace VestAlign.Infrastructure.Users;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public const string Table = "users";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable(Table);
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).HasConversion(id => id.Value, value => new UserId(value)).ValueGeneratedNever();
        builder.OwnsOne(user => user.ExternalIdentity, identity =>
        {
            identity.Property(i => i.Issuer).HasColumnName("issuer").HasMaxLength(ExternalIdentity.MaxLength).IsRequired();
            identity.Property(i => i.Subject).HasColumnName("subject").HasMaxLength(ExternalIdentity.MaxLength).IsRequired();
            // One user per identity; AddIfAbsentAsync relies on it (ON CONFLICT) for a race-free first sign-in.
            identity.HasIndex(i => new { i.Issuer, i.Subject }).IsUnique().HasDatabaseName("ux_users_issuer_subject");
        });
        builder.Navigation(user => user.ExternalIdentity).IsRequired();
        builder.Property(user => user.CreatedAt).IsRequired();
        builder.Ignore(user => user.DomainEvents);
    }
}
