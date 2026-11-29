using Aldebaran.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aldebaran.DataAccess.Configuration
{
    public class ProformaReferenceDictionaryConfiguration : IEntityTypeConfiguration<ProformaReferenceDictionary>
    {
        public void Configure(EntityTypeBuilder<ProformaReferenceDictionary> builder)
        {
            builder.ToTable("PROFORMA_REFERENCE_DICTIONARY", "dbo");
            builder.HasKey(x => x.ProformaReferenceDictionaryId).HasName("PK_PROFORMA_REFERENCE_DICTIONARY");
            builder.Property(x => x.ProformaReferenceDictionaryId).HasColumnName(@"PROFORMA_REFERENCE_DICTIONARY_ID").HasColumnType("int").IsRequired().ValueGeneratedOnAdd().UseIdentityColumn();
            builder.Property(x => x.SourceTerm).HasColumnName(@"SOURCE_TERM").HasColumnType("varchar(50)").IsUnicode(false).HasMaxLength(50).IsRequired();
            builder.Property(x => x.ReferenceName).HasColumnName(@"REFERENCE_NAME").HasColumnType("varchar(50)").IsUnicode(false).HasMaxLength(50).IsRequired();
            builder.Property(x => x.IsActive).HasColumnName(@"IS_ACTIVE").HasColumnType("bit").IsRequired();
            builder.Property(x => x.CreationDate).HasColumnName(@"CREATION_DATE").HasColumnType("datetime").IsRequired().ValueGeneratedOnAdd();
        }
    }
}
