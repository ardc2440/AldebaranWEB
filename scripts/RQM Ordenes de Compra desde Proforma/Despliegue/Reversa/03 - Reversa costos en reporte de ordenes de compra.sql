/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - Reversa T7
   Restaura SP_GET_PURCHASE_ORDER_REPORT desde RQM_OC_PROFORMA_OBJECT_BACKUP.
   Ejecutar ANTES de la reversa 01 (el SP actual usa UNIT_COST y TOTAL_VALUE).
   ===================================================================================== */
SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @definition NVARCHAR(MAX) = (SELECT DEFINITION FROM dbo.RQM_OC_PROFORMA_OBJECT_BACKUP WHERE OBJECT_NAME = 'SP_GET_PURCHASE_ORDER_REPORT');
IF @definition IS NULL
    THROW 50001, 'No existe respaldo de SP_GET_PURCHASE_ORDER_REPORT en RQM_OC_PROFORMA_OBJECT_BACKUP.', 1;

IF OBJECT_ID('dbo.SP_GET_PURCHASE_ORDER_REPORT') IS NOT NULL
    DROP PROCEDURE dbo.SP_GET_PURCHASE_ORDER_REPORT;
EXEC sp_executesql @definition;
GO
