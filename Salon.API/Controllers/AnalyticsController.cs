using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.API.Authorization;
using Salon.Application.Auth;
using Salon.Application.Reports;
using Salon.Application.UseCases.Analytics;
using Salon.Application.UseCases.Reports;

namespace Salon.API.Controllers;

[ApiController]
[Route("api/analytics")]
[Authorize]
public class AnalyticsController : ControllerBase
{
    private readonly GetDashboardAnalyticsHandler _handler;
    private readonly GetFinancialReportHandler _report;
    private readonly IFinancialReportDocument _document;

    public AnalyticsController(
        GetDashboardAnalyticsHandler handler,
        GetFinancialReportHandler report,
        IFinancialReportDocument document)
    {
        _handler = handler;
        _report = report;
        _document = document;
    }

    /// <summary>
    /// Returns all chart data for the dashboard.
    /// Defaults to the last 30 days if no dates provided.
    /// </summary>
    [HttpGet("dashboard")]
    [RequirePermission("informes.ver")]
    public async Task<IActionResult> GetDashboard(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        var toDate = to ?? DateTime.UtcNow;
        var fromDate = from ?? toDate.AddDays(-30);

        var result = await _handler.Handle(fromDate, toDate);
        return Ok(result);
    }

    /// <summary>
    /// Downloads the financial report for the period as PDF or Excel.
    /// </summary>
    [HttpGet("financial")]
    [RequirePermission("informes.ver", "ventas.ver")]
    public async Task<IActionResult> ExportFinancial(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string format = "xlsx")
    {
        if (from is null || to is null)
            return BadRequest(new { error = "Indica el periodo (desde y hasta)." });
        if (to.Value.Date < from.Value.Date)
            return BadRequest(new { error = "La fecha final no puede ser anterior a la inicial." });
        if ((to.Value.Date - from.Value.Date).TotalDays > 366)
            return BadRequest(new { error = "El periodo no puede superar un año." });

        var report = await _report.Handle(from.Value, to.Value);
        var kind = format.Trim().ToLowerInvariant();
        byte[] bytes;
        string contentType;
        string extension;

        if (kind is "pdf")
        {
            bytes = _document.WritePdf(report);
            contentType = "application/pdf";
            extension = "pdf";
        }
        else if (kind is "xlsx" or "excel")
        {
            bytes = _document.WriteExcel(report);
            contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            extension = "xlsx";
        }
        else
        {
            return BadRequest(new { error = "El formato tiene que ser pdf o xlsx." });
        }

        var fileName = $"informe-{report.From:yyyyMMdd}-{report.To:yyyyMMdd}.{extension}";
        return File(bytes, contentType, fileName);
    }
}