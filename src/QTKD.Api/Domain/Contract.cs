namespace QTKD.Api.Domain;

public class Contract
{
    public Guid Id { get; set; }
    public string ContractNo { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.Draft;

    /// <summary>Nội dung hợp đồng (tab "Nội dung hợp đồng" ở prototype). Giả định cho CTR-02.</summary>
    public string? Content { get; set; }

    public Customer Customer { get; set; } = null!;
    public List<ContractAttachment> Attachments { get; set; } = new();

    /// <summary>Bản ghi mô phỏng phiên phê duyệt, có khi hợp đồng đã được gửi trình duyệt.</summary>
    public ContractSubmission? Submission { get; set; }
}
