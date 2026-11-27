/* =====================================================================================
   RQM Órdenes de Compra desde Proforma - Reversa T19
   Elimina el rol "Modificación de órdenes de compra desde proforma" y sus asignaciones.
   ===================================================================================== */
SET NOCOUNT ON;
GO
DELETE ur FROM dbo.AspNetUserRoles ur JOIN dbo.AspNetRoles r ON r.Id = ur.RoleId WHERE r.NormalizedName = UPPER(N'Modificación de órdenes de compra desde proforma');
DELETE FROM dbo.AspNetRoles WHERE NormalizedName = UPPER(N'Modificación de órdenes de compra desde proforma');
GO
