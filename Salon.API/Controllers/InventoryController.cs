using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salon.Application.Auth;
using Salon.Application.UseCases.CashDrawer;
using Salon.Application.UseCases.Categories;
using Salon.Application.UseCases.Inventory;

namespace Salon.API.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class InventoryController : ControllerBase
{
    private readonly CreateProductHandler _createProduct;
    private readonly GetProductsHandler _getProducts;
    private readonly AdjustStockHandler _adjustStock;
    private readonly CreateCategoryHandler _createCategory;
    private readonly GetCategoriesHandler _getCategories;
    private readonly OpenCashDrawerHandler _openCash;
    private readonly CloseCashDrawerHandler _closeCash;
    private readonly GetCashDrawerSessionsHandler _getCashSessions;

    public InventoryController(
        CreateProductHandler createProduct,
        GetProductsHandler getProducts,
        AdjustStockHandler adjustStock,
        CreateCategoryHandler createCategory,
        GetCategoriesHandler getCategories,
        OpenCashDrawerHandler openCash,
        CloseCashDrawerHandler closeCash,
        GetCashDrawerSessionsHandler getCashSessions)
    {
        _createProduct = createProduct;
        _getProducts = getProducts;
        _adjustStock = adjustStock;
        _createCategory = createCategory;
        _getCategories = getCategories;
        _openCash = openCash;
        _closeCash = closeCash;
        _getCashSessions = getCashSessions;
    }

    [HttpGet("products")]
    [Authorize(Policy = AuthorizationPolicies.OwnerOrReception)]
    public async Task<IActionResult> GetProducts() => Ok(await _getProducts.Handle());

    [HttpPost("products")]
    [Authorize(Policy = AuthorizationPolicies.OwnerOnly)]
    public async Task<IActionResult> CreateProduct([FromBody] CreateProductCommand command)
        => Created("", await _createProduct.Handle(command));

    [HttpPost("products/{id:int}/stock")]
    [Authorize(Policy = AuthorizationPolicies.OwnerOrReception)]
    public async Task<IActionResult> AdjustStock(int id, [FromBody] AdjustStockCommand command)
    {
        command.ProductId = id;
        return Ok(await _adjustStock.Handle(command));
    }

    [HttpGet("categories")]
    [Authorize(Policy = AuthorizationPolicies.OwnerOrReception)]
    public async Task<IActionResult> GetCategories() => Ok(await _getCategories.Handle());

    [HttpPost("categories")]
    [Authorize(Policy = AuthorizationPolicies.OwnerOnly)]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryCommand command)
        => Created("", await _createCategory.Handle(command));

    [HttpGet("cash-drawer")]
    [Authorize(Policy = AuthorizationPolicies.OwnerOnly)]
    public async Task<IActionResult> GetCashSessions() => Ok(await _getCashSessions.Handle());

    [HttpPost("cash-drawer/open")]
    [Authorize(Policy = AuthorizationPolicies.OwnerOrReception)]
    public async Task<IActionResult> OpenCash([FromBody] OpenCashDrawerCommand command)
        => Created("", await _openCash.Handle(command));

    [HttpPost("cash-drawer/{id:int}/close")]
    [Authorize(Policy = AuthorizationPolicies.OwnerOrReception)]
    public async Task<IActionResult> CloseCash(int id, [FromBody] CloseCashDrawerCommand command)
    {
        command.SessionId = id;
        return Ok(await _closeCash.Handle(command));
    }
}
