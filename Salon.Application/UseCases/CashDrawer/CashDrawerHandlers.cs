using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.CashDrawer;

public class CashDrawerSessionDto
{
    public int Id { get; set; }
    public int OpenedByStaffId { get; set; }
    public int? ClosedByStaffId { get; set; }
    public decimal OpeningFloat { get; set; }
    public decimal? ClosingAmount { get; set; }
    public decimal? ExpectedCash { get; set; }
    public decimal? Variance { get; set; }
    public string Status { get; set; } = default!;
    public DateTime OpenedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }
    public string? Notes { get; set; }
}

public class OpenCashDrawerCommand
{
    public int OpenedByStaffId { get; set; }
    public decimal OpeningFloat { get; set; }
    public string? Notes { get; set; }
}

public class CloseCashDrawerCommand
{
    public int SessionId { get; set; }
    public int ClosedByStaffId { get; set; }
    public decimal ClosingAmount { get; set; }
    public decimal ExpectedCash { get; set; }
    public string? Notes { get; set; }
}

public class OpenCashDrawerHandler
{
    private readonly ICashDrawerRepository _repo;
    public OpenCashDrawerHandler(ICashDrawerRepository repo) => _repo = repo;

    public async Task<CashDrawerSessionDto> Handle(OpenCashDrawerCommand command)
    {
        var open = await _repo.GetOpenSessionAsync();
        if (open is not null)
            throw new DomainException("A cash drawer session is already open.");

        var session = new CashDrawerSession(command.OpenedByStaffId, command.OpeningFloat, command.Notes);
        await _repo.AddAsync(session);
        return Map(session);
    }

    internal static CashDrawerSessionDto Map(CashDrawerSession s) => new()
    {
        Id = s.Id,
        OpenedByStaffId = s.OpenedByStaffId,
        ClosedByStaffId = s.ClosedByStaffId,
        OpeningFloat = s.OpeningFloat,
        ClosingAmount = s.ClosingAmount,
        ExpectedCash = s.ExpectedCash,
        Variance = s.Variance,
        Status = s.Status,
        OpenedAtUtc = s.OpenedAtUtc,
        ClosedAtUtc = s.ClosedAtUtc,
        Notes = s.Notes
    };
}

public class CloseCashDrawerHandler
{
    private readonly ICashDrawerRepository _repo;
    public CloseCashDrawerHandler(ICashDrawerRepository repo) => _repo = repo;

    public async Task<CashDrawerSessionDto> Handle(CloseCashDrawerCommand command)
    {
        var session = await _repo.GetByIdAsync(command.SessionId)
            ?? throw new NotFoundException("CashDrawerSession", command.SessionId);

        session.Close(command.ClosedByStaffId, command.ClosingAmount, command.ExpectedCash, command.Notes);
        await _repo.UpdateAsync(session);
        return OpenCashDrawerHandler.Map(session);
    }
}

public class GetCashDrawerSessionsHandler
{
    private readonly ICashDrawerRepository _repo;
    public GetCashDrawerSessionsHandler(ICashDrawerRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<CashDrawerSessionDto>> Handle()
        => (await _repo.GetRecentAsync()).Select(OpenCashDrawerHandler.Map).ToList();
}
