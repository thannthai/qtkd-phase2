using Microsoft.EntityFrameworkCore;
using QTKD.Api.Common;
using QTKD.Api.Data;
using QTKD.Api.Domain;
using QTKD.Api.Dtos;

namespace QTKD.Api.Services;

public interface IContractService
{
    Task<IReadOnlyList<ContractDto>> GetAllAsync(CancellationToken ct);
    Task<ServiceResult<ContractDto>> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<ContractDto>> CreateAsync(CreateContractRequest request, CancellationToken ct);
    Task<ServiceResult<ContractDto>> UpdateAsync(Guid id, UpdateContractRequest request, CancellationToken ct);
    Task<ServiceResult<AttachmentDto>> AddAttachmentAsync(Guid id, AddAttachmentRequest request, CancellationToken ct);
    Task<ServiceResult<SubmitContractResponse>> SubmitAsync(Guid id, SubmitContractRequest? request, CancellationToken ct);
}

public class ContractService(QtkdDbContext db, TimeProvider clock) : IContractService
{
    private IQueryable<Contract> WithDetails() =>
        db.Contracts.Include(c => c.Customer).Include(c => c.Attachments).Include(c => c.Submission);

    public async Task<IReadOnlyList<ContractDto>> GetAllAsync(CancellationToken ct)
    {
        var list = await WithDetails().AsNoTracking().OrderBy(c => c.ContractNo).ToListAsync(ct);
        return list.Select(ContractMapper.ToDto).ToList();
    }

    public async Task<ServiceResult<ContractDto>> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var c = await WithDetails().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return c is null
            ? ServiceResult<ContractDto>.Fail(NotFound())
            : ServiceResult<ContractDto>.Ok(ContractMapper.ToDto(c));
    }

    // ---- Tạo mới: luôn ở trạng thái Draft ----
    public async Task<ServiceResult<ContractDto>> CreateAsync(CreateContractRequest request, CancellationToken ct)
    {
        var invalid = await ValidateBasicsAsync(request.ContractNo, request.CustomerId!.Value,
            request.StartDate!.Value, request.EndDate!.Value, excludeContractId: null, ct);
        if (invalid is not null) return ServiceResult<ContractDto>.Fail(invalid);

        var contract = new Contract
        {
            Id = Guid.NewGuid(),
            ContractNo = request.ContractNo!.Trim(),
            CustomerId = request.CustomerId.Value,
            StartDate = request.StartDate.Value,
            EndDate = request.EndDate.Value,
            Content = request.Content,
            Status = ContractStatus.Draft
        };
        db.Contracts.Add(contract);

        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (UniqueViolation.Is(ex))
        {
            return ServiceResult<ContractDto>.Fail(DuplicateContractNo());
        }

        return await GetByIdAsync(contract.Id, ct);
    }

    // ---- Cập nhật: CTR-01 ----
    public async Task<ServiceResult<ContractDto>> UpdateAsync(Guid id, UpdateContractRequest request, CancellationToken ct)
    {
        var contract = await db.Contracts.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contract is null) return ServiceResult<ContractDto>.Fail(NotFound());

        // CTR-01: chỉ sửa ở Draft hoặc RevisionRequested. Sai trạng thái -> từ chối, không đổi dữ liệu.
        if (!ContractRules.CanEdit(contract.Status))
            return ServiceResult<ContractDto>.Fail(EditNotAllowed(contract.Status));

        var invalid = await ValidateBasicsAsync(request.ContractNo, request.CustomerId!.Value,
            request.StartDate!.Value, request.EndDate!.Value, excludeContractId: id, ct);
        if (invalid is not null) return ServiceResult<ContractDto>.Fail(invalid);

        contract.ContractNo = request.ContractNo!.Trim();
        contract.CustomerId = request.CustomerId.Value;
        contract.StartDate = request.StartDate.Value;
        contract.EndDate = request.EndDate.Value;
        contract.Content = request.Content;

        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (UniqueViolation.Is(ex))
        {
            return ServiceResult<ContractDto>.Fail(DuplicateContractNo());
        }

        return await GetByIdAsync(id, ct);
    }

    // ---- Thêm tệp đính kèm (chỉ metadata): cũng là sửa hợp đồng nên chịu CTR-01 ----
    public async Task<ServiceResult<AttachmentDto>> AddAttachmentAsync(Guid id, AddAttachmentRequest request, CancellationToken ct)
    {
        var contract = await db.Contracts.SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contract is null) return ServiceResult<AttachmentDto>.Fail(NotFound());

        if (!ContractRules.CanEdit(contract.Status))
            return ServiceResult<AttachmentDto>.Fail(EditNotAllowed(contract.Status));

        var fileName = request.FileName?.Trim();
        if (string.IsNullOrEmpty(fileName))
            return ServiceResult<AttachmentDto>.Fail(ApiError.Validation("Tên tệp là bắt buộc."));

        var attachment = new ContractAttachment { Id = Guid.NewGuid(), ContractId = id, FileName = fileName };
        db.ContractAttachments.Add(attachment);
        await db.SaveChangesAsync(ct);
        return ServiceResult<AttachmentDto>.Ok(new AttachmentDto(attachment.Id, attachment.FileName));
    }

    // ---- US03: gửi hợp đồng trình duyệt ----
    public async Task<ServiceResult<SubmitContractResponse>> SubmitAsync(Guid id, SubmitContractRequest? request, CancellationToken ct)
    {
        var contract = await db.Contracts
            .Include(c => c.Customer).Include(c => c.Attachments)
            .SingleOrDefaultAsync(c => c.Id == id, ct);
        if (contract is null) return ServiceResult<SubmitContractResponse>.Fail(NotFound());

        // AC02 + CTR-03: chỉ Draft mới được chuyển sang PendingApproval; mọi chuyển khác (vd. Draft -> Approved) bị chặn.
        // Gửi lần 2 cũng rơi vào đây vì hợp đồng đã là PendingApproval -> không xử lý thêm.
        if (!ContractRules.CanTransition(contract.Status, ContractStatus.PendingApproval))
            return ServiceResult<SubmitContractResponse>.Fail(ApiError.Conflict("INVALID_STATE",
                $"Không thể gửi trình duyệt khi hợp đồng đang ở trạng thái {contract.Status}; chỉ hợp đồng Draft mới được gửi."));

        // AC03 + CTR-02: trả đủ danh sách điều kiện chưa đạt, hợp đồng giữ nguyên.
        var violations = ContractRules.CheckSubmissionRequirements(contract);
        if (violations.Count > 0)
            return ServiceResult<SubmitContractResponse>.Fail(new ApiError(400, "CTR-02",
                "Hợp đồng chưa đủ điều kiện gửi trình duyệt.", violations));

        // AC04: đổi trạng thái + tạo phiên phê duyệt (mô phỏng) trong cùng một lần lưu (một transaction).
        var submission = new ContractSubmission
        {
            Id = Guid.NewGuid(),
            ContractId = contract.Id,
            SubmittedAt = clock.GetUtcNow(),
            Comment = request?.Comment
        };
        contract.Status = ContractStatus.PendingApproval;
        db.ContractSubmissions.Add(submission);

        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (UniqueViolation.Is(ex))
        {
            // AC05: hai yêu cầu đồng thời cùng qua bước kiểm tra Draft; unique ContractId chỉ cho một bên thành công.
            return ServiceResult<SubmitContractResponse>.Fail(ApiError.Conflict("DUPLICATE_SUBMISSION",
                "Hợp đồng đã được gửi trình duyệt; không tạo thêm phiên phê duyệt."));
        }

        return ServiceResult<SubmitContractResponse>.Ok(
            new SubmitContractResponse(contract.Id, contract.Status.ToString(), submission.Id));
    }

    // ---- helpers ----
    private async Task<ApiError?> ValidateBasicsAsync(string? contractNo, Guid customerId, DateOnly start, DateOnly end,
        Guid? excludeContractId, CancellationToken ct)
    {
        var errors = new List<RuleViolation>();

        if (string.IsNullOrWhiteSpace(contractNo))
            errors.Add(new("CONTRACT_NO_REQUIRED", "Số hợp đồng là bắt buộc."));

        if (!ContractRules.AreDatesValid(start, end))
            errors.Add(new("DATES_INVALID", "Thời hạn hiệu lực không hợp lệ: ngày bắt đầu phải trước ngày kết thúc."));

        var customer = await db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.Id == customerId, ct);
        if (!ContractRules.IsCustomerValid(customer))
            errors.Add(new("CUSTOMER_INVALID", "Khách hàng không tồn tại hoặc không ở trạng thái Active."));

        if (errors.Count > 0)
            return ApiError.Validation("Dữ liệu hợp đồng không hợp lệ.", errors);

        var no = contractNo!.Trim();
        var duplicate = await db.Contracts.AnyAsync(c => c.ContractNo == no && c.Id != excludeContractId, ct);
        return duplicate ? DuplicateContractNo() : null;
    }

    private static ApiError NotFound() => ApiError.NotFound("Không tìm thấy hợp đồng.");

    private static ApiError DuplicateContractNo() =>
        ApiError.Conflict("DUPLICATE_CONTRACT_NO", "Số hợp đồng đã tồn tại.");

    private static ApiError EditNotAllowed(ContractStatus status) =>
        ApiError.Conflict("CTR-01",
            $"Không được sửa hợp đồng ở trạng thái {status}; chỉ sửa khi Draft hoặc RevisionRequested.");
}
