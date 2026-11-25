using Aldebaran.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aldebaran.DataAccess.Configuration
{
    public class SystemParameterConfiguration : IEntityTypeConfiguration<SystemParameter>
    {
        public void Configure(EntityTypeBuilder<SystemParameter> builder)
        {
            builder.ToTable("SYSTEM_PARAMETERS", "dbo");
            builder.HasKey(x => x.ParameterKey).HasName("PK_SYSTEM_PARAMETERS");
            builder.Property(x => x.ParameterKey).HasColumnName(@"PARAMETER_KEY").HasColumnType("varchar(100)").IsUnicode(false).HasMaxLength(100).IsRequired();
            builder.Property(x => x.ParameterValue).HasColumnName(@"PARAMETER_VALUE").HasColumnType("nvarchar(4000)").IsRequired(false);
            builder.Property(x => x.Description).HasColumnName(@"DESCRIPTION").HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired(false);
            builder.Property(x => x.UpdateDate).HasColumnName(@"UPDATE_DATE").HasColumnType("datetime").IsRequired();
        }
    }
}
