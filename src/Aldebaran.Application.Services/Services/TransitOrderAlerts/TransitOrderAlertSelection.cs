namespace Aldebaran.Application.Services.TransitOrderAlerts
{
    /// <summary>
    /// Selección múltiple de alertas con el comportamiento de las demás vistas del Tablero. Compara por identificador.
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

        /// <summary>
        /// Botón de cualquier fila, como en las demás vistas del Tablero: oculta las seleccionadas de todas las páginas,
        /// o solo la de la fila si no hay selección.
        /// </summary>
        public static IReadOnlyCollection<int> IdsToHide(ICollection<TransitOrderAlertView> selected, TransitOrderAlertView row) =>
            selected.Count == 0 ? new[] { row.TransitOrderAlertId } : selected.Select(s => s.TransitOrderAlertId).Distinct().ToList();
    }
}
