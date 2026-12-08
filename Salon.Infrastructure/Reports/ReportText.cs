using System.Globalization;

namespace Salon.Infrastructure.Reports;

internal static class ReportText
{
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

    public static string Money(decimal value) => "R " + value.ToString("N2", Es);

    public static string When(DateTime utc) =>
        utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static string Method(string code) => code switch
    {
        "Cash" => "Efectivo",
        "Card" => "Tarjeta",
        "EFT" => "EFT",
        "Voucher" => "Vale",
        _ => code,
    };

    public static string SaleStatus(string code) => code switch
    {
        "Paid" => "Pagada",
        "Refunded" => "Reembolsada",
        "Voided" => "Anulada",
        _ => code,
    };

    public static string BookingStatus(string code) => code switch
    {
        "Pending" => "Pendiente",
        "Confirmed" => "Confirmada",
        "Completed" => "Completada",
        "Cancelled" => "Cancelada",
        _ => code,
    };

    public static string Weekday(string code) => code switch
    {
        "Monday" => "Lunes",
        "Tuesday" => "Martes",
        "Wednesday" => "Miércoles",
        "Thursday" => "Jueves",
        "Friday" => "Viernes",
        "Saturday" => "Sábado",
        "Sunday" => "Domingo",
        _ => code,
    };
}
