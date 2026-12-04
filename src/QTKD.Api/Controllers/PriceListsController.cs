using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Dtos;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[Route("api/pricelists")]
public class PriceListsController(IPriceListService priceLists) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PriceListDto>>> GetAll(CancellationToken ct) =>
        Ok(await priceLists.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var r = await priceLists.GetByIdAsync(id, ct);
        return r.IsSuccess ? Ok(r.Value) : Fail(r.Error!);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreatePriceListRequest request, CancellationToken ct)
    {
        var r = await priceLists.CreateAsync(request, ct);
        return r.IsSuccess ? CreatedAtAction(nameof(GetById), new { id = r.Value!.Id }, r.Value) : Fail(r.Error!);
    }

    [HttpGet("{id:guid}/items")]
    public async Task<IActionResult> GetItems(Guid id, CancellationToken ct)
    {
        var r = await priceLists.GetItemsAsync(id, ct);
        return r.IsSuccess ? Ok(r.Value) : Fail(r.Error!);
    }

    [HttpPost("{id:guid}/items")]
    public async Task<IActionResult> AddItem(Guid id, AddPriceItemRequest request, CancellationToken ct)
    {
        var r = await priceLists.AddItemAsync(id, request, ct);
        return r.IsSuccess ? StatusCode(StatusCodes.Status201Created, r.Value) : Fail(r.Error!);
    }
}
