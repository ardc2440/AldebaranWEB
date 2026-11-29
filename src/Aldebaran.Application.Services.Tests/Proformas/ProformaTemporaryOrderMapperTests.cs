using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>T14: armado de la OC temporal a partir de la proforma validada.</summary>
    public class ProformaTemporaryOrderMapperTests
    {
        private static ProformaValidatedLine Line(int number, ProformaLineStatus status, decimal qty, decimal cost, int? referenceId = 11, string? note = null)
        {
            var line = new ProformaValidatedLine
            {
                Read = new ProformaReadLine { LineNumber = number, Code = "VA-984", ReferenceText = "BLUE", Description = "VA-984 | BLUE | 1000", Quantity = qty, UnitCost = cost },
                Status = status, ReferenceId = referenceId, Quantity = qty, UnitCost = cost
            };
            line.SourceLines.Add(number);
            if (note != null) line.Notes.Add(note);
            return line;
        }

        private static ProformaValidationResult Validation(params ProformaValidatedLine[] lines)
        {
            var result = new ProformaValidationResult
            {
                Reading = new ProformaReading { ProviderId = 232, ProformaNumber = "FF2628006", ProformaDate = new DateTime(2026, 11, 6), ProformaTotal = 1400m }
            };
            result.Lines.AddRange(lines);
            return result;
        }

        [Fact]
        public void Encabezado_GuardaValoresVigentesYLeidos()
        {
            var now = new DateTime(2026, 11, 26, 10, 0, 0);
            var order = ProformaTemporaryOrderMapper.Map(Validation(Line(1, ProformaLineStatus.Identified, 4000, 0.35m)), "f.pdf", "Proforma.pdf", 2, 7, now);
            Assert.Equal((232, 232), (order.ProviderId, order.ReadProviderId));
            Assert.Equal(("FF2628006", "FF2628006"), (order.ProformaNumber, order.ReadProformaNumber));
            Assert.Equal(order.ProformaDate, order.ReadProformaDate);
            Assert.Equal(1400m, order.ProformaTotal);
            Assert.Equal(1400m, order.TotalValue);
            Assert.Equal(("P", 7, now, now.Date), (order.Status, order.EmployeeId, order.CreationDate, order.RequestDate));
        }

        [Fact]
        public void Lineas_NumeradasConOrigenEstadoYBodegaPorDefecto()
        {
            var merged = Line(1, ProformaLineStatus.Identified, 4000, 0.35m);
            merged.SourceLines.Add(3);
            var order = ProformaTemporaryOrderMapper.Map(Validation(merged, Line(2, ProformaLineStatus.ToReview, 100, 0.5m, null, "Revisar.")), "f", "o", 2, 7, DateTime.Now);
            var lines = order.Details.ToList();
            Assert.Equal(new short[] { 1, 2 }, lines.Select(l => l.LineNumber));
            Assert.Equal("1, 3", lines[0].SourceLines);
            Assert.Equal(("I", "R"), (lines[0].LineStatus, lines[1].LineStatus));
            Assert.All(lines, l => Assert.Equal((short)2, l.WarehouseId));
            Assert.Equal(("Revisar.", (int?)null), (lines[1].StatusNote, lines[1].ReferenceId));
            Assert.Equal((4000, 0.35m, 1400m), (lines[0].RequestedQuantity, lines[0].UnitCost, lines[0].ReadAmount));
        }

        [Theory]
        [InlineData(10.5, 0.35, null, 0.35)]       // cantidad no entera: queda vacía para que el usuario la defina
        [InlineData(10, -0.35, 10, null)]          // costo negativo: vacío
        [InlineData(10, 0.123456789, 10, null)]    // más de 8 decimales: vacío
        public void ValoresQueLaOcNoAdmite_QuedanVaciosPeroSeConservaLoLeido(decimal qty, decimal cost, int? expectedQty, double? expectedCost)
        {
            var order = ProformaTemporaryOrderMapper.Map(Validation(Line(1, ProformaLineStatus.ToReview, qty, cost)), "f", "o", 2, 7, DateTime.Now);
            var line = order.Details.Single();
            Assert.Equal(expectedQty, line.RequestedQuantity);
            Assert.Equal(expectedCost == null ? null : (decimal)expectedCost, line.UnitCost);
            Assert.Equal((qty, cost), (line.ReadQuantity, line.ReadUnitCost));
        }

        [Fact]
        public void TextosLargos_SeRecortanAlTamanoDeLaColumna()
        {
            var line = Line(1, ProformaLineStatus.ToReview, 10, 1m, note: new string('x', 600));
            var order = ProformaTemporaryOrderMapper.Map(Validation(line), "f", new string('a', 300), 2, 7, DateTime.Now);
            Assert.Equal(255, order.OriginalFileName.Length);
            Assert.Equal(500, order.Details.Single().StatusNote!.Length);
        }

        [Fact]
        public void TotalNegativoLeido_NoSeGuarda()
        {
            var validation = Validation(Line(1, ProformaLineStatus.Identified, 10, 1m));
            validation.Reading.ProformaTotal = -5m;
            Assert.Null(ProformaTemporaryOrderMapper.Map(validation, "f", "o", 2, 7, DateTime.Now).ProformaTotal);
        }
    }
}
