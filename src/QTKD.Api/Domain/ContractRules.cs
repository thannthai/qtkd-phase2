namespace QTKD.Api.Domain;

public record RuleViolation(string Code, string Message);

/// <summary>
/// Các quy tắc nghiệp vụ hợp đồng, viết thành code thuần (không phụ thuộc database)
/// để unit test được ở tuần 07.
/// </summary>
public static class ContractRules
{
    /// <summary>CTR-01: chỉ được sửa hợp đồng ở Draft hoặc RevisionRequested.</summary>
    public static bool CanEdit(ContractStatus status) =>
        status is ContractStatus.Draft or ContractStatus.RevisionRequested;

    /// <summary>
    /// CTR-03: không được chuyển Draft thẳng sang Approved.
    /// Ở phiên bản này chỉ cho phép đúng một chuyển trạng thái: Draft -> PendingApproval (US03).
    /// </summary>
    public static bool CanTransition(ContractStatus from, ContractStatus to) =>
        from == ContractStatus.Draft && to == ContractStatus.PendingApproval;

    /// <summary>Khách hàng hợp lệ: tồn tại và đang Active.</summary>
    public static bool IsCustomerValid(Customer? customer) =>
        customer is { Status: CustomerStatus.Active };

    /// <summary>Thời hạn hiệu lực hợp lệ: ngày bắt đầu phải trước ngày kết thúc (giả định).</summary>
    public static bool AreDatesValid(DateOnly start, DateOnly end) => start < end;

    /// <summary>
    /// CTR-02: chỉ gửi khi Customer hợp lệ, thời hạn hiệu lực hợp lệ và đủ nội dung/tệp bắt buộc.
    /// Trả về TOÀN BỘ điều kiện chưa đạt (không dừng ở điều kiện đầu tiên); rỗng nghĩa là đạt.
    /// Danh sách nội dung/tệp bắt buộc là GIẢ ĐỊNH (Phase 1 chưa chốt): Content khác rỗng và có ít nhất 1 tệp đính kèm.
    /// </summary>
    public static IReadOnlyList<RuleViolation> CheckSubmissionRequirements(Contract contract)
    {
        var violations = new List<RuleViolation>();

        if (!IsCustomerValid(contract.Customer))
            violations.Add(new("CUSTOMER_INVALID", "Khách hàng không hợp lệ (không tồn tại hoặc không ở trạng thái Active)."));

        if (!AreDatesValid(contract.StartDate, contract.EndDate))
            violations.Add(new("DATES_INVALID", "Thời hạn hiệu lực không hợp lệ: ngày bắt đầu phải trước ngày kết thúc."));

        if (string.IsNullOrWhiteSpace(contract.Content))
            violations.Add(new("CONTENT_REQUIRED", "Thiếu nội dung hợp đồng bắt buộc."));

        if (contract.Attachments.Count == 0)
            violations.Add(new("ATTACHMENT_REQUIRED", "Thiếu tệp đính kèm bắt buộc (cần ít nhất 1 tệp)."));

        return violations;
    }
}
