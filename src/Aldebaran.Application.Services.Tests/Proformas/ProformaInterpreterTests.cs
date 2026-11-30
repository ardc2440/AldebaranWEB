using Aldebaran.Application.Services.Models.Proformas;
using Aldebaran.Application.Services.Proformas;
using Aldebaran.Infraestructure.Documents.Proformas;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Proformas
{
    /// <summary>Interpretación de las proformas de muestra (encabezado y líneas) y de casos puntuales.</summary>
    public class ProformaInterpreterTests
    {
        private static readonly ProformaProvider[] Providers =
        {
            new(26, "BEST KEYCHAIN MANUFACTORY LIMITED"), new(30, "BND LTD / BRAND NEW DAYS"), new(129, "HANGZHOU PROSTAR ENTERPRISES LTD."),
            new(232, "NINGBO GECEN PROMOTION & GIFT CO., LTD"), new(249, "NINGBO SILVER IMPORT AND EXPORT CO., LTDA"), new(253, "NINGBO UNIVERSAL"),
            new(254, "NINGBO UNIVERSAL DRAGON IMP & EXP CORP."), new(252, "NINGBO TOPWAY STATIONERY & PROMOTION"), new(423, "ZHONGSHAN FOODSTUFFS IMP. & EXP. CO. LTD.")
        };

        private static readonly HashSet<string> Terms = new(new[] { "black", "white", "blue", "red", "green", "grey", "gray", "silver", "light gray", "negro", "azul", "verde", "gris", "rojo" });

        private static bool IsKnown(string term) => Terms.Contains(ProformaTextRules.Normalize(term));

        private static ProformaReading Interpret(string fileName)
        {
            using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Proformas", "Samples", fileName));
            return ProformaInterpreter.Interpret(new ProformaDocumentReader().Read(file, fileName), Providers, IsKnown);
        }

        private static ProformaReadLine Line(ProformaReading reading, string code, int occurrence = 0) =>
            reading.Lines.Where(l => l.Code == code).ElementAt(occurrence);

        [Fact]
        public void Pdf_CodigoEnFilaAparteDeLasCifras_SeAsignaALaLinea()
        {
            // 26TW-413 (Ningbo Topway): "HO-361" va solo en su fila y la cantidad y el precio seis filas más abajo.
            var r = Interpret("26TW-413.pdf");
            Assert.Equal(252, r.ProviderId);
            Assert.Equal("26TW-413", r.ProformaNumber);
            var line = Assert.Single(r.Lines);
            Assert.Equal("HO-361", line.Code);
            Assert.Equal(3000m, line.Quantity);
            Assert.Equal(0.75m, line.UnitCost);
            Assert.Contains("grey", line.ReferenceText);
        }

        [Fact]
        public void Excel97_EncabezadoYLineas()
        {
            var r = Interpret("PROFORMA PROL2610.xls");
            Assert.Equal(423, r.ProviderId);
            Assert.Equal("PROL2610", r.ProformaNumber);
            Assert.Equal(new DateTime(2026, 11, 11), r.ProformaDate); // número de serie de Excel
            Assert.Equal(18257.95m, r.ProformaTotal);
            Assert.Equal(17, r.Lines.Count);
            Assert.Equal(2, r.Lines.Count(l => l.Code == null)); // cajas de regalo (sin código PROMOS)
        }

        [Fact]
        public void Excel97_LineasConValoresYBonificacion()
        {
            var r = Interpret("PROFORMA PROL2610.xls");
            var ml121 = Line(r, "ML-121");
            Assert.Equal(2000m, ml121.Quantity);
            Assert.Equal(0.6596m, ml121.UnitCost);
            Assert.Contains("silver", ml121.ReferenceText);
            var bonus = Line(r, "ML-367", 1);
            Assert.Equal(1500m, bonus.Quantity);
            Assert.Equal(0m, bonus.UnitCost);
            Assert.Equal("ML-TOYOTA", Line(r, "ML-TOYOTA").Code);
        }

        [Fact]
        public void Word_SeparaLineaConVariosColores()
        {
            var r = Interpret("PROFORMA 2026CMP0914LE.docx");
            Assert.Equal(254, r.ProviderId);
            Assert.Equal("2026CMP0914LE", r.ProformaNumber);
            Assert.Equal(new DateTime(2026, 9, 14), r.ProformaDate);
            Assert.Equal(7840m, r.ProformaTotal);
            var green = Line(r, "MU-211-1");
            var grey = Line(r, "MU-211-1", 1);
            Assert.Equal(("GREEN", 2000m, 1.25m), (green.ReferenceText, green.Quantity, green.UnitCost));
            Assert.Equal(("GREY", 2000m, 1.25m), (grey.ReferenceText, grey.Quantity, grey.UnitCost));
            Assert.NotNull(green.Note);
            Assert.Equal((4000m, 0.135m), (Line(r, "TE-506").Quantity, Line(r, "TE-506").UnitCost));
            Assert.Equal((5000m, 0.46m), (Line(r, "VA-982").Quantity, Line(r, "VA-982").UnitCost));
            Assert.Equal(r.ProformaTotal, r.Lines.Sum(l => l.Quantity * l.UnitCost));
        }

        [Fact]
        public void Word_FechaConEspacios()
        {
            var r = Interpret("PROFORMA 2026CMP1116LE.docx");
            Assert.Equal(new DateTime(2026, 11, 16), r.ProformaDate);
            Assert.Equal((1000m, 2.23m), (Line(r, "MU-332").Quantity, Line(r, "MU-332").UnitCost));
        }

        [Fact]
        public void ExcelModerno_EncabezadoYLinea()
        {
            var r = Interpret("PROFORMA 26G0910-1.xlsx");
            Assert.Equal(129, r.ProviderId);
            Assert.Equal("26G0910", r.ProformaNumber);
            Assert.Equal(new DateTime(2026, 6, 9), r.ProformaDate);
            Assert.Equal(3980m, r.ProformaTotal);
            var line = Assert.Single(r.Lines);
            Assert.Equal(("MU-496", 1000m, 3.98m), (line.Code, line.Quantity, line.UnitCost));
        }

        [Fact]
        public void Pdf_EncabezadoEnLineaSiguienteYProveedorPorPalabraUnica()
        {
            var r = Interpret("BND.pdf");
            Assert.Equal(30, r.ProviderId);
            Assert.Equal("SO/011496", r.ProformaNumber);
            Assert.Equal(new DateTime(2026, 11, 17), r.ProformaDate);
            Assert.Equal(3200m, r.ProformaTotal);
            var line = Assert.Single(r.Lines);
            Assert.Equal(("VA-1302", 2000m, 1.6m), (line.Code, line.Quantity, line.UnitCost));
            Assert.Contains("LIGHT GRAY", line.ReferenceText);
        }

        [ProformaDocumentReaderTests.WindowsFact]
        public void Imagen_LeeLasLineasLegibles()
        {
            ProformaDocument doc;
            using (var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Proformas", "Samples", "formato1.jpg")))
                doc = new ProformaDocumentReader().Read(file, "formato1.jpg");
            var r = ProformaInterpreter.Interpret(doc, Providers, IsKnown);
            // Diagnóstico: si falta una línea, el mensaje muestra lo que leyó el OCR para ajustar las reglas.
            var missing = new[] { "MU-357", "VA-985" }.Where(c => r.Lines.All(l => l.Code != c)).ToList();
            Assert.True(missing.Count == 0, $"Líneas no interpretadas: {string.Join(", ", missing)}\nFilas OCR:\n{string.Join("\n", doc.Rows.Select(x => string.Join(" | ", x)))}");
            Assert.Equal(232, r.ProviderId);
            Assert.Equal((4000m, 0.35m), (Line(r, "MU-357").Quantity, Line(r, "MU-357").UnitCost));
            Assert.Equal((4000m, 0.53m), (Line(r, "VA-985").Quantity, Line(r, "VA-985").UnitCost));
        }

        [Theory]
        [InlineData("Nov 17, 2026", 2026, 11, 17)]
        [InlineData("6th. Nov,2026", 2026, 11, 6)]
        [InlineData("2026 /11/16", 2026, 11, 16)]
        [InlineData("Jun 9, 2026", 2026, 6, 9)]
        [InlineData("46337", 2026, 11, 11)]
        public void Fechas_FormatosHabituales(string text, int y, int m, int d) =>
            Assert.Equal(new DateTime(y, m, d), ProformaHeaderRules.ParseDate(text));

        [Theory]
        [InlineData("NO.: | FF2628006 | DATE: | 6th.Nov,2026", "FF2628006")]
        [InlineData("No: PI-77812", "PI-77812")]
        [InlineData("Item No.: VA-1302 | PI No.: SO-55120", "SO-55120")]
        public void NumeroDeProforma_ConEtiquetaNo(string line, string expected) =>
            Assert.Equal(expected, ProformaHeaderRules.FindProformaNumber(new[] { line }));

        [Fact]
        public void Pareo_CadaLineaIndicaSusFilasDelDocumento()
        {
            var r = Interpret("PROFORMA 2026CMP0914LE.docx");
            Assert.NotEmpty(r.Rows);
            Assert.All(r.Lines, l => Assert.NotEmpty(l.SourceRows));
            foreach (var line in r.Lines)
                Assert.Contains(line.Code!, string.Join(" ", line.SourceRows.SelectMany(row => r.Rows[row - 1])), StringComparison.OrdinalIgnoreCase);
            var multicolor = r.Lines.Where(l => l.Code == "MU-211-1").ToList();
            Assert.Equal(multicolor[0].SourceRows, multicolor[1].SourceRows); // separadas de la misma fila
        }

        [Fact]
        public void Pareo_FilasLeidasSeGuardanYRecuperan()
        {
            var rows = new List<IReadOnlyList<string>> { new[] { "VA-984", "BLUE", "1.000" }, new[] { "Total", "300" } };
            var json = ProformaTemporaryOrderMapper.SerializeRows(rows);
            Assert.Equal(rows, ProformaTemporaryOrderMapper.DeserializeRows(json));
            Assert.Equal(new[] { 3, 4 }, ProformaTemporaryOrderMapper.ParseRows("3,4"));
            Assert.Empty(ProformaTemporaryOrderMapper.ParseRows(null));
        }

        [Fact]
        public void CantidadPrecio_IgnoraNumerosDeLaDescripcion()
        {
            var v = ProformaLineRules.FindQuantityPrice("TE-506 Pop it 1000ml | Blue | 4000pcs | Usd$0.135/pc | Usd$540.00");
            Assert.Equal((4000m, 0.135m, 540m), (v!.Value.Quantity, v.Value.UnitCost, v.Value.Amount));
        }

        [Fact]
        public void CantidadPrecio_SinValorLeido_CalculaElValor()
        {
            var v = ProformaLineRules.FindQuantityPrice("SA1125 | MU-357 | BLUE | 4,000 | US$0.35");
            Assert.Equal((4000m, 0.35m, 1400m), (v!.Value.Quantity, v.Value.UnitCost, v.Value.Amount));
        }

        [Theory]
        [InlineData("Gift box | 4,000 | US$0.35")]
        [InlineData("MU-357 | BLUE | 0.35 | 4,000")]
        [InlineData("MU-357 | 4,000 | 2 | 0.35")]
        public void CantidadPrecio_SinValor_SoloConCantidadEnteraYPrecioConDecimales(string text) =>
            Assert.Null(ProformaLineRules.FindQuantityPrice(text));

        [Fact]
        public void CantidadPrecio_FilaSinCifrasCoherentes_NoEsLinea() =>
            Assert.Null(ProformaLineRules.FindQuantityPrice("Payment: 100% T/T | Delivery 50 days"));

        [Fact]
        public void Multicolor_SoloSiTodosLosTerminosSonConocidosYLaSumaCuadra()
        {
            Assert.Equal(2, ProformaLineRules.SplitMultiReference("GREEN 2k GREY 2K", 4000, IsKnown).Count);
            Assert.Empty(ProformaLineRules.SplitMultiReference("GREEN 2k GREY 2K", 5000, IsKnown));
            Assert.Empty(ProformaLineRules.SplitMultiReference("MODEL 2k GREY 2K", 4000, IsKnown));
        }

        [Fact]
        public void Proveedor_SinCoincidenciaSuficiente_NoSeAdivina() =>
            Assert.Null(ProformaHeaderRules.DetectProvider(new[] { "NINGBO TRADING COMPANY" }, Providers));

        [Theory]
        [InlineData("PDF escaneado (OCR)", true)]
        [InlineData("Imagen (OCR)", true)]
        [InlineData("PDF", false)]
        [InlineData("Excel", false)]
        public void LecturaPorOcr_SeMarcaParaRevision(string source, bool isOcr)
        {
            var document = new ProformaDocument(source, Array.Empty<string>(), Array.Empty<IReadOnlyList<string>>(), null);
            var reading = ProformaInterpreter.Interpret(document, Providers, IsKnown);
            Assert.Equal(source, reading.Source);
            Assert.Equal(isOcr, reading.IsOcr);
        }
    }
}
