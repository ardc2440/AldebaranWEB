/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - Reversa T1
   Elimina UNIT_COST, TOTAL_VALUE y ADDITIONAL_COST con sus DEFAULT. Re-ejecutable.
   ADVERTENCIA: se pierden los costos registrados.
   ===================================================================================== */
SET NOCOUNT ON;
GO

IF COL_LENGTH('dbo.purchase_order_details', 'UNIT_COST') IS NOT NULL
BEGIN
    IF OBJECT_ID('dbo.DF_PURCHASE_ORDER_DETAILS_UNIT_COST', 'D') IS NOT NULL
        ALTER TABLE dbo.purchase_order_details DROP CONSTRAINT DF_PURCHASE_ORDER_DETAILS_UNIT_COST;
    ALTER TABLE dbo.purchase_order_details DROP COLUMN UNIT_COST;
END
GO

IF COL_LENGTH('dbo.purchase_orders', 'TOTAL_VALUE') IS NOT NULL
BEGIN
    IF OBJECT_ID('dbo.DF_PURCHASE_ORDERS_TOTAL_VALUE', 'D') IS NOT NULL
        ALTER TABLE dbo.purchase_orders DROP CONSTRAINT DF_PURCHASE_ORDERS_TOTAL_VALUE;
    ALTER TABLE dbo.purchase_orders DROP COLUMN TOTAL_VALUE;
END
GO

IF COL_LENGTH('dbo.purchase_orders', 'ADDITIONAL_COST') IS NOT NULL
BEGIN
    IF OBJECT_ID('dbo.DF_PURCHASE_ORDERS_ADDITIONAL_COST', 'D') IS NOT NULL
        ALTER TABLE dbo.purchase_orders DROP CONSTRAINT DF_PURCHASE_ORDERS_ADDITIONAL_COST;
    ALTER TABLE dbo.purchase_orders DROP COLUMN ADDITIONAL_COST;
END
GO
