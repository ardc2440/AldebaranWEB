using Aldebaran.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aldebaran.DataAccess.Configuration
{
    public class TemporaryPurchaseOrderConfiguration : IEntityTypeConfiguration<TemporaryPurchaseOrder>
    {
        public void Configure(EntityTypeBuilder<TemporaryPurchaseOrder> builder)
        {
            builder.ToTable("TEMPORARY_PURCHASE_ORDERS", "dbo");
            builder.HasKey(x => x.TemporaryPurchaseOrderId).HasName("PK_TEMPORARY_PURCHASE_ORDERS");
            builder.Property(x => x.TemporaryPurchaseOrderId).HasColumnName(@"TEMPORARY_PURCHASE_ORDER_ID").HasColumnType("int").IsRequired().ValueGeneratedOnAdd().UseIdentityColumn();
            builder.Property(x => x.FileName).HasColumnName(@"FILE_NAME").HasColumnType("varchar(100)").IsUnicode(false).HasMaxLength(100).IsRequired();
            builder.Property(x => x.OriginalFileName).HasColumnName(@"ORIGINAL_FILE_NAME").HasColumnType("nvarchar(255)").HasMaxLength(255).IsRequired();
            builder.Property(x => x.ProviderId).HasColumnName(@"PROVIDER_ID").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.ProformaNumber).HasColumnName(@"PROFORMA_NUMBER").HasColumnType("varchar(20)").IsUnicode(false).HasMaxLength(20).IsRequired(false);
            builder.Property(x => x.ProformaDate).HasColumnName(@"PROFORMA_DATE").HasColumnType("date").IsRequired(false);
            builder.Property(x => x.ReadProviderId).HasColumnName(@"READ_PROVIDER_ID").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.ReadProformaNumber).HasColumnName(@"READ_PROFORMA_NUMBER").HasColumnType("varchar(20)").IsUnicode(false).HasMaxLength(20).IsRequired(false);
            builder.Property(x => x.ReadProformaDate).HasColumnName(@"READ_PROFORMA_DATE").HasColumnType("date").IsRequired(false);
            builder.Property(x => x.ReadContent).HasColumnName(@"READ_CONTENT").HasColumnType("nvarchar(max)").IsRequired(false);
            builder.Property(x => x.RequestDate).HasColumnName(@"REQUEST_DATE").HasColumnType("date").IsRequired(false);
            builder.Property(x => x.ExpectedReceiptDate).HasColumnName(@"EXPECTED_RECEIPT_DATE").HasColumnType("date").IsRequired(false);
            builder.Property(x => x.ForwarderAgentId).HasColumnName(@"FORWARDER_AGENT_ID").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.ShipmentForwarderAgentMethodId).HasColumnName(@"SHIPMENT_FORWARDER_AGENT_METHOD_ID").HasColumnType("smallint").IsRequired(false);
            builder.Property(x => x.ImportNumber).HasColumnName(@"IMPORT_NUMBER").HasColumnType("varchar(20)").IsUnicode(false).HasMaxLength(20).IsRequired(false);
            builder.Property(x => x.EmbarkationPort).HasColumnName(@"EMBARKATION_PORT").HasColumnType("varchar(50)").IsUnicode(false).HasMaxLength(50).IsRequired(false);
            builder.Property(x => x.ProformaTotal).HasColumnName(@"PROFORMA_TOTAL").HasColumnType("decimal(18,4)").HasPrecision(18, 4).IsRequired(false);
            builder.Property(x => x.AdditionalCost).HasColumnName(@"ADDITIONAL_COST").HasColumnType("decimal(18,4)").HasPrecision(18, 4).IsRequired();
            builder.Property(x => x.TotalValue).HasColumnName(@"TOTAL_VALUE").HasColumnType("decimal(18,4)").HasPrecision(18, 4).IsRequired();
            builder.Property(x => x.DifferenceAccepted).HasColumnName(@"DIFFERENCE_ACCEPTED").HasColumnType("bit").IsRequired();
            builder.Property(x => x.Status).HasColumnName(@"STATUS").HasColumnType("char(1)").IsUnicode(false).IsFixedLength().HasMaxLength(1).IsRequired();
            builder.Property(x => x.PurchaseOrderId).HasColumnName(@"PURCHASE_ORDER_ID").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.AdjustsPurchaseOrderId).HasColumnName(@"ADJUSTS_PURCHASE_ORDER_ID").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.ModifiedPurchaseOrderId).HasColumnName(@"MODIFIED_PURCHASE_ORDER_ID").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.VersionNumber).HasColumnName(@"VERSION_NUMBER").HasColumnType("smallint").IsRequired();
            builder.Property(x => x.EmployeeId).HasColumnName(@"EMPLOYEE_ID").HasColumnType("int").IsRequired();
            builder.Property(x => x.CreationDate).HasColumnName(@"CREATION_DATE").HasColumnType("datetime").IsRequired();
            builder.Property(x => x.ClosedByEmployeeId).HasColumnName(@"CLOSED_BY_EMPLOYEE_ID").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.ClosingDate).HasColumnName(@"CLOSING_DATE").HasColumnType("datetime").IsRequired(false);
            builder.Property(x => x.ClosingReason).HasColumnName(@"CLOSING_REASON").HasColumnType("varchar(250)").IsUnicode(false).HasMaxLength(250).IsRequired(false);
            builder.HasOne(x => x.Provider).WithMany().HasForeignKey(x => x.ProviderId).HasConstraintName("FK_TEMPORARY_PURCHASE_ORDERS_PROVIDER");
            builder.HasOne(x => x.AdjustsPurchaseOrder).WithMany().HasForeignKey(x => x.AdjustsPurchaseOrderId).HasConstraintName("FK_TEMPORARY_PURCHASE_ORDERS_ADJUSTS");
            builder.HasOne(x => x.PurchaseOrder).WithMany().HasForeignKey(x => x.PurchaseOrderId).HasConstraintName("FK_TEMPORARY_PURCHASE_ORDERS_PURCHASE_ORDER");
        }
    }

    public class TemporaryPurchaseOrderVariationConfiguration : IEntityTypeConfiguration<TemporaryPurchaseOrderVariation>
    {
        public void Configure(EntityTypeBuilder<TemporaryPurchaseOrderVariation> builder)
        {
            builder.ToTable("TEMPORARY_PURCHASE_ORDER_VARIATIONS", "dbo");
            builder.HasKey(x => x.TemporaryPurchaseOrderVariationId).HasName("PK_TEMPORARY_PURCHASE_ORDER_VARIATIONS");
            builder.Property(x => x.TemporaryPurchaseOrderVariationId).HasColumnName(@"TEMPORARY_PURCHASE_ORDER_VARIATION_ID").HasColumnType("int").IsRequired().ValueGeneratedOnAdd().UseIdentityColumn();
            builder.Property(x => x.TemporaryPurchaseOrderId).HasColumnName(@"TEMPORARY_PURCHASE_ORDER_ID").HasColumnType("int").IsRequired();
            builder.Property(x => x.VariationType).HasColumnName(@"VARIATION_TYPE").HasColumnType("char(1)").IsUnicode(false).IsFixedLength().HasMaxLength(1).IsRequired();
            builder.Property(x => x.ReferenceId).HasColumnName(@"REFERENCE_ID").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.PreviousQuantity).HasColumnName(@"PREVIOUS_QUANTITY").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.NewQuantity).HasColumnName(@"NEW_QUANTITY").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.PreviousValue).HasColumnName(@"PREVIOUS_VALUE").HasColumnType("decimal(18,8)").HasPrecision(18, 8).IsRequired(false);
            builder.Property(x => x.NewValue).HasColumnName(@"NEW_VALUE").HasColumnType("decimal(18,8)").HasPrecision(18, 8).IsRequired(false);
            builder.HasOne<TemporaryPurchaseOrder>().WithMany(o => o.Variations).HasForeignKey(x => x.TemporaryPurchaseOrderId).HasConstraintName("FK_TEMPORARY_PURCHASE_ORDER_VARIATIONS_ORDER");
        }
    }

    public class TemporaryPurchaseOrderDetailConfiguration : IEntityTypeConfiguration<TemporaryPurchaseOrderDetail>
    {
        public void Configure(EntityTypeBuilder<TemporaryPurchaseOrderDetail> builder)
        {
            builder.ToTable("TEMPORARY_PURCHASE_ORDER_DETAILS", "dbo");
            builder.HasKey(x => x.TemporaryPurchaseOrderDetailId).HasName("PK_TEMPORARY_PURCHASE_ORDER_DETAILS");
            builder.Property(x => x.TemporaryPurchaseOrderDetailId).HasColumnName(@"TEMPORARY_PURCHASE_ORDER_DETAIL_ID").HasColumnType("int").IsRequired().ValueGeneratedOnAdd().UseIdentityColumn();
            builder.Property(x => x.TemporaryPurchaseOrderId).HasColumnName(@"TEMPORARY_PURCHASE_ORDER_ID").HasColumnType("int").IsRequired();
            builder.Property(x => x.LineNumber).HasColumnName(@"LINE_NUMBER").HasColumnType("smallint").IsRequired();
            builder.Property(x => x.SourceLines).HasColumnName(@"SOURCE_LINES").HasColumnType("varchar(100)").IsUnicode(false).HasMaxLength(100).IsRequired(false);
            builder.Property(x => x.SourceRows).HasColumnName(@"SOURCE_ROWS").HasColumnType("varchar(200)").IsUnicode(false).HasMaxLength(200).IsRequired(false);
            builder.Property(x => x.ReadCode).HasColumnName(@"READ_CODE").HasColumnType("varchar(50)").IsUnicode(false).HasMaxLength(50).IsRequired(false);
            builder.Property(x => x.ReadReference).HasColumnName(@"READ_REFERENCE").HasColumnType("varchar(100)").IsUnicode(false).HasMaxLength(100).IsRequired(false);
            builder.Property(x => x.ReadDescription).HasColumnName(@"READ_DESCRIPTION").HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired(false);
            builder.Property(x => x.ReadQuantity).HasColumnName(@"READ_QUANTITY").HasColumnType("decimal(18,4)").HasPrecision(18, 4).IsRequired(false);
            builder.Property(x => x.ReadUnitCost).HasColumnName(@"READ_UNIT_COST").HasColumnType("decimal(18,8)").HasPrecision(18, 8).IsRequired(false);
            builder.Property(x => x.ReadAmount).HasColumnName(@"READ_AMOUNT").HasColumnType("decimal(18,4)").HasPrecision(18, 4).IsRequired(false);
            builder.Property(x => x.ReferenceId).HasColumnName(@"REFERENCE_ID").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.WarehouseId).HasColumnName(@"WAREHOUSE_ID").HasColumnType("smallint").IsRequired(false);
            builder.Property(x => x.RequestedQuantity).HasColumnName(@"REQUESTED_QUANTITY").HasColumnType("int").IsRequired(false);
            builder.Property(x => x.UnitCost).HasColumnName(@"UNIT_COST").HasColumnType("decimal(18,8)").HasPrecision(18, 8).IsRequired(false);
            builder.Property(x => x.LineStatus).HasColumnName(@"LINE_STATUS").HasColumnType("char(1)").IsUnicode(false).IsFixedLength().HasMaxLength(1).IsRequired();
            builder.Property(x => x.StatusNote).HasColumnName(@"STATUS_NOTE").HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired(false);
            builder.Property(x => x.IsUserModified).HasColumnName(@"IS_USER_MODIFIED").HasColumnType("bit").IsRequired();
            builder.Property(x => x.IsAddedByUser).HasColumnName(@"IS_ADDED_BY_USER").HasColumnType("bit").IsRequired();
            builder.HasOne(x => x.TemporaryPurchaseOrder).WithMany(x => x.Details).HasForeignKey(x => x.TemporaryPurchaseOrderId).HasConstraintName("FK_TEMPORARY_PURCHASE_ORDER_DETAILS_ORDER");
            builder.HasOne(x => x.ItemReference).WithMany().HasForeignKey(x => x.ReferenceId).HasConstraintName("FK_TEMPORARY_PURCHASE_ORDER_DETAILS_REFERENCE");
        }
    }
}
