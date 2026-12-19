using Aldebaran.Application.Services.TransitOrderAlerts;
using Xunit;

namespace Aldebaran.Application.Services.Tests.Alarms
{
    public class TransitOrderAlertSelectionTests
    {
        private static TransitOrderAlertView Alert(int id) => new(id, id * 10, $"{id:D10}", "CLIENTE", "C", "Cancelación",
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 20), new List<TransitOrderAlertReferenceView>());

        private static List<TransitOrderAlertView> Alerts(params int[] ids) => ids.Select(Alert).ToList();

        private static int[] Ids(IEnumerable<TransitOrderAlertView> alerts) => alerts.Select(a => a.TransitOrderAlertId).OrderBy(i => i).ToArray();

        [Fact]
        public void Marcar_NoDuplicaYDesmarcarQuita()
        {
            var selected = TransitOrderAlertSelection.Toggle(Alerts(1), Alert(1), true);
            Assert.Equal(new[] { 1 }, Ids(selected));
            selected = TransitOrderAlertSelection.Toggle(selected, Alert(2), true);
            Assert.Equal(new[] { 1, 2 }, Ids(selected));
            Assert.Equal(new[] { 2 }, Ids(TransitOrderAlertSelection.Toggle(selected, Alert(1), false)));
        }

        [Fact]
        public void MarcarPagina_ConservaLasDeOtrasPaginas()
        {
            var selected = TransitOrderAlertSelection.TogglePage(Alerts(1, 11), Alerts(11, 12), true);
            Assert.Equal(new[] { 1, 11, 12 }, Ids(selected));
            Assert.Equal(new[] { 1 }, Ids(TransitOrderAlertSelection.TogglePage(selected, Alerts(11, 12), false)));
        }

        [Fact]
        public void Encabezado_TodaAlgunaONinguna()
        {
            Assert.True(TransitOrderAlertSelection.PageState(Alerts(1, 2), Alerts(1, 2)));
            Assert.Null(TransitOrderAlertSelection.PageState(Alerts(1), Alerts(1, 2)));
            Assert.False(TransitOrderAlertSelection.PageState(Alerts(), Alerts(1, 2)));
            Assert.False(TransitOrderAlertSelection.PageState(Alerts(), Alerts()));
        }

        [Fact]
        public void BotonDeLaFila_SinSeleccionOcultaSoloLaFila() =>
            Assert.Equal(new[] { 5 }, TransitOrderAlertSelection.IdsToHide(Alerts(), Alert(5)));

        [Fact]
        public void BotonDeCualquierFila_ConSeleccionOcultaSoloLasSeleccionadas()
        {
            Assert.Equal(new[] { 1, 2, 3 }, TransitOrderAlertSelection.IdsToHide(Alerts(1, 2, 3), Alert(2)));
            Assert.Equal(new[] { 1, 11 }, TransitOrderAlertSelection.IdsToHide(Alerts(1, 11), Alert(5)));
        }
    }
}
