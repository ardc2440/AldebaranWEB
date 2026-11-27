using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>T13: validación de las líneas contra Aldebaran, consolidación y alertas del encabezado.</summary>
    public class ProformaValidationTests
    {
        private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Dictionary = ProformaValidationService.BuildDictionary(new[]
        {
            ("blue", "Azul"), ("green", "Verde"), ("gray", "Gris"), ("grey", "Gris"), ("light gray", "Gris claro"),
            ("silver", "Plateado"), ("red", "Rojo"), ("white", "Blanco"), ("white", "Blanca")
        });

        private static readonly ProformaCatalogItem Ball = new(1, "VA-984", "Bola Pop It", true, new[]
        {
            new ProformaCatalogReference(11, "Azul", true, true),
            new ProformaCatalogReference(12, "Verde", true, false),
            new ProformaCatalogReference(13, "Gris", true, true),
            new ProformaCatalogReference(14, "Gris claro", true, true),
            new ProformaCatalogReference(15, "Rojo", false, true),
            new ProformaCatalogReference(16, "Plateado", true, true),
            new ProformaCatalogReference(17, "Blanco", true, true),
            new ProformaCatalogReference(18, "Blanca", true, true)
        });

        private static ProformaReadLine Read(string? code, string text, decimal qty = 1000, decimal cost = 0.29m, int line = 1) =>
            new() { LineNumber = line, Code = code, ReferenceText = text, Quantity = qty, UnitCost = cost, Amount = qty * cost };

        private static ProformaValidatedLine Validate(ProformaReadLine read, ProformaCatalogItem? item = null) =>
            ProformaLineValidator.Validate(read, item ?? Ball, Dictionary);

        [Theory]
        [InlineData("BLUE(STOCK,", 11)]
        [InlineData("Pop it Ball | Azul", 11)]
        [InlineData("Light Gray", 14)]
        [InlineData("GREY", 13)]
        [InlineData("sliver", 16)]
        public void Identificada_CuandoArticuloYColorCruzanCompletos(string text, int referenceId)
        {
            var line = Validate(Read("VA-984", text));
            Assert.Equal(ProformaLineStatus.Identified, line.Status);
            Assert.Equal(referenceId, line.ReferenceId);
            Assert.Null(line.Note);
        }

        [Fact]
        public void PorRevisar_SinCodigoPromos()
        {
            var line = ProformaLineValidator.Validate(Read(null, "Gift box"), null, Dictionary);
            Assert.Equal(ProformaLineStatus.ToReview, line.Status);
            Assert.Contains("sin código PROMOS", line.Note);
        }

        [Fact]
        public void NoEncontrada_CodigoQueNoExiste()
        {
            var line = ProformaLineValidator.Validate(Read("ZZ-999", "BLUE"), null, Dictionary);
            Assert.Equal(ProformaLineStatus.NotFound, line.Status);
            Assert.Contains("ZZ-999", line.Note);
        }

        [Theory]
        [InlineData("Panton 2727C", "No se identificó")]
        [InlineData("WHITE", "Varias referencias posibles")]
        public void PorRevisar_ColorNoIdentificadoOAmbiguo(string text, string note)
        {
            var line = Validate(Read("VA-984", text));
            Assert.Equal(ProformaLineStatus.ToReview, line.Status);
            Assert.Null(line.ReferenceId);
            Assert.Contains(note, line.Note);
        }

        [Fact]
        public void Bloqueada_ReferenciaInactiva()
        {
            var line = Validate(Read("VA-984", "RED"));
            Assert.Equal(ProformaLineStatus.Blocked, line.Status);
            Assert.Equal(15, line.ReferenceId);
        }

        [Fact]
        public void Bloqueada_ArticuloInactivo()
        {
            var inactive = Ball with { IsActive = false };
            Assert.Equal(ProformaLineStatus.Blocked, Validate(Read("VA-984", "BLUE"), inactive).Status);
        }

        [Fact]
        public void Bloqueada_ReferenciaNoAsociadaAlProveedor()
        {
            var line = Validate(Read("VA-984", "GREEN"));
            Assert.Equal(ProformaLineStatus.Blocked, line.Status);
            Assert.Equal(12, line.ReferenceId);
            Assert.Contains("no está asociada al proveedor", line.Note);
        }

        [Theory]
        [InlineData(1000.5, 0.29, "no es entera")]
        [InlineData(1000, -0.1, "negativo")]
        [InlineData(1000, 0.123456789, "más de 8 decimales")]
        public void PorRevisar_ValoresQueLaOcNoAdmite(decimal qty, decimal cost, string note)
        {
            var line = Validate(Read("VA-984", "BLUE", qty, cost));
            Assert.Equal(ProformaLineStatus.ToReview, line.Status);
            Assert.Contains(note, line.Note);
        }

        [Fact]
        public void PorRevisar_ValorCalculadoPorqueNoSeLeyo()
        {
            var read = Read("VA-984", "BLUE");
            read.AmountCalculated = true;
            var line = Validate(read);
            Assert.Equal(ProformaLineStatus.ToReview, line.Status);
            Assert.Contains("no se leyó", line.Note);
        }

        [Fact]
        public void EstadoMasGrave_Prevalece()
        {
            var line = Validate(Read("VA-984", "RED", 10.5m));
            Assert.Equal(ProformaLineStatus.Blocked, line.Status);
            Assert.Contains("inactiva", line.Note);
            Assert.Contains("no es entera", line.Note);
        }

        [Fact]
        public void Consolida_MismaReferencia_ConCostoPromedioPonderado()
        {
            var lines = new[]
            {
                Validate(Read("VA-984", "BLUE", 1000, 0.29m, 1)),
                Validate(Read("VA-984", "GREY", 500, 0.30m, 2)),
                Validate(Read("VA-984", "Azul", 3000, 0.31m, 3))
            };
            var result = ProformaConsolidator.Consolidate(lines);
            Assert.Equal(2, result.Count);
            var blue = result[0];
            Assert.Equal(new[] { 1, 3 }, blue.SourceLines);
            Assert.Equal(4000m, blue.Quantity);
            Assert.Equal(0.305m, blue.UnitCost); // (290 + 930) / 4000
            Assert.Equal(ProformaLineStatus.Identified, blue.Status);
            Assert.Contains("Consolidada de las líneas 1, 3", blue.Note);
        }

        [Fact]
        public void Consolida_ConDiferenciaPorRedondeo_QuedaPorRevisar()
        {
            var lines = new[]
            {
                Validate(Read("VA-984", "BLUE", 3, 0.1m, 1)),
                Validate(Read("VA-984", "BLUE", 3, 0.2m, 2)),
                Validate(Read("VA-984", "BLUE", 1, 0.1m, 3))
            };
            var blue = Assert.Single(ProformaConsolidator.Consolidate(lines));
            Assert.Equal(7m, blue.Quantity);
            Assert.Equal(0.14285714m, blue.UnitCost); // 1.0 / 7: diferencia 0,00000002, aceptada
            Assert.Equal(ProformaLineStatus.Identified, blue.Status);
            Assert.Contains("por redondeo", blue.Note);
        }

        [Fact]
        public void Bonificacion_EnReferenciaConCosto_SeSumaYSeProrratea()
        {
            var lines = new[] { Validate(Read("VA-984", "BLUE", 1000, 0.30m, 1)), Validate(Read("VA-984", "BLUE", 100, 0m, 2)) };
            var blue = Assert.Single(ProformaConsolidator.Consolidate(lines));
            Assert.Equal(1100m, blue.Quantity);
            Assert.Equal(0.27272727m, blue.UnitCost);
            Assert.Contains("100 unidades de bonificación", blue.Note);
            Assert.Equal(ProformaLineStatus.Identified, blue.Status); // 1100 × 0,27272727 = 299,999997: redondeo aceptado
            Assert.Contains("por redondeo", blue.Note);
            Assert.DoesNotContain("sin costo", blue.Note);
        }

        [Fact]
        public void Bonificacion_ProrrateoExacto_QuedaIdentificada()
        {
            var lines = new[] { Validate(Read("VA-984", "BLUE", 900, 0.30m, 1)), Validate(Read("VA-984", "BLUE", 100, 0m, 2)) };
            var blue = Assert.Single(ProformaConsolidator.Consolidate(lines));
            Assert.Equal((1000m, 0.27m), (blue.Quantity, blue.UnitCost));
            Assert.Equal(ProformaLineStatus.Identified, blue.Status);
        }

        [Fact]
        public void Bonificacion_EnReferenciaSinCosto_QuedaPorRevisar()
        {
            var lines = new[] { Validate(Read("VA-984", "BLUE", 1000, 0.30m, 1)), Validate(Read("VA-984", "GREY", 100, 0m, 2)) };
            var result = ProformaConsolidator.Consolidate(lines);
            Assert.Equal(ProformaLineStatus.Identified, result[0].Status);
            Assert.Equal(ProformaLineStatus.ToReview, result[1].Status);
            Assert.Contains("Bonificación sin costo", result[1].Note);
        }

        [Fact]
        public void Consolida_DiferenciaMayorAlRedondeo_QuedaPorRevisar()
        {
            // 1.000.000 / 7.000.000 = 0,14285714 (8 decimales) × 7.000.000 = 999.999,98: diferencia de 0,02
            var lines = new[] { Validate(Read("VA-984", "BLUE", 3_000_000, 0.1m, 1)), Validate(Read("VA-984", "BLUE", 3_000_000, 0.2m, 2)), Validate(Read("VA-984", "BLUE", 1_000_000, 0.1m, 3)) };
            var blue = Assert.Single(ProformaConsolidator.Consolidate(lines));
            Assert.Equal(ProformaLineStatus.ToReview, blue.Status);
            Assert.Contains("difiere", blue.Note);
        }

        [Fact]
        public void Consolida_NoUneLineasSinReferencia()
        {
            var lines = new[] { Validate(Read("VA-984", "Panton", line: 1)), Validate(Read("VA-984", "Panton", line: 2)) };
            Assert.Equal(2, ProformaConsolidator.Consolidate(lines).Count);
        }

        [Fact]
        public void Encabezado_SinAlertas_CuandoTodoCuadra()
        {
            var lines = new[] { Validate(Read("VA-984", "BLUE", 4000, 0.35m)) };
            var reading = new ProformaReading { ProviderId = 232, ProformaNumber = "FF2628006", ProformaDate = new DateTime(2026, 11, 6), ProformaTotal = 1400m };
            Assert.Empty(ProformaHeaderValidator.Validate(reading, lines, isDuplicate: false));
        }

        [Fact]
        public void Encabezado_AlertasDeDatosFaltantesDuplicadaYTotal()
        {
            var lines = new[] { Validate(Read("VA-984", "BLUE", 4000, 0.35m)) };
            var missing = ProformaHeaderValidator.Validate(new ProformaReading(), lines, isDuplicate: false);
            Assert.Equal(4, missing.Count); // proveedor, número, fecha, total

            var reading = new ProformaReading { ProviderId = 232, ProformaNumber = "FF2628006", ProformaDate = DateTime.Today, ProformaTotal = 24400m };
            var alerts = ProformaHeaderValidator.Validate(reading, lines, isDuplicate: true);
            Assert.Contains(alerts, a => a.Contains("ya fue cargada"));
            Assert.Contains(alerts, a => a.Contains("difiere del calculado"));
        }

        [Fact]
        public void Total_IncluyeCostosAdicionales()
        {
            var lines = new[] { Validate(Read("VA-984", "BLUE", 4000, 0.35m)) };
            var reading = new ProformaReading { ProviderId = 232, ProformaNumber = "X1", ProformaDate = DateTime.Today, ProformaTotal = 1650m };
            Assert.Empty(ProformaHeaderValidator.Validate(reading, lines, false, additionalCost: 250m));
            Assert.Contains(ProformaHeaderValidator.Validate(reading, lines, false), a => a.Contains("difiere"));
            Assert.Contains(ProformaHeaderValidator.Validate(reading, lines, false, additionalCost: -1m), a => a.Contains("negativos"));
        }

        [Fact]
        public void TotalCalculado_NoIncluyeExcluidas()
        {
            var kept = Validate(Read("VA-984", "BLUE", 1000, 0.5m));
            var excluded = Validate(Read("VA-984", "GREY", 1000, 0.5m));
            excluded.Status = ProformaLineStatus.Excluded;
            Assert.Equal(500m, ProformaHeaderValidator.CalculatedTotal(new[] { kept, excluded }));
        }

        [Fact]
        public void Diccionario_AgrupaTerminosNormalizados()
        {
            Assert.Equal(new[] { "Blanco", "Blanca" }, Dictionary["white"]);
            Assert.Equal(new[] { "Gris claro" }, Dictionary["light gray"]);
        }
    }
}
