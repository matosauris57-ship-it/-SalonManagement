using FluentAssertions;
using Salon.Domain.Common;
using Salon.Domain.Entities;

namespace Salon.Tests.Plans;

public class PlanTests
{
    [Fact]
    public void Create_RequiresNamePriceAndServices()
    {
        var act = () => new Plan("  ", 10m, "", [1]);
        act.Should().Throw<DomainException>();

        var negative = () => new Plan("Corte y color", -1m, "", [1]);
        negative.Should().Throw<DomainException>();

        var empty = () => new Plan("Corte y color", 50m, "", []);
        empty.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_KeepsPriceAndIncludedServices()
    {
        var plan = new Plan("Paquete novia", 1200m, "Peinado y maquillaje", [3, 8]);

        plan.Name.Should().Be("Paquete novia");
        plan.Price.Should().Be(1200m);
        plan.Status.Should().Be("Active");
        plan.Services.Select(s => s.ServiceId).Should().Equal(3, 8);
    }

    [Fact]
    public void Update_ReplacesServicesAndRejectsDuplicates()
    {
        var plan = new Plan("Básico", 100m, "", [1, 2]);
        plan.Update("Básico plus", 150m, "Con tratamiento", "Inactive", [2, 4]);

        plan.Price.Should().Be(150m);
        plan.Status.Should().Be("Inactive");
        plan.Services.Select(s => s.ServiceId).Should().Equal(2, 4);

        var duplicate = () => plan.Update("Básico plus", 150m, "", "Active", [2, 2]);
        duplicate.Should().Throw<DomainException>();
    }
}
