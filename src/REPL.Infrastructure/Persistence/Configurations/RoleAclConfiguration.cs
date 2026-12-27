using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using REPL.Domain.Entities;

namespace REPL.Infrastructure.Persistence.Configurations;

public class RoleAclConfiguration : IEntityTypeConfiguration<RoleAcl>
{
    public void Configure(EntityTypeBuilder<RoleAcl> builder)
    {
        builder.ToTable("RoleAcls");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Topic)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.Access)
            .IsRequired();

        builder.HasOne(x => x.Role)
            .WithMany(x => x.Acls)
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}