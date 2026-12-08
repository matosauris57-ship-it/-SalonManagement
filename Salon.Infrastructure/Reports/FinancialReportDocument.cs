using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Salon.Application.DTOs.Reports;
using Salon.Application.Reports;

namespace Salon.Infrastructure.Reports;

public class FinancialReportDocument : IFinancialReportDocument
{
    public byte[] WriteExcel(FinancialReportDto report)
    {
        using var workbook = new XLWorkbook();
        WriteSummary(workbook, report);
        WriteDaily(workbook, report);
        WriteServices(workbook, report);
        WriteMovements(workbook, report);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public byte[] WritePdf(FinancialReportDto report)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(28f);
                page.DefaultTextStyle(style => style.FontSize(9f).FontColor(Colors.Grey.Darken4));

                page.Header().Column(column =>
                {
                    column.Item().Text("Informe financiero").FontSize(18f).SemiBold().FontColor(Colors.Black);
                    column.Item().Text(Period(report)).FontSize(10f).FontColor(Colors.Grey.Darken1);
                    column.Item().PaddingTop(4f).LineHorizontal(1f).LineColor(Colors.Grey.Lighten2);
                });

                page.Content().PaddingTop(12f).Column(column =>
                {
                    column.Spacing(14f);
                    column.Item().Element(c => SummaryBlock(c, report));
                    column.Item().Element(c => AmountTable(c, "Por método de pago", "Método", "Neto",
                        report.RevenueByMethod.Select(row => (ReportText.Method(row.Label), ReportText.Money(row.Amount)))));
                    column.Item().Element(c => DailyTable(c, report));
                    column.Item().Element(c => CountTable(c, "Citas por estado", "Estado",
                        report.BookingsByStatus.Select(row => (ReportText.BookingStatus(row.Label), row.Count))));
                    column.Item().Element(c => CountTable(c, "Citas por día de la semana", "Día",
                        report.BookingsByWeekday.Select(row => (ReportText.Weekday(row.Label), row.Count))));
                    column.Item().Element(c => ServicesTable(c, report));
                    column.Item().Element(c => MovementsTable(c, report));
                    column.Item().Text(
                        "El bruto incluye cobros que después se reembolsaron. El neto resta esos reembolsos. Las anulaciones no entran en el neto.")
                        .FontSize(8f).Italic().FontColor(Colors.Grey.Darken1);
                });

                page.Footer().AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(8f).FontColor(Colors.Grey.Darken1));
                    text.Span("Página ");
                    text.CurrentPageNumber();
                    text.Span(" de ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static void WriteSummary(XLWorkbook workbook, FinancialReportDto report)
    {
        var sheet = workbook.Worksheets.Add("Resumen");
        sheet.Cell(1, 1).Value = "Informe financiero";
        sheet.Cell(1, 1).Style.Font.Bold = true;
        sheet.Cell(1, 1).Style.Font.FontSize = 16;
        sheet.Cell(2, 1).Value = Period(report);
        sheet.Cell(3, 1).Value = "Generado (UTC)";
        sheet.Cell(3, 2).Value = ReportText.When(report.GeneratedAtUtc);

        var rows = new (string Label, object Value)[]
        {
            ("Ingresos brutos", report.GrossRevenue),
            ("Reembolsos", report.TotalRefunded),
            ("Anulaciones (fuera del neto)", report.TotalVoided),
            ("Ingresos netos", report.NetRevenue),
            ("Cobros", report.PaymentCount),
            ("Reembolsos (nº)", report.RefundCount),
            ("Anulaciones (nº)", report.VoidCount),
            ("Citas", report.TotalBookings),
            ("Citas completadas", report.CompletedBookings),
            ("Clientes nuevos", report.NewCustomers),
            ("Promedio por cita", report.AveragePerBooking),
        };

        sheet.Cell(5, 1).Value = "Concepto";
        sheet.Cell(5, 2).Value = "Valor";
        StyleHeader(sheet.Range(5, 1, 5, 2));

        for (var i = 0; i < rows.Length; i++)
        {
            sheet.Cell(6 + i, 1).Value = rows[i].Label;
            WriteValue(sheet.Cell(6 + i, 2), rows[i].Value);
        }

        var methodRow = 6 + rows.Length + 2;
        sheet.Cell(methodRow, 1).Value = "Método de pago";
        sheet.Cell(methodRow, 2).Value = "Neto";
        StyleHeader(sheet.Range(methodRow, 1, methodRow, 2));
        var cursor = methodRow + 1;
        if (report.RevenueByMethod.Count == 0)
        {
            sheet.Cell(cursor, 1).Value = "Sin cobros en el periodo";
        }
        else
        {
            foreach (var method in report.RevenueByMethod)
            {
                sheet.Cell(cursor, 1).Value = ReportText.Method(method.Label);
                WriteMoney(sheet.Cell(cursor, 2), method.Amount);
                cursor++;
            }
        }

        cursor += 2;
        sheet.Cell(cursor, 1).Value = "Estado de la cita";
        sheet.Cell(cursor, 2).Value = "Citas";
        StyleHeader(sheet.Range(cursor, 1, cursor, 2));
        cursor++;
        foreach (var status in report.BookingsByStatus)
        {
            sheet.Cell(cursor, 1).Value = ReportText.BookingStatus(status.Label);
            sheet.Cell(cursor, 2).Value = status.Count;
            cursor++;
        }

        cursor += 1;
        sheet.Cell(cursor, 1).Value = "Día";
        sheet.Cell(cursor, 2).Value = "Citas";
        StyleHeader(sheet.Range(cursor, 1, cursor, 2));
        cursor++;
        foreach (var day in report.BookingsByWeekday)
        {
            sheet.Cell(cursor, 1).Value = ReportText.Weekday(day.Label);
            sheet.Cell(cursor, 2).Value = day.Count;
            cursor++;
        }

        sheet.Columns().AdjustToContents();
    }

    private static void WriteDaily(XLWorkbook workbook, FinancialReportDto report)
    {
        var sheet = workbook.Worksheets.Add("Por día");
        string[] headers = ["Fecha", "Bruto", "Reembolsos", "Neto", "Citas"];
        WriteHeaders(sheet, headers);
        for (var i = 0; i < report.Daily.Count; i++)
        {
            var row = report.Daily[i];
            var line = i + 2;
            sheet.Cell(line, 1).Value = row.Date;
            WriteMoney(sheet.Cell(line, 2), row.Gross);
            WriteMoney(sheet.Cell(line, 3), row.Refunds);
            WriteMoney(sheet.Cell(line, 4), row.Net);
            sheet.Cell(line, 5).Value = row.Bookings;
        }

        sheet.Columns().AdjustToContents();
    }

    private static void WriteServices(XLWorkbook workbook, FinancialReportDto report)
    {
        var sheet = workbook.Worksheets.Add("Servicios");
        WriteHeaders(sheet, ["Servicio", "Citas", "Neto"]);
        if (report.Services.Count == 0)
        {
            sheet.Cell(2, 1).Value = "Sin movimientos en el periodo";
        }
        else
        {
            for (var i = 0; i < report.Services.Count; i++)
            {
                var row = report.Services[i];
                sheet.Cell(i + 2, 1).Value = row.ServiceName;
                sheet.Cell(i + 2, 2).Value = row.Bookings;
                WriteMoney(sheet.Cell(i + 2, 3), row.Net);
            }
        }

        sheet.Columns().AdjustToContents();
    }

    private static void WriteMovements(XLWorkbook workbook, FinancialReportDto report)
    {
        var sheet = workbook.Worksheets.Add("Movimientos");
        WriteHeaders(sheet, [
            "Fecha", "Venta", "Cita", "Cliente", "Servicio", "Profesional",
            "Método", "Estado", "Importe", "Notas",
        ]);

        if (report.Movements.Count == 0)
        {
            sheet.Cell(2, 1).Value = "Sin movimientos en el periodo";
        }
        else
        {
            for (var i = 0; i < report.Movements.Count; i++)
            {
                var row = report.Movements[i];
                var line = i + 2;
                sheet.Cell(line, 1).Value = ReportText.When(row.PaidAt);
                sheet.Cell(line, 2).Value = row.SaleId;
                sheet.Cell(line, 3).Value = row.BookingId;
                sheet.Cell(line, 4).Value = row.CustomerName;
                sheet.Cell(line, 5).Value = row.ServiceName;
                sheet.Cell(line, 6).Value = row.StaffName;
                sheet.Cell(line, 7).Value = ReportText.Method(row.PaymentMethod);
                sheet.Cell(line, 8).Value = ReportText.SaleStatus(row.Status);
                WriteMoney(sheet.Cell(line, 9), row.Amount);
                sheet.Cell(line, 10).Value = row.Notes ?? "";
            }
        }

        sheet.Columns().AdjustToContents();
        sheet.SheetView.FreezeRows(1);
    }

    private static void SummaryBlock(IContainer container, FinancialReportDto report)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn();
                columns.RelativeColumn();
                columns.RelativeColumn();
                columns.RelativeColumn();
            });

            Metric(table, "Ingresos netos", ReportText.Money(report.NetRevenue));
            Metric(table, "Bruto", ReportText.Money(report.GrossRevenue));
            Metric(table, "Reembolsos", ReportText.Money(report.TotalRefunded));
            Metric(table, "Anulaciones", ReportText.Money(report.TotalVoided));
            Metric(table, "Cobros", report.PaymentCount.ToString());
            Metric(table, "Citas", report.TotalBookings.ToString());
            Metric(table, "Completadas", report.CompletedBookings.ToString());
            Metric(table, "Clientes nuevos", report.NewCustomers.ToString());
        });
    }

    private static void Metric(TableDescriptor table, string label, string value)
    {
        table.Cell().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(6f).Column(column =>
        {
            column.Item().Text(label).FontSize(8f).FontColor(Colors.Grey.Darken1);
            column.Item().Text(value).FontSize(12f).SemiBold();
        });
    }

    private static void DailyTable(IContainer container, FinancialReportDto report)
    {
        container.Column(column =>
        {
            column.Item().Text("Por día").FontSize(12f).SemiBold();
            column.Item().PaddingTop(4f).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2f);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.ConstantColumn(60f);
                });
                HeaderRow(table, ["Fecha", "Bruto", "Reembolsos", "Neto", "Citas"]);
                foreach (var row in report.Daily)
                {
                    TextCell(table, row.Date);
                    TextCell(table, ReportText.Money(row.Gross), alignRight: true);
                    TextCell(table, ReportText.Money(row.Refunds), alignRight: true);
                    TextCell(table, ReportText.Money(row.Net), alignRight: true);
                    TextCell(table, row.Bookings.ToString(), alignRight: true);
                }
            });
        });
    }

    private static void ServicesTable(IContainer container, FinancialReportDto report)
    {
        container.Column(column =>
        {
            column.Item().Text("Servicios").FontSize(12f).SemiBold();
            column.Item().PaddingTop(4f).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3f);
                    columns.ConstantColumn(70f);
                    columns.RelativeColumn();
                });
                HeaderRow(table, ["Servicio", "Citas", "Neto"]);
                if (report.Services.Count == 0)
                {
                    table.Cell().ColumnSpan(3u).Padding(4f).Text("Sin movimientos en el periodo.");
                    return;
                }

                foreach (var row in report.Services)
                {
                    TextCell(table, row.ServiceName);
                    TextCell(table, row.Bookings.ToString(), alignRight: true);
                    TextCell(table, ReportText.Money(row.Net), alignRight: true);
                }
            });
        });
    }

    private static void MovementsTable(IContainer container, FinancialReportDto report)
    {
        container.Column(column =>
        {
            column.Item().Text("Movimientos").FontSize(12f).SemiBold();
            column.Item().PaddingTop(4f).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2f);
                    columns.ConstantColumn(42f);
                    columns.RelativeColumn(2f);
                    columns.RelativeColumn(2f);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });
                HeaderRow(table, ["Fecha", "Venta", "Cliente", "Servicio", "Método", "Estado", "Importe"]);
                if (report.Movements.Count == 0)
                {
                    table.Cell().ColumnSpan(7u).Padding(4f).Text("Sin movimientos en el periodo.");
                    return;
                }

                foreach (var row in report.Movements)
                {
                    TextCell(table, ReportText.When(row.PaidAt));
                    TextCell(table, row.SaleId.ToString());
                    TextCell(table, row.CustomerName);
                    TextCell(table, row.ServiceName);
                    TextCell(table, ReportText.Method(row.PaymentMethod));
                    TextCell(table, ReportText.SaleStatus(row.Status));
                    TextCell(table, ReportText.Money(row.Amount), alignRight: true);
                }
            });
        });
    }

    private static void AmountTable(
        IContainer container,
        string title,
        string labelHeader,
        string valueHeader,
        IEnumerable<(string Label, string Value)> rows)
    {
        var list = rows.ToList();
        container.Column(column =>
        {
            column.Item().Text(title).FontSize(12f).SemiBold();
            column.Item().PaddingTop(4f).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2f);
                    columns.RelativeColumn();
                });
                HeaderRow(table, [labelHeader, valueHeader]);
                if (list.Count == 0)
                {
                    table.Cell().ColumnSpan(2u).Padding(4f).Text("Sin cobros en el periodo.");
                    return;
                }

                foreach (var row in list)
                {
                    TextCell(table, row.Label);
                    TextCell(table, row.Value, alignRight: true);
                }
            });
        });
    }

    private static void CountTable(
        IContainer container,
        string title,
        string labelHeader,
        IEnumerable<(string Label, int Count)> rows)
    {
        container.Column(column =>
        {
            column.Item().Text(title).FontSize(12f).SemiBold();
            column.Item().PaddingTop(4f).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2f);
                    columns.ConstantColumn(70f);
                });
                HeaderRow(table, [labelHeader, "Citas"]);
                foreach (var row in rows)
                {
                    TextCell(table, row.Label);
                    TextCell(table, row.Count.ToString(), alignRight: true);
                }
            });
        });
    }

    private static void HeaderRow(TableDescriptor table, string[] headers)
    {
        table.Header(header =>
        {
            foreach (var title in headers)
            {
                header.Cell().Background(Colors.Grey.Darken4).Padding(4f)
                    .Text(title).FontColor(Colors.White).FontSize(8f).SemiBold();
            }
        });
    }

    private static void TextCell(TableDescriptor table, string text, bool alignRight = false)
    {
        var cell = table.Cell().BorderBottom(0.4f).BorderColor(Colors.Grey.Lighten2).Padding(3f);
        var aligned = alignRight ? cell.AlignRight() : cell;
        aligned.Text(text).FontSize(8f);
    }

    private static string Period(FinancialReportDto report) =>
        $"Del {report.From:yyyy-MM-dd} al {report.To:yyyy-MM-dd}";

    private static void WriteHeaders(IXLWorksheet sheet, string[] headers)
    {
        for (var i = 0; i < headers.Length; i++)
            sheet.Cell(1, i + 1).Value = headers[i];
        StyleHeader(sheet.Range(1, 1, 1, headers.Length));
    }

    private static void StyleHeader(IXLRange range)
    {
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#111827");
        range.Style.Font.FontColor = XLColor.White;
    }

    private static void WriteValue(IXLCell cell, object value)
    {
        if (value is decimal amount)
            WriteMoney(cell, amount);
        else if (value is int count)
            cell.Value = count;
        else
            cell.Value = value.ToString() ?? "";
    }

    private static void WriteMoney(IXLCell cell, decimal amount)
    {
        cell.Value = (double)amount;
        cell.Style.NumberFormat.Format = "\"R\" #,##0.00";
    }
}
