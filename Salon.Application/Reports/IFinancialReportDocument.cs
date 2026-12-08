using Salon.Application.DTOs.Reports;

namespace Salon.Application.Reports;

/// <summary>Turns a financial report into a downloadable file.</summary>
public interface IFinancialReportDocument
{
    byte[] WriteExcel(FinancialReportDto report);
    byte[] WritePdf(FinancialReportDto report);
}
