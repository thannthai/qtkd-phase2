using System.ComponentModel.DataAnnotations;
using QTKD.Api.Domain;

namespace QTKD.Api.Dtos;

public record AttachmentDto(Guid Id, string FileName);

public record ContractDto(
    Guid Id,
    string ContractNo,
    Guid CustomerId,
    string CustomerName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    string? Content,
    IReadOnlyList<AttachmentDto> Attachments,
    Guid? SubmissionId);

public class CreateContractRequest
{
    [Required, MaxLength(50)] public string? ContractNo { get; set; }
    [Required] public Guid? CustomerId { get; set; }
    [Required] public DateOnly? StartDate { get; set; }
    [Required] public DateOnly? EndDate { get; set; }
    [MaxLength(10000)] public string? Content { get; set; }
}

/// <summary>Không có trường Status: trạng thái chỉ đổi qua các hành động nghiệp vụ (vd. submit), không sửa trực tiếp.</summary>
public class UpdateContractRequest
{
    [Required, MaxLength(50)] public string? ContractNo { get; set; }
    [Required] public Guid? CustomerId { get; set; }
    [Required] public DateOnly? StartDate { get; set; }
    [Required] public DateOnly? EndDate { get; set; }
    [MaxLength(10000)] public string? Content { get; set; }
}

public class AddAttachmentRequest
{
    [Required, MaxLength(260)] public string? FileName { get; set; }
}

public class SubmitContractRequest
{
    [MaxLength(1000)] public string? Comment { get; set; }
}

public record SubmitContractResponse(Guid ContractId, string Status, Guid SubmissionId);

public static class ContractMapper
{
    /// <summary>Cần nạp sẵn Customer, Attachments, Submission.</summary>
    public static ContractDto ToDto(Contract c) => new(
        c.Id, c.ContractNo, c.CustomerId, c.Customer.Name, c.StartDate, c.EndDate,
        c.Status.ToString(), c.Content,
        c.Attachments.OrderBy(a => a.FileName).Select(a => new AttachmentDto(a.Id, a.FileName)).ToList(),
        c.Submission?.Id);
}
