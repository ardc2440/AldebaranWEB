using Aldebaran.Infraestructure.Documents.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    public class WordLayoutBuilderTests
    {
        [Fact]
        public void AgrupaLineasYSeparaCeldasPorEspacio()
        {
            var words = new[]
            {
                new PositionedWord(1, 10, 100, 20, "VA-1302"), new PositionedWord(1, 32, 101, 30, "LIGHT"), new PositionedWord(1, 64, 99, 25, "GRAY"),
                new PositionedWord(1, 300, 100, 25, "2000"), new PositionedWord(1, 400, 100, 25, "1.600"),
                new PositionedWord(1, 10, 130, 40, "Remarks:")
            };
            var doc = WordLayoutBuilder.Build("PDF", words, lineTolerance: 3, cellGap: 12);
            Assert.Equal(2, doc.Rows.Count);
            Assert.Equal(new[] { "VA-1302 LIGHT GRAY", "2000", "1.600" }, doc.Rows[0]);
            Assert.Equal("Remarks:", Assert.Single(doc.Rows[1]));
        }

        [Fact]
        public void PaginasEnOrden()
        {
            var words = new[] { new PositionedWord(2, 10, 10, 10, "segunda"), new PositionedWord(1, 10, 500, 10, "primera") };
            var doc = WordLayoutBuilder.Build("PDF", words, 3, 12);
            Assert.Equal("primera", doc.Rows[0][0]);
        }
    }
}
