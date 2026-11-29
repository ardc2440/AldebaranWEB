using System.Globalization;
using System.Net;
using System.Text;

namespace Aldebaran.Application.Services.TransitOrderAlerts
{
    /// <summary>Cuerpo HTML del correo de la alerta (se agrega a la plantilla TransitOrderAlert:Created).</summary>
    public static class TransitOrderAlertEmail
    {
        public const string TemplateName = "TransitOrderAlert:Created";
        public const string ProviderSubject = "Sales";
        private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-CO");

        public static string Body(IEnumerable<TransitOrderAlertView> alerts)
        {
            var sb = new StringBuilder();
            foreach (var a in alerts)
            {
                sb.Append($"<h4 style=\"margin:16px 0 4px\">Pedido {E(a.OrderNumber)} · {E(a.CustomerName)}</h4>");
                sb.Append($"<p style=\"margin:0 0 8px\">{E(a.AnnulmentTypeText)} del {a.AlertDate.ToString("dd/MM/yyyy HH:mm", Es)} · entrega pactada {a.OrderEstimatedDeliveryDate.ToString("dd/MM/yyyy", Es)}</p>");
                sb.Append("<table style=\"border-collapse:collapse;font-size:12px\"><tr>");
                foreach (var h in new[] { "Referencia", "Cantidad liberada", "Disponible resultante", "Orden de compra", "Proveedor", "Fecha de solicitud", "Llegada estimada", "Cantidad en tránsito" })
                    sb.Append($"<th style=\"border:1px solid #999;padding:4px;background:#f7620b;color:#fff\">{h}</th>");
                sb.Append("</tr>");
                foreach (var r in a.References)
                {
                    var first = true;
                    foreach (var p in r.PurchaseOrders)
                    {
                        sb.Append("<tr>");
                        if (first)
                        {
                            var span = r.PurchaseOrders.Count;
                            sb.Append(Cell(E(r.ReferenceText), span)).Append(Cell(N(r.ReleasedQuantity), span, true)).Append(Cell(N(r.ResultingAvailable), span, true));
                            first = false;
                        }
                        sb.Append(Cell(E(p.OrderNumber))).Append(Cell(E(p.ProviderName))).Append(Cell(p.RequestDate.ToString("dd/MM/yyyy", Es)))
                          .Append(Cell(p.ExpectedReceiptDate.ToString("dd/MM/yyyy", Es))).Append(Cell(N(p.TransitQuantity), 1, true));
                        sb.Append("</tr>");
                    }
                }
                sb.Append("</table>");
            }
            sb.Append("<p>Revise en Aldebaran Web > Tablero de notificaciones > Ordenes en tránsito afectadas por pedidos anulados.</p>");
            return sb.ToString();
        }

        private static string Cell(string value, int rowSpan = 1, bool right = false) =>
            $"<td{(rowSpan > 1 ? $" rowspan=\"{rowSpan}\"" : "")} style=\"border:1px solid #999;padding:4px{(right ? ";text-align:right" : "")}\">{value}</td>";

        private static string N(int value) => value.ToString("N0", Es);

        private static string E(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
    }
}
