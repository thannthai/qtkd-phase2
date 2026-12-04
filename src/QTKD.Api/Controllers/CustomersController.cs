using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Dtos;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[Route("api/customers")]
public class CustomersController(ICustomerService customers) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CustomerDto>>> GetAll(CancellationToken ct) =>
        Ok(await customers.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var r = await customers.GetByIdAsync(id, ct);
        return r.IsSuccess ? Ok(r.Value) : Fail(r.Error!);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateCustomerRequest request, CancellationToken ct)
    {
        var r = await customers.CreateAsync(request, ct);
        return r.IsSuccess ? CreatedAtAction(nameof(GetById), new { id = r.Value!.Id }, r.Value) : Fail(r.Error!);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateCustomerRequest request, CancellationToken ct)
    {
        var r = await customers.UpdateAsync(id, request, ct);
        return r.IsSuccess ? Ok(r.Value) : Fail(r.Error!);
    }
}
