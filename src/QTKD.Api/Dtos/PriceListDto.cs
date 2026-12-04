using System.ComponentModel.DataAnnotations;

namespace QTKD.Api.Dtos;

public record PriceItemDto(string ServiceCode, decimal UnitPrice);

public record PriceListDto(Guid Id, string Name, DateOnly EffectiveDate, IReadOnlyList<PriceItemDto> Items);

public class CreatePriceListRequest
{
    [Required, MaxLength(200)] public string? Name { get; set; }
    [Required] public DateOnly? EffectiveDate { get; set; }
}

public class AddPriceItemRequest
{
    [Required, MaxLength(50)] public string? ServiceCode { get; set; }

    /// <summary>Đơn giá hợp lệ: lớn hơn 0 (giả định, Phase 1 chưa nêu rõ). Kiểm tra trong PriceListService.</summary>
    [Required] public decimal? UnitPrice { get; set; }
}
