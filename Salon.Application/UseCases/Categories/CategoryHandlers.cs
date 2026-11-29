using Salon.Domain.Common;
using Salon.Domain.Entities;
using Salon.Domain.Interfaces;

namespace Salon.Application.UseCases.Categories;

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public class CreateCategoryCommand
{
    public string Name { get; set; } = default!;
    public string? Description { get; set; }
}

public class CreateCategoryHandler
{
    private readonly IServiceCategoryRepository _repo;
    public CreateCategoryHandler(IServiceCategoryRepository repo) => _repo = repo;

    public async Task<CategoryDto> Handle(CreateCategoryCommand command)
    {
        var category = new ServiceCategory(command.Name, command.Description);
        await _repo.AddAsync(category);
        return Map(category);
    }

    internal static CategoryDto Map(ServiceCategory c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        Description = c.Description,
        IsActive = c.IsActive
    };
}

public class GetCategoriesHandler
{
    private readonly IServiceCategoryRepository _repo;
    public GetCategoriesHandler(IServiceCategoryRepository repo) => _repo = repo;

    public async Task<IReadOnlyList<CategoryDto>> Handle()
        => (await _repo.GetAllAsync()).Select(CreateCategoryHandler.Map).ToList();
}
