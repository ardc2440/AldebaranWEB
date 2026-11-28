using Aldebaran.DataAccess.Core.Triggers.Orders;

namespace Aldebaran.Application.Services.TransitOrderAlerts
{
    public static class TransitOrderAlertTexts
    {
        public static string AnnulmentType(string code) => code switch
        {
            TransitOrderAlertRules.Cancellation => "Cancelación",
            TransitOrderAlertRules.Closure => "Cierre con pendiente",
            TransitOrderAlertRules.Decrease => "Disminución",
            _ => code
        };

        public static string Reference(string? internalReference, string? itemName, string? referenceName) =>
            $"[{internalReference}] {itemName} - {referenceName}";
    }
}
