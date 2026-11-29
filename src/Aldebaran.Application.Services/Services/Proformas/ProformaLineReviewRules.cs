using Aldebaran.Application.Services.Models.Proformas;

namespace Aldebaran.Application.Services.Proformas
{
    /// <summary>Datos con que se recalcula una línea de la OC temporal cuando el usuario la revisa.</summary>
    public sealed record ProformaLineReviewInput(ProformaCatalogReference? Reference, bool ItemIsActive, int? Quantity, decimal? UnitCost, bool Excluded);

    /// <summary>
    /// Estado de una línea después de que el usuario la edita: X si la excluyó; B si la referencia o el artículo
    /// están inactivos o la referencia no está asociada al proveedor; R si falta la referencia, la cantidad (entera
    /// &gt; 0) o el costo (&gt; 0, máximo 8 decimales); I en otro caso.
    /// </summary>
    public static class ProformaLineReviewRules
    {
        public static (ProformaLineStatus Status, string? Note) Evaluate(ProformaLineReviewInput input)
        {
            if (input.Excluded)
                return (ProformaLineStatus.Excluded, "Excluida por el usuario: no pasa a la OC.");

            var line = new ProformaValidatedLine { Status = ProformaLineStatus.Identified };
            if (input.Reference == null)
                ProformaLineValidator.Set(line, ProformaLineStatus.ToReview, "Seleccione la referencia de Aldebaran.");
            else if (!input.ItemIsActive)
                ProformaLineValidator.Set(line, ProformaLineStatus.Blocked, "El artículo está inactivo.");
            else if (!input.Reference.IsActive)
                ProformaLineValidator.Set(line, ProformaLineStatus.Blocked, $"La referencia {input.Reference.ReferenceName} está inactiva.");
            else if (!input.Reference.IsProviderReference)
                ProformaLineValidator.Set(line, ProformaLineStatus.Blocked, $"La referencia {input.Reference.ReferenceName} no está asociada al proveedor: asociarla en el maestro o excluir la línea.");

            if (input.Quantity is not > 0)
                ProformaLineValidator.Set(line, ProformaLineStatus.ToReview, "La cantidad debe ser un número entero mayor que 0.");
            if (!PurchaseOrderCostRules.IsValidUnitCost(input.UnitCost))
                ProformaLineValidator.Set(line, ProformaLineStatus.ToReview, "El costo unitario debe ser mayor que 0.");
            else if (!PurchaseOrderCostRules.HasValidDecimals(input.UnitCost!.Value))
                ProformaLineValidator.Set(line, ProformaLineStatus.ToReview, $"El costo unitario admite máximo {PurchaseOrderCostRules.UnitCostDecimals} decimales.");
            return (line.Status, line.Note);
        }
    }
}
