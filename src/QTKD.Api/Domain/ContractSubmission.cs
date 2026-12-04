namespace QTKD.Api.Domain;

/// <summary>
/// Mô phỏng "phiên phê duyệt" khi gửi trình duyệt (Approval đầy đủ chưa nằm trong phạm vi Phase 2).
/// Mỗi hợp đồng chỉ có tối đa một bản ghi (unique ContractId) nên gửi lặp không tạo thêm phiên.
/// </summary>
public class ContractSubmission
{
    public Guid Id { get; set; }
    public Guid ContractId { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public string? Comment { get; set; }

    public Contract Contract { get; set; } = null!;
}
