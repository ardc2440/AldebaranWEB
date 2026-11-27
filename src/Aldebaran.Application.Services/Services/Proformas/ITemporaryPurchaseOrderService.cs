using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Consulta de las OC temporales creadas desde proformas.</summary>
    public interface ITemporaryPurchaseOrderService
    {
        Task<IReadOnlyList<TemporaryPurchaseOrderSummary>> SearchAsync(TemporaryPurchaseOrderFilter filter, CancellationToken ct = default);

        /// <summary>
        /// Una OC creada desde una proforma solo la modifica quien tiene el perfil especial (<see cref="ProformaRoles.ModifyFromProforma"/>
        /// o Administrador); las demás OC siguen con sus permisos actuales. El motivo y el log los exige la modificación de OC.
        /// </summary>
        Task<bool> CanModifyPurchaseOrderAsync(int purchaseOrderId, bool hasSpecialProfile, CancellationToken ct = default);
    }

    /// <summary>Roles de la funcionalidad de proformas.</summary>
    public static class ProformaRoles
    {
        public const string Load = "Cargar proformas";
        public const string Approve = "Aprobar órdenes de compra temporales";
        public const string ModifyFromProforma = "Modificación de órdenes de compra desde proforma";
        public const string NotAllowedMessage = "Esta orden de compra se creó desde una proforma: solo la puede modificar un usuario con el perfil \"" + ModifyFromProforma + "\".";
    }
}
