using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Dtos;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/contracts")]
public class ContractsController(IContractService contracts) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ContractDto>> GetById(Guid id, CancellationToken ct)
    {
        var contract = await contracts.GetByIdAsync(id, ct);
        return contract is null ? NotFound() : Ok(contract);
    }
}
