namespace Aldebaran.Application.Services.TransitOrderAlerts
{
    /// <summary>
    /// Selección múltiple de alertas en el Tablero. Compara por identificador: cada consulta crea vistas nuevas
    /// y la igualdad del record no sirve para reconocer la misma alerta después de refrescar.
    /// </summary>
    public static class TransitOrderAlertSelection
    {
        public static bool IsSelected(IEnumerable<TransitOrderAlertView> selected, TransitOrderAlertView alert) =>
            selected.Any(s => s.TransitOrderAlertId == alert.TransitOrderAlertId);

        public static List<TransitOrderAlertView> Toggle(IEnumerable<TransitOrderAlertView> selected, TransitOrderAlertView alert, bool value) =>
            TogglePage(selected, new[] { alert }, value);

        /// <summary>Marca o desmarca las alertas de la página y conserva lo marcado en las demás páginas.</summary>
        public static List<TransitOrderAlertView> TogglePage(IEnumerable<TransitOrderAlertView> selected, IReadOnlyCollection<TransitOrderAlertView> page, bool value)
        {
            var others = selected.Where(s => !IsSelected(page, s));
            return (value ? others.Concat(page) : others).ToList();
        }

        /// <summary>Casilla del encabezado: true = toda la página marcada, null = hay alguna marcada, false = ninguna.</summary>
        public static bool? PageState(ICollection<TransitOrderAlertView> selected, IReadOnlyCollection<TransitOrderAlertView> page)
        {
            if (page.Count > 0 && page.All(a => IsSelected(selected, a)))
                return true;
            return selected.Count > 0 ? null : false;
        }

        /// <summary>Conserva la selección al refrescar; salen las alertas que ya no están en la consulta.</summary>
        public static List<TransitOrderAlertView> Refresh(IEnumerable<TransitOrderAlertView> selected, IEnumerable<TransitOrderAlertView> alerts) =>
            alerts.Where(a => IsSelected(selected, a)).ToList();

        /// <summary>Botón de la fila: oculta todas las seleccionadas junto con la de la fila, o solo la de la fila si no hay selección.</summary>
        public static IReadOnlyCollection<int> IdsToHide(IEnumerable<TransitOrderAlertView> selected, TransitOrderAlertView row) =>
            selected.Select(s => s.TransitOrderAlertId).Append(row.TransitOrderAlertId).Distinct().ToList();
    }
}
