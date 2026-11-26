/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - T1
   Costos en la orden de compra
   -------------------------------------------------------------------------------------
   - purchase_order_details.UNIT_COST      : costo unitario de la referencia, guardado con 8 decimales
                                             (se muestra redondeado a 4; cálculos con el valor completo).
   - purchase_orders.TOTAL_VALUE           : Σ (UNIT_COST × REQUESTED_QUANTITY). Lo calcula la aplicación.
   - purchase_orders.ADDITIONAL_COST       : costos adicionales de la proforma (se usa en la etapa de proformas).
   Las tres columnas son NOT NULL con DEFAULT 0: las órdenes existentes quedan en 0.
   Script re-ejecutable. Reversa: Reversa\01 - Reversa costos en ordenes de compra.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO

IF COL_LENGTH('dbo.purchase_order_details', 'UNIT_COST') IS NULL
    ALTER TABLE dbo.purchase_order_details ADD UNIT_COST DECIMAL(18,8) NOT NULL
        CONSTRAINT DF_PURCHASE_ORDER_DETAILS_UNIT_COST DEFAULT (0);
GO

-- Ambientes con la versión anterior del script (4 decimales): se amplía sin pérdida de datos.
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.purchase_order_details') AND name = 'UNIT_COST' AND scale < 8)
    ALTER TABLE dbo.purchase_order_details ALTER COLUMN UNIT_COST DECIMAL(18,8) NOT NULL;
GO

IF COL_LENGTH('dbo.purchase_orders', 'TOTAL_VALUE') IS NULL
    ALTER TABLE dbo.purchase_orders ADD TOTAL_VALUE DECIMAL(18,4) NOT NULL
        CONSTRAINT DF_PURCHASE_ORDERS_TOTAL_VALUE DEFAULT (0);
GO

IF COL_LENGTH('dbo.purchase_orders', 'ADDITIONAL_COST') IS NULL
    ALTER TABLE dbo.purchase_orders ADD ADDITIONAL_COST DECIMAL(18,4) NOT NULL
        CONSTRAINT DF_PURCHASE_ORDERS_ADDITIONAL_COST DEFAULT (0);
GO
