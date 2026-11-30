using Aldebaran.Application.Services.Proformas;

namespace Aldebaran.Application.Services.Models.Proformas
{
    /// <summary>Variación para mostrar: tipo, referencia y valores anterior y nuevo.</summary>
    /// <param name="CanRemove">OC manual: la referencia no viene en la proforma y se conserva; el usuario puede retirarla de la OC.</param>
    /// <param name="CanKeep">OC manual: la referencia se retira porque el usuario lo decidió; puede volver a conservarla.</param>
    public sealed record ProformaVariationView(ProformaVariationType Type, string Label, string? ReferenceText, int? PreviousQuantity, int? NewQuantity, decimal? PreviousValue, decimal? NewValue,
                                               int? ReferenceId = null, bool CanRemove = false, bool CanKeep = false);

    /// <summary>Ajuste listo para aplicar con el flujo de modificación de OC: la OC tal como quedará y sus variaciones.</summary>
    public sealed class ProformaAdjustmentPlan
    {
        public PurchaseOrder PurchaseOrder { get; init; } = null!;
        public IReadOnlyList<ProformaVariation> Variations { get; init; } = Array.Empty<ProformaVariation>();
    }

    /// <summary>Versión cargada de la proforma de una OC (carga inicial o ajuste).</summary>
    public sealed record ProformaVersionView(int TemporaryPurchaseOrderId, short VersionNumber, bool IsAdjustment, string Status, string OriginalFileName, string FileName,
                                             DateTime CreationDate, DateTime? ClosingDate, string? ClosingReason, IReadOnlyList<ProformaVariationView> Variations)
    {
        public string StatusText => TemporaryPurchaseOrderStatusText.Label(Status);
    }
}
