using Aldebaran.DataAccess.Entities;
using Aldebaran.DataAccess.Core;
using Aldebaran.DataAccess.Core.Atributes;
using Aldebaran.DataAccess.Configuration;
using Aldebaran.DataAccess.Entities.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Newtonsoft.Json.Linq;
using System.Reflection;

namespace Aldebaran.DataAccess
{
    // ****************************************************************************************************
    // This is not a commercial licence, therefore only a few tables/views/stored procedures are generated.
    // ****************************************************************************************************
    public class AldebaranDbContext : DbContext
    {
        public Dictionary<string, bool> Events = new();
        private readonly IContextConfiguration _configuration;
        public AldebaranDbContext(DbContextOptions<AldebaranDbContext> options, IContextConfiguration contextConfiguration)
            : base(options)
        {
            _configuration = contextConfiguration ?? throw new ArgumentNullException(nameof(IContextConfiguration));
        }

        public DbSet<ActivityType> ActivityTypes { get; set; }
        public DbSet<ActivityTypesArea> ActivityTypesAreas { get; set; }
        public DbSet<Adjustment> Adjustments { get; set; }
        public DbSet<AdjustmentDetail> AdjustmentDetails { get; set; }
        public DbSet<AdjustmentReason> AdjustmentReasons { get; set; }
        public DbSet<AdjustmentType> AdjustmentTypes { get; set; }
        public DbSet<Alarm> Alarms { get; set; }
        public DbSet<AlarmMessage> AlarmMessages { get; set; }
        public DbSet<AlarmType> AlarmTypes { get; set; }
        public DbSet<Area> Areas { get; set; }
        public DbSet<CanceledCustomerOrder> CanceledCustomerOrders { get; set; }
        public DbSet<CanceledCustomerReservation> CanceledCustomerReservations { get; set; }
        public DbSet<CanceledOrderShipment> CanceledOrderShipments { get; set; }
        public DbSet<CanceledOrdersInProcess> CanceledOrdersInProcesses { get; set; }
        public DbSet<CanceledPurchaseOrder> CanceledPurchaseOrders { get; set; }
        public DbSet<CancellationReason> CancellationReasons { get; set; }
        public DbSet<City> Cities { get; set; }
        public DbSet<CloseCustomerOrderReason> CloseCustomerOrderReasons { get; set; }
        public DbSet<ClosedCustomerOrder> ClosedCustomerOrders { get; set; }
        public DbSet<Country> Countries { get; set; }
        public DbSet<Currency> Currencies { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<CustomerContact> CustomerContacts { get; set; }
        public DbSet<CustomerOrder> CustomerOrders { get; set; }
        public DbSet<CustomerOrderActivity> CustomerOrderActivities { get; set; }
        public DbSet<CustomerOrderActivityDetail> CustomerOrderActivityDetails { get; set; }
        public DbSet<CustomerOrderDetail> CustomerOrderDetails { get; set; }
        public DbSet<CustomerOrderInProcessDetail> CustomerOrderInProcessDetails { get; set; }
        public DbSet<CustomerOrderShipment> CustomerOrderShipments { get; set; }
        public DbSet<CustomerOrderShipmentDetail> CustomerOrderShipmentDetails { get; set; }
        public DbSet<CustomerOrdersInProcess> CustomerOrdersInProcesses { get; set; }
        public DbSet<CustomerReservation> CustomerReservations { get; set; }
        public DbSet<CustomerReservationDetail> CustomerReservationDetails { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<DocumentType> DocumentTypes { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<Forwarder> Forwarders { get; set; }
        public DbSet<CompetitorCompany> CompetitorCompanies { get; set; }
        public DbSet<SystemParameter> SystemParameters { get; set; }
        public DbSet<ProformaReferenceDictionary> ProformaReferenceDictionaries { get; set; }
        public DbSet<TemporaryPurchaseOrder> TemporaryPurchaseOrders { get; set; }
        public DbSet<TemporaryPurchaseOrderDetail> TemporaryPurchaseOrderDetails { get; set; }
        public DbSet<TemporaryPurchaseOrderVariation> TemporaryPurchaseOrderVariations { get; set; }
        public DbSet<CompetitorHomologation> CompetitorHomologations { get; set; }
        public DbSet<ForwarderAgent> ForwarderAgents { get; set; }
        public DbSet<IdentityType> IdentityTypes { get; set; }
        public DbSet<Item> Items { get; set; }
        public DbSet<ItemReference> ItemReferences { get; set; }
        public DbSet<ItemsArea> ItemsAreas { get; set; }
        public DbSet<Line> Lines { get; set; }
        public DbSet<MeasureUnit> MeasureUnits { get; set; }
        public DbSet<ModificationReason> ModificationReasons { get; set; }
        public DbSet<ModifiedCustomerOrder> ModifiedCustomerOrders { get; set; }
        public DbSet<ModifiedCustomerReservation> ModifiedCustomerReservations { get; set; }
        public DbSet<ModifiedOrderShipment> ModifiedOrderShipments { get; set; }
        public DbSet<ModifiedOrdersInProcess> ModifiedOrdersInProcesses { get; set; }
        public DbSet<ModifiedPurchaseOrder> ModifiedPurchaseOrders { get; set; }
        public DbSet<Packaging> Packagings { get; set; }
        public DbSet<ProcessSatellite> ProcessSatellites { get; set; }
        public DbSet<Provider> Providers { get; set; }
        public DbSet<ProviderReference> ProviderReferences { get; set; }
        public DbSet<PurchaseOrder> PurchaseOrders { get; set; }
        public DbSet<PurchaseOrderActivity> PurchaseOrderActivities { get; set; }
        public DbSet<PurchaseOrderDetail> PurchaseOrderDetails { get; set; }
        public DbSet<ReferencesWarehouse> ReferencesWarehouses { get; set; }
        public DbSet<ShipmentForwarderAgentMethod> ShipmentForwarderAgentMethods { get; set; }
        public DbSet<ShipmentMethod> ShipmentMethods { get; set; }
        public DbSet<ShippingMethod> ShippingMethods { get; set; }
        public DbSet<StatusDocumentType> StatusDocumentTypes { get; set; }
        public DbSet<UsersAlarmType> UsersAlarmTypes { get; set; }
        public DbSet<VisualizedAlarm> VisualizedAlarms { get; set; }
        public DbSet<Warehouse> Warehouses { get; set; }
        public DbSet<WarehouseTransfer> WarehouseTransfers { get; set; }
        public DbSet<WarehouseTransferDetail> WarehouseTransferDetails { get; set; }
        public DbSet<NotificationProviderSetting> NotificationProviderSettings { get; set; }
        public DbSet<NotificationTemplate> NotificationTemplates { get; set; }
        public DbSet<PurchaseOrderNotification> PurchaseOrderNotifications { get; set; }
        public DbSet<PurchaseOrderTransitAlarm> PurchaseOrderTransitAlarms { get; set; }
        public DbSet<VisualizedPurchaseOrderTransitAlarm> VisualizedPurchaseOrderTransitAlarms { get; set; }
        public DbSet<TransitOrderAlert> TransitOrderAlerts { get; set; }
        public DbSet<TransitOrderAlertDetail> TransitOrderAlertDetails { get; set; }
        public DbSet<TransitOrderAlertPurchaseOrder> TransitOrderAlertPurchaseOrders { get; set; }
        public DbSet<VisualizedTransitOrderAlert> VisualizedTransitOrderAlerts { get; set; }
        public DbSet<CustomerOrderNotification> CustomerOrderNotifications { get; set; }
        public DbSet<CustomerReservationNotification> CustomerReservationNotifications { get; set; }
        public virtual DbSet<Track> Tracks { get; set; }
        public DbSet<VisualizedMinimumQuantityAlarm> VisualizedMinimumQuantityAlarms { get; set; }
        public DbSet<VisualizedOutOfStockInventoryAlarm> VisualizedOutOfStockInventoryAlarms { get; set; }
        public DbSet<VisualizedMinimumLocalWarehouseQuantityAlarm> VisualizedMinimumLocalWarehouseQuantityAlarms { get; set; }
        public DbSet<CancellationRequest> CancellationRequests { get; set; }
        public DbSet<VisualizedLocalWarehouseAlarm> VisualizedLocalWarehouseAlarms { get; set; }
        public DbSet<LocalWarehouseAlarm> LocalWarehouseAlarms { get; set; }
        public DbSet<VisualizedAutomaticInProcess> VisualizedAutomaticInProcesses { get; set; }
        public DbSet<ConfirmedPurchaseOrder> ConfirmedPurchaseOrders { get; set; }
        public DbSet<AutomaticCustomerOrder> AutomaticCustomerOrders { get; set; }
        public DbSet<AutomaticCustomerOrderDetail> AutomaticCustomerOrderDetails { get; set; }
        public DbSet<AutomaticCustomerOrderInProcessModification> AutomaticCustomerOrderInProcessModifications { get; set; }
        public DbSet<VisualizedAutomaticCustomerOrderInProcessModification> VisualizedAutomaticCustomerOrderInProcessModifications { get; set; }
        public DbSet<InventoryAutomationConnection> InventoryAutomationConnections { get; set; }
        public DbSet<FtpWritingConnection> FtpWritingConnections { get; set; }
        public DbSet<AutomataNotificationRecipient> AutomataNotificationRecipients { get; set; }
        public DbSet<AutomataConnectivityErrorPattern> AutomataConnectivityErrorPatterns { get; set; }
        public DbSet<PurchaseOrderApprovalRange> PurchaseOrderApprovalRanges { get; set; }
        public DbSet<PurchaseOrderApprovalRangeLog> PurchaseOrderApprovalRangeLogs { get; set; }
        public DbSet <PurchaseOrderAdjustmentLog> PurchaseOrderAdjustmentLogs { get; set; }
        public DbSet<EmployeePreference> EmployeePreferences { get; set; }
        public DbSet<NotificationDefinition> NotificationDefinitions { get; set; }
        public DbSet<NotificationDefinitionRole> NotificationDefinitionRoles { get; set; }
        public DbSet<NotificationDefinitionRoleView> NotificationDefinitionRoleViews { get; set; }
        public DbSet<NotificationAccessToken> NotificationAccessTokens { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
        }

        public string Format(DateTime date, string format) => throw new NotSupportedException();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.HasDbFunction(typeof(AldebaranDbContext).GetMethod(nameof(Format), new[] { typeof(DateTime), typeof(string) })!)
                .HasName("DateTimeToStringFormated");
            modelBuilder.ApplyConfiguration(new ActivityTypeConfiguration());
            modelBuilder.ApplyConfiguration(new ActivityTypesAreaConfiguration());
            modelBuilder.ApplyConfiguration(new AdjustmentConfiguration());
            modelBuilder.ApplyConfiguration(new AdjustmentDetailConfiguration());
            modelBuilder.ApplyConfiguration(new AdjustmentReasonConfiguration());
            modelBuilder.ApplyConfiguration(new AdjustmentTypeConfiguration());
            modelBuilder.ApplyConfiguration(new AlarmConfiguration());
            modelBuilder.ApplyConfiguration(new AlarmMessageConfiguration());
            modelBuilder.ApplyConfiguration(new AlarmTypeConfiguration());
            modelBuilder.ApplyConfiguration(new AreaConfiguration());
            modelBuilder.ApplyConfiguration(new CanceledCustomerOrderConfiguration());
            modelBuilder.ApplyConfiguration(new CanceledCustomerReservationConfiguration());
            modelBuilder.ApplyConfiguration(new CanceledOrderShipmentConfiguration());
            modelBuilder.ApplyConfiguration(new CanceledOrdersInProcessConfiguration());
            modelBuilder.ApplyConfiguration(new CanceledPurchaseOrderConfiguration());
            modelBuilder.ApplyConfiguration(new CancellationReasonConfiguration());
            modelBuilder.ApplyConfiguration(new CityConfiguration());
            modelBuilder.ApplyConfiguration(new CloseCustomerOrderReasonConfiguration());
            modelBuilder.ApplyConfiguration(new ClosedCustomerOrderConfiguration());
            modelBuilder.ApplyConfiguration(new CountryConfiguration());
            modelBuilder.ApplyConfiguration(new CurrencyConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerContactConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerOrderConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerOrderActivityConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerOrderActivityDetailConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerOrderDetailConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerOrderInProcessDetailConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerOrderShipmentConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerOrderShipmentDetailConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerOrdersInProcessConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerReservationConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerReservationDetailConfiguration());
            modelBuilder.ApplyConfiguration(new DepartmentConfiguration());
            modelBuilder.ApplyConfiguration(new DocumentTypeConfiguration());
            modelBuilder.ApplyConfiguration(new EmployeeConfiguration());
            modelBuilder.ApplyConfiguration(new ForwarderConfiguration());
            modelBuilder.ApplyConfiguration(new CompetitorCompanyConfiguration());
            modelBuilder.ApplyConfiguration(new SystemParameterConfiguration());
            modelBuilder.ApplyConfiguration(new ProformaReferenceDictionaryConfiguration());
            modelBuilder.ApplyConfiguration(new TemporaryPurchaseOrderConfiguration());
            modelBuilder.ApplyConfiguration(new TemporaryPurchaseOrderDetailConfiguration());
            modelBuilder.ApplyConfiguration(new TemporaryPurchaseOrderVariationConfiguration());
            modelBuilder.ApplyConfiguration(new CompetitorHomologationConfiguration());
            modelBuilder.ApplyConfiguration(new ForwarderAgentConfiguration());
            modelBuilder.ApplyConfiguration(new IdentityTypeConfiguration());
            modelBuilder.ApplyConfiguration(new ItemConfiguration());
            modelBuilder.ApplyConfiguration(new ItemReferenceConfiguration());
            modelBuilder.ApplyConfiguration(new ItemsAreaConfiguration());
            modelBuilder.ApplyConfiguration(new LineConfiguration());
            modelBuilder.ApplyConfiguration(new MeasureUnitConfiguration());
            modelBuilder.ApplyConfiguration(new ModificationReasonConfiguration());
            modelBuilder.ApplyConfiguration(new ModifiedCustomerOrderConfiguration());
            modelBuilder.ApplyConfiguration(new ModifiedCustomerReservationConfiguration());
            modelBuilder.ApplyConfiguration(new ModifiedOrderShipmentConfiguration());
            modelBuilder.ApplyConfiguration(new ModifiedOrdersInProcessConfiguration());
            modelBuilder.ApplyConfiguration(new ModifiedPurchaseOrderConfiguration());
            modelBuilder.ApplyConfiguration(new PackagingConfiguration());
            modelBuilder.ApplyConfiguration(new ProcessSatelliteConfiguration());
            modelBuilder.ApplyConfiguration(new ProviderConfiguration());
            modelBuilder.ApplyConfiguration(new ProviderReferenceConfiguration());
            modelBuilder.ApplyConfiguration(new PurchaseOrderConfiguration());
            modelBuilder.ApplyConfiguration(new PurchaseOrderActivityConfiguration());
            modelBuilder.ApplyConfiguration(new PurchaseOrderDetailConfiguration());
            modelBuilder.ApplyConfiguration(new ReferencesWarehouseConfiguration());
            modelBuilder.ApplyConfiguration(new ShipmentForwarderAgentMethodConfiguration());
            modelBuilder.ApplyConfiguration(new ShipmentMethodConfiguration());
            modelBuilder.ApplyConfiguration(new ShippingMethodConfiguration());
            modelBuilder.ApplyConfiguration(new StatusDocumentTypeConfiguration());            
            modelBuilder.ApplyConfiguration(new FtpWritingConnectionConfiguration());
            modelBuilder.ApplyConfiguration(new InventoryAutomationConnectionConfiguration());            
            modelBuilder.ApplyConfiguration(new AutomataNotificationRecipientConfiguration());
            modelBuilder.ApplyConfiguration(new AutomataConnectivityErrorPatternConfiguration());            
            modelBuilder.ApplyConfiguration(new UsersAlarmTypeConfiguration());
            modelBuilder.ApplyConfiguration(new VisualizedAlarmConfiguration());
            modelBuilder.ApplyConfiguration(new WarehouseConfiguration());
            modelBuilder.ApplyConfiguration(new WarehouseTransferConfiguration());
            modelBuilder.ApplyConfiguration(new WarehouseTransferDetailConfiguration());
            modelBuilder.ApplyConfiguration(new NotificationProviderSettingConfiguration());
            modelBuilder.ApplyConfiguration(new NotificationTemplateConfiguration());
            modelBuilder.ApplyConfiguration(new PurchaseOrderNotificationConfiguration());
            modelBuilder.ApplyConfiguration(new PurchaseOrderTransitAlarmConfiguration());
            modelBuilder.ApplyConfiguration(new VisualizedPurchaseOrderTransitAlarmConfiguration());
            modelBuilder.ApplyConfiguration(new TransitOrderAlertConfiguration());
            modelBuilder.ApplyConfiguration(new TransitOrderAlertDetailConfiguration());
            modelBuilder.ApplyConfiguration(new TransitOrderAlertPurchaseOrderConfiguration());
            modelBuilder.ApplyConfiguration(new VisualizedTransitOrderAlertConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerOrderNotificationConfiguration());
            modelBuilder.ApplyConfiguration(new CustomerReservationNotificationConfiguration());
            modelBuilder.ApplyConfiguration(new VisualizedMinimumQuantityAlarmConfiguration());
            modelBuilder.ApplyConfiguration(new VisualizedMinimumLocalWarehouseQuantityAlarmConfiguration());
            modelBuilder.ApplyConfiguration(new VisualizedOutOfStockInventoryAlarmConfiguration());
            modelBuilder.ApplyConfiguration(new CancellationRequestConfiguration());
            modelBuilder.ApplyConfiguration(new LocalWarehouseAlarmConfiguration());
            modelBuilder.ApplyConfiguration(new VisualizedLocalWarehouseAlarmConfiguration());
            modelBuilder.ApplyConfiguration(new VisualizedAutomaticInProcessConfiguration());
            modelBuilder.ApplyConfiguration(new ConfirmedPurchaseOrderConfiguration());
            modelBuilder.ApplyConfiguration(new AutomaticCustomerOrderConfiguration());
            modelBuilder.ApplyConfiguration(new AutomaticCustomerOrderDetailConfiguration());
            modelBuilder.ApplyConfiguration(new VisualizedAutomaticCustomerOrderInProcessModificationConfiguration());
            modelBuilder.ApplyConfiguration(new AutomaticCustomerOrderInProcessModificationConfiguration());
            modelBuilder.ApplyConfiguration(new PurchaseOrderApprovalRangeConfiguration());
            modelBuilder.ApplyConfiguration(new PurchaseOrderApprovalRangeLogConfiguration());
            modelBuilder.ApplyConfiguration(new PurchaseOrderAdjustmentLogConfiguration());
            modelBuilder.ApplyConfiguration(new NotificationDefinitionConfiguration());
            modelBuilder.ApplyConfiguration(new NotificationDefinitionRoleConfiguration());
            modelBuilder.ApplyConfiguration(new EmployeePreferenceConfiguration());
            modelBuilder.ApplyConfiguration(new NotificationDefinitionRoleViewConfiguration());
            modelBuilder.ApplyConfiguration(new NotificationAccessTokenConfiguration());

            modelBuilder.Entity<InventoryAdjustmentReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<InProcessInventoryReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<InventoryReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<ItemReferencesReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<ItemReferenceInventory>(iar => { iar.HasNoKey(); });
            /* RQM Complemento Consulta de Logs: resultados de los SP de log de alarmas (solo lectura) */
            modelBuilder.Entity<AlarmLogType>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.Code).HasColumnName("CODE");
                e.Property(x => x.Name).HasColumnName("NAME");
            });
            modelBuilder.Entity<AlarmLogEntry>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.AlarmKey).HasColumnName("ALARM_KEY");
                e.Property(x => x.AlarmDate).HasColumnName("ALARM_DATE");
                e.Property(x => x.Document).HasColumnName("DOCUMENT");
                e.Property(x => x.Description).HasColumnName("DESCRIPTION");
                e.Property(x => x.VisualizationCount).HasColumnName("VISUALIZATION_COUNT");
                e.Property(x => x.TotalRows).HasColumnName("TOTAL_ROWS");
            });
            modelBuilder.Entity<AlarmLogVisualization>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.EmployeeName).HasColumnName("EMPLOYEE_NAME");
                e.Property(x => x.AreaName).HasColumnName("AREA_NAME");
                e.Property(x => x.VisualizedDate).HasColumnName("VISUALIZED_DATE");
            });
            modelBuilder.Entity<AlarmLogVisualizer>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.EmployeeId).HasColumnName("EMPLOYEE_ID");
                e.Property(x => x.EmployeeName).HasColumnName("EMPLOYEE_NAME");
            });
            modelBuilder.Entity<TrackEntityName>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.EntityName).HasColumnName("ENTITY_NAME");
                e.Property(x => x.DisplayName).HasColumnName("DISPLAY_NAME");
            });
            modelBuilder.Entity<TrackLogEntry>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.Id).HasColumnName("ID");
                e.Property(x => x.EntityName).HasColumnName("ENTITY_NAME");
                e.Property(x => x.EntityDisplayName).HasColumnName("ENTITY_DISPLAY_NAME");
                e.Property(x => x.EntityKey).HasColumnName("ENTITY_KEY");
                e.Property(x => x.RecordDescription).HasColumnName("RECORD_DESCRIPTION");
                e.Property(x => x.Action).HasColumnName("ACTION");
                e.Property(x => x.ModifiedDate).HasColumnName("MODIFIED_DATE");
                e.Property(x => x.ModifierName).HasColumnName("MODIFIER_NAME");
                e.Property(x => x.TotalRows).HasColumnName("TOTAL_ROWS");
            });
            modelBuilder.Entity<GeneralLogGroupEntry>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.GroupKey).HasColumnName("GROUP_KEY");
                e.Property(x => x.LogLevel).HasColumnName("LOG_LEVEL");
                e.Property(x => x.Source).HasColumnName("SOURCE");
                e.Property(x => x.MessageTemplate).HasColumnName("MESSAGE_TEMPLATE");
                e.Property(x => x.Occurrences).HasColumnName("OCCURRENCES");
                e.Property(x => x.FirstDate).HasColumnName("FIRST_DATE");
                e.Property(x => x.LastDate).HasColumnName("LAST_DATE");
                e.Property(x => x.LastId).HasColumnName("LAST_ID");
                e.Property(x => x.TotalRows).HasColumnName("TOTAL_ROWS");
            });
            modelBuilder.Entity<GeneralLogOccurrenceEntry>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.LogId).HasColumnName("LOG_ID");
                e.Property(x => x.EventDate).HasColumnName("EVENT_DATE");
                e.Property(x => x.LogLevel).HasColumnName("LOG_LEVEL");
                e.Property(x => x.Source).HasColumnName("SOURCE");
                e.Property(x => x.Message).HasColumnName("MESSAGE");
                e.Property(x => x.HasException).HasColumnName("HAS_EXCEPTION");
                e.Property(x => x.TotalRows).HasColumnName("TOTAL_ROWS");
            });
            modelBuilder.Entity<GeneralLogDetailEntry>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.LogId).HasColumnName("LOG_ID");
                e.Property(x => x.EventDate).HasColumnName("EVENT_DATE");
                e.Property(x => x.LogLevel).HasColumnName("LOG_LEVEL");
                e.Property(x => x.Source).HasColumnName("SOURCE");
                e.Property(x => x.Message).HasColumnName("MESSAGE");
                e.Property(x => x.MessageTemplate).HasColumnName("MESSAGE_TEMPLATE");
                e.Property(x => x.Exception).HasColumnName("EXCEPTION");
                e.Property(x => x.Properties).HasColumnName("PROPERTIES");
            });
            modelBuilder.Entity<GeneralLogSourceEntry>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.Source).HasColumnName("SOURCE");
            });
            modelBuilder.Entity<PurchaseOrderAdjustmentRequestEntry>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.RequestId).HasColumnName("REQUEST_ID");
                e.Property(x => x.RequestDate).HasColumnName("REQUEST_DATE");
                e.Property(x => x.PurchaseOrderId).HasColumnName("PURCHASE_ORDER_ID");
                e.Property(x => x.OrderNumber).HasColumnName("ORDER_NUMBER");
                e.Property(x => x.ProviderName).HasColumnName("PROVIDER_NAME");
                e.Property(x => x.RequestedBy).HasColumnName("REQUESTED_BY");
                e.Property(x => x.Result).HasColumnName("RESULT");
                e.Property(x => x.ResolutionDate).HasColumnName("RESOLUTION_DATE");
                e.Property(x => x.ResolvedBy).HasColumnName("RESOLVED_BY");
                e.Property(x => x.Reason).HasColumnName("REASON");
                e.Property(x => x.TotalRows).HasColumnName("TOTAL_ROWS");
            });
            modelBuilder.Entity<ApprovalRangeLogEntry>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.LogId).HasColumnName("LOG_ID");
                e.Property(x => x.EventDate).HasColumnName("EVENT_DATE");
                e.Property(x => x.PreviousQuantityFrom).HasColumnName("PREVIOUS_REQUESTED_QUANTITY_FROM");
                e.Property(x => x.PreviousQuantityTo).HasColumnName("PREVIOUS_REQUESTED_QUANTITY_TO");
                e.Property(x => x.PreviousPercent).HasColumnName("PREVIOUS_ALLOWED_DIFFERENCE_PERCENT").HasPrecision(18, 2);
                e.Property(x => x.PreviousIsActive).HasColumnName("PREVIOUS_IS_ACTIVE");
                e.Property(x => x.QuantityFrom).HasColumnName("REQUESTED_QUANTITY_FROM");
                e.Property(x => x.QuantityTo).HasColumnName("REQUESTED_QUANTITY_TO");
                e.Property(x => x.Percent).HasColumnName("ALLOWED_DIFFERENCE_PERCENT").HasPrecision(18, 2);
                e.Property(x => x.IsActive).HasColumnName("IS_ACTIVE");
                e.Property(x => x.ChangeReason).HasColumnName("CHANGE_REASON");
                e.Property(x => x.EmployeeName).HasColumnName("EMPLOYEE_NAME");
                e.Property(x => x.TotalRows).HasColumnName("TOTAL_ROWS");
            });
            modelBuilder.Entity<InternalReferenceConsecutiveEntry>(e => { e.HasNoKey(); });
            modelBuilder.Entity<InternalReferenceNonconformingEntry>(e => { e.HasNoKey(); });
            modelBuilder.Entity<OrderDocumentLogEntry>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.LogKey).HasColumnName("LOG_KEY");
                e.Property(x => x.EventDate).HasColumnName("EVENT_DATE");
                e.Property(x => x.DocumentId).HasColumnName("DOCUMENT_ID");
                e.Property(x => x.DocumentDate).HasColumnName("DOCUMENT_DATE");
                e.Property(x => x.CustomerOrderId).HasColumnName("CUSTOMER_ORDER_ID");
                e.Property(x => x.OrderNumber).HasColumnName("ORDER_NUMBER");
                e.Property(x => x.IsSpecialOrder).HasColumnName("IS_SPECIAL_ORDER");
                e.Property(x => x.CustomerName).HasColumnName("CUSTOMER_NAME");
                e.Property(x => x.Reason).HasColumnName("REASON");
                e.Property(x => x.EmployeeName).HasColumnName("EMPLOYEE_NAME");
                e.Property(x => x.TotalRows).HasColumnName("TOTAL_ROWS");
            });
            modelBuilder.Entity<TrackFieldName>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.FieldName).HasColumnName("FIELD_NAME");
                e.Property(x => x.DisplayName).HasColumnName("DISPLAY_NAME");
                e.Property(x => x.IsTechnical).HasColumnName("IS_TECHNICAL");
            });
            modelBuilder.Entity<TrackObjectType>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.ObjectType).HasColumnName("OBJECT_TYPE");
                e.Property(x => x.Name).HasColumnName("NAME");
                e.Property(x => x.Hint).HasColumnName("HINT");
            });
            modelBuilder.Entity<TrackObjectMatch>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.ObjectId).HasColumnName("OBJECT_ID");
                e.Property(x => x.Description).HasColumnName("DESCRIPTION");
            });
            modelBuilder.Entity<TrackObjectDescription>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.FieldName).HasColumnName("FIELD_NAME");
                e.Property(x => x.ObjectId).HasColumnName("OBJECT_ID");
                e.Property(x => x.Description).HasColumnName("DESCRIPTION");
            });
            modelBuilder.Entity<TrackLogDetail>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.Id).HasColumnName("ID");
                e.Property(x => x.Action).HasColumnName("ACTION");
                e.Property(x => x.DataLog).HasColumnName("DATA_LOG");
                e.Property(x => x.PreviousId).HasColumnName("PREVIOUS_ID");
                e.Property(x => x.PreviousDataLog).HasColumnName("PREVIOUS_DATA_LOG");
            });
            modelBuilder.Entity<InventoryAlarmLogEntry>(e =>
            {
                e.HasNoKey();
                e.Property(x => x.InventoryAlarmLogId).HasColumnName("INVENTORY_ALARM_LOG_ID");
                e.Property(x => x.EventDate).HasColumnName("EVENT_DATE");
                e.Property(x => x.AlarmTypeCode).HasColumnName("ALARM_TYPE_CODE");
                e.Property(x => x.AlarmTypeName).HasColumnName("ALARM_TYPE_NAME");
                e.Property(x => x.AlarmId).HasColumnName("ALARM_ID");
                e.Property(x => x.ReferenceId).HasColumnName("REFERENCE_ID");
                e.Property(x => x.ReferenceDescription).HasColumnName("REFERENCE_DESCRIPTION");
                e.Property(x => x.EventType).HasColumnName("EVENT_TYPE");
                e.Property(x => x.PreviousQuantity).HasColumnName("PREVIOUS_QUANTITY");
                e.Property(x => x.NewQuantity).HasColumnName("NEW_QUANTITY");
                e.Property(x => x.PreviousMinimumQuantity).HasColumnName("PREVIOUS_MINIMUM_QUANTITY");
                e.Property(x => x.NewMinimumQuantity).HasColumnName("NEW_MINIMUM_QUANTITY");
                e.Property(x => x.PreviousCreationDate).HasColumnName("PREVIOUS_CREATION_DATE");
                e.Property(x => x.NewCreationDate).HasColumnName("NEW_CREATION_DATE");
                e.Property(x => x.InactivationDate).HasColumnName("INACTIVATION_DATE");
                e.Property(x => x.VisualizationCount).HasColumnName("VISUALIZATION_COUNT");
                e.Property(x => x.VisualizationsRemoved).HasColumnName("VISUALIZATIONS_REMOVED");
                e.Property(x => x.Source).HasColumnName("SOURCE");
                e.Property(x => x.TotalRows).HasColumnName("TOTAL_ROWS");
            });
            modelBuilder.Entity<CustomerOrderReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<BackOrderReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<CustomerReservationReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<ProviderReferenceReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<ProviderReferenceOtherPurchase>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<CompetitorHomologationReport>(chr => { chr.HasNoKey(); chr.Property(p => p.CompetitorPrice).HasColumnType("decimal(18,2)"); });
            modelBuilder.Entity<ReferenceMovementReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<WarehouseStockReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<PurchaseOrderReport>(iar =>
            {
                iar.HasNoKey();
                iar.Property(x => x.UnitCost).HasPrecision(18, 8);
                iar.Property(x => x.TotalValue).HasPrecision(18, 4);
                iar.Property(x => x.AdditionalCost).HasPrecision(18, 4);
            });
            modelBuilder.Entity<CustomerOrderActivityReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<WarehouseTransferReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<FreezoneVsAvailableReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<CustomerSaleReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<CustomerOrderExport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<BackOrderExport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<AutomaticCustomerOrderAssigmentReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<AutomaticPendingCustomerOrderInProcessReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<MinimumWarehouseStockReport>(iar => { iar.HasNoKey(); });
            modelBuilder.Entity<EmployeeMail>().HasNoKey();

            modelBuilder.Entity<CustomerOrderAffectedByPurchaseOrderUpdate>(iar =>
            {
                iar.HasNoKey();
                iar.Property(x => x.CustomerOrderId).HasColumnName(@"CUSTOMERORDERID").HasColumnType("int").IsRequired().ValueGeneratedOnAdd().UseIdentityColumn();
                iar.Property(x => x.OrderNumber).HasColumnName(@"ORDERNUMBER").HasColumnType("VARCHAR(10)").IsRequired().IsUnicode(false).HasMaxLength(10);
                iar.Property(x => x.CustomerName).HasColumnName(@"CUSTOMERNAME").HasColumnType("VARCHAR(50)").IsRequired().IsUnicode(false).HasMaxLength(50);
                iar.Property(x => x.OrderDate).HasColumnName(@"ORDERDATE").HasColumnType("DATE").IsRequired();
                iar.Property(x => x.EstimatedDeliveryDate).HasColumnName(@"ESTIMATEDDELIVERYDATE").HasColumnType("DATE").IsRequired();
                iar.Property(x => x.Status).HasColumnName(@"STATUS_DOCUMENT_TYPE_NAME").HasColumnType("VARCHAR(30)").IsRequired().IsUnicode(false).HasMaxLength(30);
            });
            modelBuilder.Entity<NotificationWithError>(iar =>
            {
                iar.HasNoKey();
                iar.Property(x => x.EmailType).HasColumnName(@"EMAIL_TYPE").HasColumnType("SMALLINT").IsRequired();
                iar.Property(x => x.EmailId).HasColumnName(@"EMAIL_ID").HasColumnType("INT").IsRequired();
                iar.Property(x => x.Description).HasColumnName(@"DESCRIPTION").HasColumnType("VARCHAR(MAX)").IsRequired();
                iar.Property(x => x.CustomerName).HasColumnName(@"CUSTOMER_NAME").HasColumnType("VARCHAR(50)").IsRequired().IsUnicode(false).HasMaxLength(50);
                iar.Property(x => x.Reason).HasColumnName(@"REASON").HasColumnType("VARCHAR(100)").IsUnicode(false).HasMaxLength(100);
                iar.Property(x => x.NotifiedMailList).HasColumnName(@"NOTIFIED_MAIL_LIST").HasColumnType("VARCHAR(MAX)").IsRequired();
                iar.Property(x => x.NotificationDate).HasColumnName(@"NOTIFICATION_DATE").HasColumnType("DATETIME").IsRequired();
                iar.Property(x => x.NotificationSendingErrorMessage).HasColumnName(@"NOTIFICATION_SENDING_ERROR_MESSAGE").HasColumnType("VARCHAR(MAX)").IsUnicode(false);
            });
            modelBuilder.Entity<MinimumQuantityArticle>(iar =>
            {
                iar.HasNoKey();
                iar.Property(x => x.IsBombPrice).HasColumnName(@"IsBombPrice").HasColumnType("BIT").IsRequired();
                iar.Property(x => x.AlarmId).HasColumnName(@"AlarmId").HasColumnType("INT").IsRequired();
                iar.Property(x => x.ReferenceId).HasColumnName(@"ReferenceId").HasColumnType("INT").IsRequired();
                iar.Property(x => x.ArticleName).HasColumnName(@"ArticleName").HasColumnType("VARCHAR(150)").IsUnicode(false).HasMaxLength(150).IsRequired();
                iar.Property(x => x.InTransitQuantity).HasColumnName(@"InTransitQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.AvailableQuantity).HasColumnName(@"AvailableQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.OrderedQuantity).HasColumnName(@"OrderedQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.ReservedQuantity).HasColumnName(@"ReservedQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.MinimumQuantity).HasColumnName(@"MinimumQuantity").HasColumnType("INT").IsRequired();
            });
            modelBuilder.Entity<MinimumLocalWarehouseQuantityArticle>(iar =>
            {
                iar.HasNoKey();
                iar.Property(x => x.AlarmId).HasColumnName(@"AlarmId").HasColumnType("INT").IsRequired();
                iar.Property(x => x.ReferenceId).HasColumnName(@"ReferenceId").HasColumnType("INT").IsRequired();
                iar.Property(x => x.ArticleName).HasColumnName(@"ArticleName").HasColumnType("VARCHAR(150)").IsUnicode(false).HasMaxLength(150).IsRequired();
                iar.Property(x => x.InTransitQuantity).HasColumnName(@"InTransitQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.AvailableQuantity).HasColumnName(@"AvailableQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.OrderedQuantity).HasColumnName(@"OrderedQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.ReservedQuantity).HasColumnName(@"ReservedQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.MinimumQuantity).HasColumnName(@"MinimumQuantity").HasColumnType("INT").IsRequired();
            });
            modelBuilder.Entity<OutOfStockArticle>(iar =>
            {
                iar.HasNoKey();
                iar.Property(x => x.AlarmId).HasColumnName(@"AlarmId").HasColumnType("INT").IsRequired();
                iar.Property(x => x.ReferenceId).HasColumnName(@"ReferenceId").HasColumnType("INT").IsRequired();
                iar.Property(x => x.ArticleName).HasColumnName(@"ArticleName").HasColumnType("VARCHAR(150)").IsUnicode(false).HasMaxLength(150).IsRequired();
                iar.Property(x => x.InTransitQuantity).HasColumnName(@"InTransitQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.AvailableQuantity).HasColumnName(@"AvailableQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.OrderedQuantity).HasColumnName(@"OrderedQuantity").HasColumnType("INT").IsRequired();
                iar.Property(x => x.ReservedQuantity).HasColumnName(@"ReservedQuantity").HasColumnType("INT").IsRequired();
            });
            modelBuilder.Entity<PurchaseOrderVariation>(iar =>
            {
                iar.HasNoKey();
                iar.Property(x => x.IsValid).HasColumnName(@"IS_VALID_VARIATION").HasColumnType("BIT").IsRequired();
                iar.Property(x => x.Average).HasColumnName(@"AVERAGE").HasColumnType("INT").IsRequired();
                iar.Property(x => x.MinimumRange).HasColumnName(@"MINIMUM_RANGE").HasColumnType("INT").IsRequired();
                iar.Property(x => x.MaximumRange).HasColumnName(@"MAXIMUM_RANGE").HasColumnType("INT").IsRequired();
            });

            modelBuilder.Entity<CancellationRequestModel>(iar =>
            {
                iar.HasNoKey();
                iar.Property(x => x.CancellationRequestId).HasColumnName(@"CANCELLATION_REQUEST_ID").HasColumnType("int").IsRequired();
                iar.Property(x => x.DocumentTypeName).HasColumnName(@"DOCUMENT_TYPE_NAME").HasColumnType("VARCHAR(30)").IsRequired();
                iar.Property(x => x.DocumentNumber).HasColumnName(@"DOCUMENT_NUMBER").HasColumnType("int").IsRequired();
                iar.Property(x => x.RequestBy).HasColumnName(@"REQUEST_BY").HasColumnType("VARCHAR(100)").IsRequired();
                iar.Property(x => x.ResponseBy).HasColumnName(@"RESPONSE_BY").HasColumnType("VARCHAR(100)");
                iar.Property(x => x.StatusDocumentTypeName).HasColumnName(@"STATUS_DOCUMENT_TYPE_NAME").HasColumnType("VARCHAR(30)").IsRequired();
                iar.Property(x => x.RequestDate).HasColumnName(@"REQUEST_DATE").HasColumnType("DATETIME").IsRequired();
                iar.Property(x => x.ResponseDate).HasColumnName(@"RESPONSE_DATE").HasColumnType("DATETIME");
                iar.Property(x => x.ResponseReason).HasColumnName(@"RESPONSE_REASON").HasColumnType("VARCHAR(250)");
                iar.Property(x => x.OrderNumber).HasColumnName(@"ORDER_NUMBER").HasColumnType("VARCHAR(30)").IsRequired();
                iar.Property(x => x.ThirdPart).HasColumnName(@"THIRD_PART").HasColumnType("VARCHAR(50)").IsRequired();
                iar.Property(x => x.IdentityNumber).HasColumnName(@"IDENTITY_NUMBER").HasColumnType("VARCHAR(30)").IsRequired();
                iar.Property(x => x.DocumentTypeCode).HasColumnName(@"DOCUMENT_TYPE_CODE").HasColumnType("CHAR(1)").IsRequired();
            });

            modelBuilder.ApplyConfiguration(new TrackConfiguration());
        }

        public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            UpdateSequenceProperties();
            if (_configuration.TrackEnabled)
                return await TrackEntities(DateTime.Now, ct);
            return await base.SaveChangesAsync(ct);
        }

        private void UpdateSequenceProperties()
        {
            var dbContext = this;
            var entities = ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added)
                .Select(e => e.Entity);

            foreach (var entity in entities)
            {
                var properties = entity.GetType().GetProperties()
                    .Where(p => p.GetCustomAttribute<SequenceAttribute>() != null);

                foreach (var property in properties)
                {
                    var sequenceAttribute = property.GetCustomAttribute<SequenceAttribute>();
                    var currentValue = property.GetValue(entity) as string;
                    var entityType = Model.FindEntityType(entity.GetType());
                    var setMethod = dbContext.GetType().GetMethod("Set", 1, Type.EmptyTypes);

                    if (entityType == null) continue;
                    if (sequenceAttribute == null) continue;
                    if (!string.IsNullOrEmpty(currentValue)) continue;
                    if (setMethod == null) continue;

                    var genericMethods = setMethod.MakeGenericMethod(entityType.ClrType);
                    var dbset = genericMethods.Invoke(dbContext, null);
                    if (dbset == null) continue;

                    var totalRecords = ((IQueryable<Object>)dbset).Count();
                    var newValue = (totalRecords + 1).ToString().PadLeft(sequenceAttribute.Length, '0');

                    property.SetValue(entity, newValue);
                }
            }
        }

        /// <summary>
        /// Metodo que identifica las modificaciones sobre las tablas afectadas
        /// </summary>
        /// <param name="now">Fecha para registrar la modificacion</param>
        ///

        private bool AreEntriesEqual(EntityEntry entry1, EntityEntry entry2)
        {
            if (entry1.GetType() != entry2.GetType()) return false;
            var entry1EntityKeyJson = GetJsonKeys(entry1);
            var entry2EntityKeyJson = GetJsonKeys(entry2);

            var jToken1 = JToken.Parse(entry1EntityKeyJson);
            var jToken2 = JToken.Parse(entry2EntityKeyJson);

            var equals = JToken.DeepEquals(jToken1, jToken2);
            Console.WriteLine($"E1: {entry1EntityKeyJson} E2: {entry2EntityKeyJson} AreEquals: {equals}");
            return equals;
        }

        private string GetJsonKeys(EntityEntry entry)
        {
            var entity1 = entry.Entity;
            var entry1EntityType = Model.FindEntityType(entity1.GetType())!;
            var entry1PrimaryKey = entry1EntityType.FindPrimaryKey()!;
            var entry1KeyValues = entry1PrimaryKey.Properties.OrderBy(o => o.Name).ToDictionary(p => p.Name, p => entry.Property(p.Name).CurrentValue?.ToString());
            var entry1EntityKeyJson = System.Text.Json.JsonSerializer.Serialize(entry1KeyValues);
            return entry1EntityKeyJson;
        }
        private async Task<int> TrackEntities(DateTime now, CancellationToken ct = default)
        {
            var trackeableEntities = ChangeTracker.Entries()
                .Where(e => e.Entity is ITrackeable && (e.State == EntityState.Added || e.State == EntityState.Deleted || e.State == EntityState.Modified))
                .Select(e => new ChangeTrackerEntity { Entry = e, State = e.State }).ToList();

            foreach (var item in trackeableEntities)
                item.MaskedOriginalValues = await TrackValueMasker.CaptureOriginalValuesAsync(item.Entry, ct);

            var result = await base.SaveChangesAsync(ct);

            var afterSaveTrackeableEntities = ChangeTracker.Entries()
                .Where(e => e.Entity is ITrackeable)
                .Select(e => new ChangeTrackerEntity { Entry = e, State = EntityState.Modified }).ToList();

            var trackeableTriggerEntities = afterSaveTrackeableEntities.Where(w => !trackeableEntities.Any(y => AreEntriesEqual(y.Entry, w.Entry))).ToList();
            var allTrackeableEntities = trackeableEntities.Union(trackeableTriggerEntities);

            if (allTrackeableEntities.Any())
            {
                var tracks = new List<Track>();
                foreach (var item in allTrackeableEntities)
                {
                    var entry = item.Entry;
                    var entity = entry.Entity;
                    var entityType = Model.FindEntityType(entity.GetType());
                    if (entityType == null)
                        continue;

                    var primaryKey = entityType.FindPrimaryKey();
                    if (primaryKey == null)
                        continue;

                    // Construir el JSON de la llave primaria
                    var keyValues = primaryKey.Properties.ToDictionary(
                        p => p.Name,
                        p => entry.Property(p.Name).CurrentValue?.ToString()
                    );
                    var entityKeyJson = System.Text.Json.JsonSerializer.Serialize(keyValues);
                    var entityProperties = entityType.GetProperties().ToList();

                    var logValues = new Dictionary<string, string?>();
                    foreach (var prop in entityProperties)
                        logValues[prop.Name] = GetTrackValue(item, prop);
                    var logJson = System.Text.Json.JsonSerializer.Serialize(logValues);
                    Track track = new()
                    {
                        EntityName = entity.GetType().Name,
                        EntityKey = entityKeyJson,
                        Action = item.State.ToString(),
                        ModifiedDate = now,
                        DataLog = logJson,
                        ModifierName = _configuration.TrackUser
                    };
                    tracks.Add(track);
                }
                Tracks.AddRange(tracks);
                return await base.SaveChangesAsync(ct);
            }
            return result;
        }

        /// <summary>
        /// Valor de una propiedad para el Track; si la propiedad es [TrackMasked] se ofusca.
        /// </summary>
        private static string? GetTrackValue(ChangeTrackerEntity item, IProperty prop)
        {
            var propertyEntry = item.Entry.Property(prop.Name);
            var value = item.State == EntityState.Deleted || item.State == EntityState.Added
                ? propertyEntry.OriginalValue?.ToString()
                : propertyEntry.CurrentValue?.ToString();

            var mask = TrackValueMasker.GetMask(prop);
            if (mask == null)
                return value;

            var wasModified = item.MaskedOriginalValues.TryGetValue(prop.Name, out var originalValue);
            return TrackValueMasker.Mask(mask, value, originalValue, wasModified);
        }
    }
}

public class ChangeTrackerEntity
{
    public EntityEntry Entry { get; set; } = null!;
    public EntityState State { get; set; }
    /// <summary>Valores originales (solo en memoria) de propiedades [TrackMasked] modificadas.</summary>
    public IReadOnlyDictionary<string, string?> MaskedOriginalValues { get; set; } = new Dictionary<string, string?>();
}