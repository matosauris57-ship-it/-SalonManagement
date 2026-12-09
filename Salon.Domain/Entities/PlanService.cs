namespace Salon.Domain.Entities;

/// <summary>Service included in a plan. The plan price is independent of each service price.</summary>
public class PlanService
{
    public int PlanId { get; private set; }
    public int ServiceId { get; private set; }
    public Plan? Plan { get; private set; }

    private PlanService() { }

    public PlanService(int serviceId)
    {
        ServiceId = serviceId;
    }
}
