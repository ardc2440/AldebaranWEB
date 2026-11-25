/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - Reversa T9
   ADVERTENCIA: elimina las OC temporales, su detalle y el diccionario de referencias con toda su
   información, los roles (y sus asignaciones) y los nombres del Track. Los archivos de la subcarpeta
   Proformas no se eliminan. Ejecutar después de la reversa 05.
   ===================================================================================== */
SET NOCOUNT ON;
GO
IF OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDER_DETAILS') IS NOT NULL DROP TABLE dbo.TEMPORARY_PURCHASE_ORDER_DETAILS;
IF OBJECT_ID('dbo.TEMPORARY_PURCHASE_ORDERS') IS NOT NULL DROP TABLE dbo.TEMPORARY_PURCHASE_ORDERS;
IF OBJECT_ID('dbo.PROFORMA_REFERENCE_DICTIONARY') IS NOT NULL DROP TABLE dbo.PROFORMA_REFERENCE_DICTIONARY;
GO
DELETE ur FROM dbo.AspNetUserRoles ur JOIN dbo.AspNetRoles r ON r.Id = ur.RoleId
 WHERE r.NormalizedName IN (UPPER(N'Cargar proformas'), UPPER(N'Aprobar órdenes de compra temporales'));
DELETE FROM dbo.AspNetRoles WHERE NormalizedName IN (UPPER(N'Cargar proformas'), UPPER(N'Aprobar órdenes de compra temporales'));
DELETE FROM dbo.LOG_TRACK_ENTITY_NAMES WHERE ENTITY_NAME IN ('TemporaryPurchaseOrder', 'TemporaryPurchaseOrderDetail', 'ProformaReferenceDictionary');
DELETE FROM dbo.LOG_TRACK_FIELD_NAMES WHERE ENTITY_NAME = '' AND FIELD_NAME IN ('OriginalFileName', 'ProformaDate', 'ProformaTotal', 'DifferenceAccepted', 'LineStatus', 'StatusNote', 'SourceTerm', 'ReferenceName', 'ClosingReason');
GO
