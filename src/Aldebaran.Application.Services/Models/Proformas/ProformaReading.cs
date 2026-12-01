namespace Aldebaran.Application.Services.Models.Proformas
{
    /// <summary>Resultado de interpretar una proforma, antes de validarla contra Aldebaran.</summary>
    public sealed class ProformaReading
    {
        public int? ProviderId { get; set; }
        /// <summary>Proveedor y número leídos del documento cuando el usuario los ingresó antes de cargar (ProviderId/ProformaNumber son los ingresados).</summary>
        public int? ReadProviderId { get; set; }
        public string? ReadProformaNumber { get; set; }
        public bool HasEnteredHeader { get; set; }
        public string? ProformaNumber { get; set; }
        public DateTime? ProformaDate { get; set; }
        /// <summary>Total de la proforma (fila TOTAL) para comparar con el total de la orden.</summary>
        public decimal? ProformaTotal { get; set; }
        public List<ProformaReadLine> Lines { get; } = new();
        /// <summary>Filas del documento tal como se leyeron (para la vista "Como se leyó" de la revisión).</summary>
        public IReadOnlyList<IReadOnlyList<string>> Rows { get; set; } = Array.Empty<IReadOnlyList<string>>();
        /// <summary>Forma en que se leyó el documento (Excel, Word, PDF, PDF escaneado (OCR), Imagen (OCR)).</summary>
        public string Source { get; set; } = string.Empty;
        /// <summary>Se leyó por OCR (imagen o PDF escaneado): la lectura puede traer errores y conviene revisarla con el documento.</summary>
        public bool IsOcr => Source.Contains("OCR", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Línea leída de la proforma.</summary>
    public sealed class ProformaReadLine
    {
        public int LineNumber { get; set; }
        /// <summary>Código de artículo de PROMOS (null si la línea no lo trae: empaques, cargos).</summary>
        public string? Code { get; set; }
        /// <summary>Texto donde se busca la referencia (color, material o variante).</summary>
        public string ReferenceText { get; set; } = string.Empty;
        /// <summary>Texto completo de la fila, para mostrarlo en la revisión.</summary>
        public string Description { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitCost { get; set; }
        public decimal Amount { get; set; }
        /// <summary>El valor no se leyó de la proforma (p. ej. OCR) y se calculó como cantidad × costo.</summary>
        public bool AmountCalculated { get; set; }
        /// <summary>Filas del documento (base 1) de donde salió la línea.</summary>
        public List<int> SourceRows { get; } = new();
        /// <summary>Observación de la lectura (por ejemplo, línea separada de una celda con varios colores).</summary>
        public string? Note { get; set; }
    }

    /// <summary>Proveedor candidato para reconocerlo por su nombre en la proforma.</summary>
    public sealed record ProformaProvider(int ProviderId, string ProviderName);
}
