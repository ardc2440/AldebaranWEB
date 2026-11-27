/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - T19
   Rol "Modificación de órdenes de compra desde proforma": las OC creadas desde una proforma (OC temporal
   aprobada) solo las modifica un usuario con este rol (o Administrador). Las demás OC no cambian.
   La modificación sigue pidiendo motivo y dejando log (ModifiedPurchaseOrders) y Track.
   Re-ejecutable. Reversa: Reversa\09 - Reversa rol modificar OC desde proforma.sql
   ===================================================================================== */
SET NOCOUNT ON;
GO
INSERT INTO dbo.AspNetRoles (Id, ConcurrencyStamp, Name, NormalizedName)
SELECT CAST(NEWID() AS NVARCHAR(450)), CAST(NEWID() AS NVARCHAR(MAX)), r.Name, UPPER(r.Name)
  FROM (VALUES (N'Modificación de órdenes de compra desde proforma')) r(Name)
 WHERE NOT EXISTS (SELECT 1 FROM dbo.AspNetRoles x WHERE x.NormalizedName = UPPER(r.Name));
GO
SELECT Name FROM dbo.AspNetRoles WHERE NormalizedName = UPPER(N'Modificación de órdenes de compra desde proforma');
