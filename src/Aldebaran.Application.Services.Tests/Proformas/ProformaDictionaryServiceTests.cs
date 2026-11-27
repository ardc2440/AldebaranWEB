using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>T16: reglas del diccionario de colores.</summary>
    public class ProformaDictionaryServiceTests
    {
        [Fact]
        public void Termino_SeNormalizaComoLoComparaLaLectura() =>
            Assert.Equal(("light gray", "Gris Claro"), ProformaDictionaryService.Normalize(new ProformaDictionaryEntry { SourceTerm = "  Light   GRÁY ", ReferenceName = " Gris Claro " }));

        [Theory]
        [InlineData("", "Gris", "término")]
        [InlineData("gray", "", "nombre")]
        public void Requeridos(string term, string name, string error) =>
            Assert.Contains(error, ProformaDictionaryService.Validate(term, name));

        [Fact]
        public void LongitudMaxima() =>
            Assert.NotNull(ProformaDictionaryService.Validate(new string('a', 51), "Gris"));

        [Fact]
        public void Valido() => Assert.Null(ProformaDictionaryService.Validate("navy blue", "Azul Oscuro"));
    }
}
