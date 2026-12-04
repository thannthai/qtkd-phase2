namespace QTKD.Api.Domain;

/// <summary>Chỉ lưu tên tệp (metadata), chưa upload tệp thật. Giả định cho CTR-02.</summary>
public class ContractAttachment
{
    public Guid Id { get; set; }
    public Guid ContractId { get; set; }
    public string FileName { get; set; } = string.Empty;

    public Contract Contract { get; set; } = null!;
}
