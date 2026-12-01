using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>Proveedor y número ingresados antes de cargar: priman sobre lo leído y se avisa si no coinciden.</summary>
    public class ProformaEnteredHeaderRulesTests
    {
        private static string? Name(int? id) => id switch { 1 => "BND LTD / BRAND NEW DAYS", 2 => "NINGBO B&B INTERNATIONAL TRADING", _ => null };

        [Theory]
        [InlineData(null, "SO/011533", "Seleccione el proveedor de la proforma.")]
        [InlineData(1, "  ", "Ingrese el número de la proforma.")]
        [InlineData(1, "123456789012345678901", "El número de la proforma admite máximo 20 caracteres.")]
        [InlineData(1, "SO/011533", null)]
        public void Validate_ProveedorYNumeroObligatorios(int? providerId, string number, string? expected) =>
            Assert.Equal(expected, ProformaEnteredHeaderRules.Validate(providerId, number));

        [Theory]
        [InlineData("SO/011533", "so 011533", true)]
        [InlineData("SO/011533", "SO-011533", true)]
        [InlineData("26TW-413", "26TW413", true)]
        [InlineData("SO/011533", "SO/011496", false)]
        [InlineData("SO/011533", "SO/01533", false)]
        [InlineData("", "", false)]
        public void SameNumber_IgnoraFormato(string a, string b, bool expected) =>
            Assert.Equal(expected, ProformaEnteredHeaderRules.SameNumber(a, b));

        [Fact]
        public void Apply_PrimaLoIngresado_YAvisaProveedorDistinto()
        {
            var reading = new ProformaReading { ProviderId = 2, ProformaNumber = "SO/011496" };
            var alerts = ProformaEnteredHeaderRules.Apply(reading, 1, " SO/011496 ", Name);
            Assert.Equal(1, reading.ProviderId);
            Assert.Equal("SO/011496", reading.ProformaNumber);
            Assert.Equal(2, reading.ReadProviderId);
            Assert.True(reading.HasEnteredHeader);
            var alert = Assert.Single(alerts);
            Assert.Contains("BND LTD / BRAND NEW DAYS", alert);
            Assert.Contains("NINGBO B&B", alert);
        }

        [Fact]
        public void Apply_NadaLeido_AvisaYUsaLoIngresado()
        {
            var reading = new ProformaReading();
            var alerts = ProformaEnteredHeaderRules.Apply(reading, 1, "SO/011533", Name);
            Assert.Equal(2, alerts.Count);
            Assert.Equal("SO/011533", reading.ProformaNumber);
            Assert.Null(reading.ReadProformaNumber);
        }

        [Fact]
        public void Apply_NumeroDistinto_Avisa_FormatoDistinto_NoAvisa()
        {
            Assert.Single(ProformaEnteredHeaderRules.Apply(new ProformaReading { ProviderId = 1, ProformaNumber = "SO/011496" }, 1, "SO/011533", Name));
            Assert.Empty(ProformaEnteredHeaderRules.Apply(new ProformaReading { ProviderId = 1, ProformaNumber = "SO 011533" }, 1, "SO/011533", Name));
        }

        [Fact]
        public void Mapper_GuardaLoLeidoAparte()
        {
            var reading = new ProformaReading { ProviderId = 2, ProformaNumber = "SO/011496" };
            ProformaEnteredHeaderRules.Apply(reading, 1, "SO/011533", Name);
            var validation = new ProformaValidationResult { Reading = reading };
            var order = ProformaTemporaryOrderMapper.Map(validation, "f.pdf", "f.pdf", 1, 1, DateTime.Today);
            Assert.Equal(1, order.ProviderId);
            Assert.Equal(2, order.ReadProviderId);
            Assert.Equal("SO/011533", order.ProformaNumber);
            Assert.Equal("SO/011496", order.ReadProformaNumber);
        }
    }
}
