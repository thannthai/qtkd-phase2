using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Dtos;
using QTKD.Api.Services;

namespace QTKD.Api.Controllers;

[Route("api/contracts")]
public class ContractsController(IContractService contracts) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ContractDto>>> GetAll(CancellationToken ct) =>
        Ok(await contracts.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var r = await contracts.GetByIdAsync(id, ct);
        return r.IsSuccess ? Ok(r.Value) : Fail(r.Error!);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateContractRequest request, CancellationToken ct)
    {
        var r = await contracts.CreateAsync(request, ct);
        return r.IsSuccess ? CreatedAtAction(nameof(GetById), new { id = r.Value!.Id }, r.Value) : Fail(r.Error!);
    }

    /// <summary>CTR-01: chỉ sửa được khi Draft hoặc RevisionRequested.</summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateContractRequest request, CancellationToken ct)
    {
        var r = await contracts.UpdateAsync(id, request, ct);
        return r.IsSuccess ? Ok(r.Value) : Fail(r.Error!);
    }

    /// <summary>Thêm tệp đính kèm (chỉ lưu tên tệp). Cũng chịu CTR-01.</summary>
    [HttpPost("{id:guid}/attachments")]
    public async Task<IActionResult> AddAttachment(Guid id, AddAttachmentRequest request, CancellationToken ct)
    {
        var r = await contracts.AddAttachmentAsync(id, request, ct);
        return r.IsSuccess ? StatusCode(StatusCodes.Status201Created, r.Value) : Fail(r.Error!);
    }

    /// <summary>US03: gửi hợp đồng trình duyệt (CTR-02, CTR-03).</summary>
    [HttpPost("{id:guid}/submit")]
    public async Task<IActionResult> Submit(Guid id, [FromBody] SubmitContractRequest? request, CancellationToken ct)
    {
        var r = await contracts.SubmitAsync(id, request, ct);
        return r.IsSuccess ? Ok(r.Value) : Fail(r.Error!);
    }
}
