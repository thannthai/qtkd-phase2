using Microsoft.EntityFrameworkCore;
using QTKD.Api.Common;
using QTKD.Api.Data;
using QTKD.Api.Domain;
using QTKD.Api.Dtos;

namespace QTKD.Api.Services;

public interface IPriceListService
{
    Task<IReadOnlyList<PriceListDto>> GetAllAsync(CancellationToken ct);
    Task<ServiceResult<PriceListDto>> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<PriceListDto>> CreateAsync(CreatePriceListRequest request, CancellationToken ct);
    Task<ServiceResult<IReadOnlyList<PriceItemDto>>> GetItemsAsync(Guid priceListId, CancellationToken ct);
    Task<ServiceResult<PriceItemDto>> AddItemAsync(Guid priceListId, AddPriceItemRequest request, CancellationToken ct);
}

public class PriceListService(QtkdDbContext db) : IPriceListService
{
    private static PriceListDto ToDto(PriceList p) => new(p.Id, p.Name, p.EffectiveDate,
        p.Items.OrderBy(i => i.ServiceCode).Select(i => new PriceItemDto(i.ServiceCode, i.UnitPrice)).ToList());

    public async Task<IReadOnlyList<PriceListDto>> GetAllAsync(CancellationToken ct)
    {
        var lists = await db.PriceLists.Include(p => p.Items).AsNoTracking().OrderBy(p => p.Name).ToListAsync(ct);
        return lists.Select(ToDto).ToList();
    }

    public async Task<ServiceResult<PriceListDto>> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var p = await db.PriceLists.Include(x => x.Items).AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return p is null
            ? ServiceResult<PriceListDto>.Fail(NotFound())
            : ServiceResult<PriceListDto>.Ok(ToDto(p));
    }

    public async Task<ServiceResult<PriceListDto>> CreateAsync(CreatePriceListRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrEmpty(name))
            return ServiceResult<PriceListDto>.Fail(ApiError.Validation("Tên bảng giá là bắt buộc."));

        var list = new PriceList { Id = Guid.NewGuid(), Name = name, EffectiveDate = request.EffectiveDate!.Value };
        db.PriceLists.Add(list);
        await db.SaveChangesAsync(ct);
        return ServiceResult<PriceListDto>.Ok(ToDto(list));
    }

    public async Task<ServiceResult<IReadOnlyList<PriceItemDto>>> GetItemsAsync(Guid priceListId, CancellationToken ct)
    {
        if (!await db.PriceLists.AnyAsync(p => p.Id == priceListId, ct))
            return ServiceResult<IReadOnlyList<PriceItemDto>>.Fail(NotFound());

        var items = await db.PriceItems.AsNoTracking()
            .Where(i => i.PriceListId == priceListId)
            .OrderBy(i => i.ServiceCode)
            .Select(i => new PriceItemDto(i.ServiceCode, i.UnitPrice))
            .ToListAsync(ct);
        return ServiceResult<IReadOnlyList<PriceItemDto>>.Ok(items);
    }

    public async Task<ServiceResult<PriceItemDto>> AddItemAsync(Guid priceListId, AddPriceItemRequest request, CancellationToken ct)
    {
        // Liên kết PriceItem–PriceList đúng: bảng giá phải tồn tại.
        if (!await db.PriceLists.AnyAsync(p => p.Id == priceListId, ct))
            return ServiceResult<PriceItemDto>.Fail(NotFound());

        var code = request.ServiceCode?.Trim();
        if (string.IsNullOrEmpty(code))
            return ServiceResult<PriceItemDto>.Fail(ApiError.Validation("Mã dịch vụ là bắt buộc."));

        // Đơn giá hợp lệ: > 0 (giả định) và vừa độ chính xác numeric(18,2) của cột UnitPrice.
        if (request.UnitPrice!.Value <= 0 || request.UnitPrice.Value >= 1_000_000_000_000_000m)
            return ServiceResult<PriceItemDto>.Fail(ApiError.Validation("Đơn giá không hợp lệ.",
                new[] { new RuleViolation("UNIT_PRICE_INVALID", "Đơn giá phải lớn hơn 0.") }));

        var item = new PriceItem { PriceListId = priceListId, ServiceCode = code, UnitPrice = request.UnitPrice!.Value };
        db.PriceItems.Add(item);

        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (UniqueViolation.Is(ex))
        {
            return ServiceResult<PriceItemDto>.Fail(ApiError.Conflict("DUPLICATE_SERVICE_CODE",
                "Mã dịch vụ đã có trong bảng giá này."));
        }

        return ServiceResult<PriceItemDto>.Ok(new PriceItemDto(item.ServiceCode, item.UnitPrice));
    }

    private static ApiError NotFound() => ApiError.NotFound("Không tìm thấy bảng giá.");
}
