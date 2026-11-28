using Aldebaran.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aldebaran.DataAccess.Configuration
{
    public class TransitOrderAlertConfiguration : IEntityTypeConfiguration<TransitOrderAlert>
    {
        public void Configure(EntityTypeBuilder<TransitOrderAlert> builder)
        {
            builder.ToTable("TRANSIT_ORDER_ALERTS", "dbo");
            builder.HasKey(x => x.TransitOrderAlertId).HasName("PK_TRANSIT_ORDER_ALERTS");
            builder.Property(x => x.TransitOrderAlertId).HasColumnName("TRANSIT_ORDER_ALERT_ID").ValueGeneratedOnAdd().UseIdentityColumn();
            builder.Property(x => x.CustomerOrderId).HasColumnName("CUSTOMER_ORDER_ID");
            builder.Property(x => x.AnnulmentType).HasColumnName("ANNULMENT_TYPE").HasColumnType("char(1)").IsRequired();
            builder.Property(x => x.AlertDate).HasColumnName("ALERT_DATE").HasColumnType("datetime");
            builder.Property(x => x.EmployeeId).HasColumnName("EMPLOYEE_ID");
            builder.Property(x => x.EmailSentDate).HasColumnName("EMAIL_SENT_DATE").HasColumnType("datetime");
            builder.HasOne(x => x.CustomerOrder).WithMany().HasForeignKey(x => x.CustomerOrderId).OnDelete(DeleteBehavior.ClientSetNull);
            builder.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.ClientSetNull);
        }
    }

    public class TransitOrderAlertDetailConfiguration : IEntityTypeConfiguration<TransitOrderAlertDetail>
    {
        public void Configure(EntityTypeBuilder<TransitOrderAlertDetail> builder)
        {
            builder.ToTable("TRANSIT_ORDER_ALERT_DETAILS", "dbo");
            builder.HasKey(x => x.TransitOrderAlertDetailId).HasName("PK_TRANSIT_ORDER_ALERT_DETAILS");
            builder.Property(x => x.TransitOrderAlertDetailId).HasColumnName("TRANSIT_ORDER_ALERT_DETAIL_ID").ValueGeneratedOnAdd().UseIdentityColumn();
            builder.Property(x => x.TransitOrderAlertId).HasColumnName("TRANSIT_ORDER_ALERT_ID");
            builder.Property(x => x.ReferenceId).HasColumnName("REFERENCE_ID");
            builder.Property(x => x.ReleasedQuantity).HasColumnName("RELEASED_QUANTITY");
            builder.Property(x => x.ResultingAvailable).HasColumnName("RESULTING_AVAILABLE");
            builder.HasOne(x => x.TransitOrderAlert).WithMany(x => x.Details).HasForeignKey(x => x.TransitOrderAlertId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(x => x.ItemReference).WithMany().HasForeignKey(x => x.ReferenceId).OnDelete(DeleteBehavior.ClientSetNull);
        }
    }

    public class TransitOrderAlertPurchaseOrderConfiguration : IEntityTypeConfiguration<TransitOrderAlertPurchaseOrder>
    {
        public void Configure(EntityTypeBuilder<TransitOrderAlertPurchaseOrder> builder)
        {
            builder.ToTable("TRANSIT_ORDER_ALERT_PURCHASE_ORDERS", "dbo");
            builder.HasKey(x => x.TransitOrderAlertPurchaseOrderId).HasName("PK_TRANSIT_ORDER_ALERT_PURCHASE_ORDERS");
            builder.Property(x => x.TransitOrderAlertPurchaseOrderId).HasColumnName("TRANSIT_ORDER_ALERT_PURCHASE_ORDER_ID").ValueGeneratedOnAdd().UseIdentityColumn();
            builder.Property(x => x.TransitOrderAlertDetailId).HasColumnName("TRANSIT_ORDER_ALERT_DETAIL_ID");
            builder.Property(x => x.PurchaseOrderId).HasColumnName("PURCHASE_ORDER_ID");
            builder.Property(x => x.RequestDate).HasColumnName("REQUEST_DATE").HasColumnType("date");
            builder.Property(x => x.ExpectedReceiptDate).HasColumnName("EXPECTED_RECEIPT_DATE").HasColumnType("date");
            builder.Property(x => x.TransitQuantity).HasColumnName("TRANSIT_QUANTITY");
            builder.HasOne(x => x.TransitOrderAlertDetail).WithMany(x => x.PurchaseOrders).HasForeignKey(x => x.TransitOrderAlertDetailId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(x => x.PurchaseOrder).WithMany().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.ClientSetNull);
        }
    }

    public class VisualizedTransitOrderAlertConfiguration : IEntityTypeConfiguration<VisualizedTransitOrderAlert>
    {
        public void Configure(EntityTypeBuilder<VisualizedTransitOrderAlert> builder)
        {
            builder.ToTable("VISUALIZED_TRANSIT_ORDER_ALERTS", "dbo");
            builder.HasKey(x => new { x.TransitOrderAlertId, x.EmployeeId }).HasName("PK_VISUALIZED_TRANSIT_ORDER_ALERTS");
            builder.Property(x => x.TransitOrderAlertId).HasColumnName("TRANSIT_ORDER_ALERT_ID").ValueGeneratedNever();
            builder.Property(x => x.EmployeeId).HasColumnName("EMPLOYEE_ID").ValueGeneratedNever();
            builder.Property(x => x.VisualizedDate).HasColumnName("VISUALIZED_DATE").HasColumnType("datetime");
            builder.HasOne(x => x.TransitOrderAlert).WithMany(x => x.Visualizations).HasForeignKey(x => x.TransitOrderAlertId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.ClientSetNull);
        }
    }
}
