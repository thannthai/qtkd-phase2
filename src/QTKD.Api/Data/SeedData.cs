using Microsoft.EntityFrameworkCore;
using QTKD.Api.Domain;

namespace QTKD.Api.Data;

/// <summary>
/// Dữ liệu mẫu cho tuần 05 (đi kèm migration). Các mã dịch vụ và đơn giá chỉ là dữ liệu minh họa,
/// không phải yêu cầu nghiệp vụ chính thức.
/// </summary>
public static class SeedData
{
    public static readonly Guid MinhPhatId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SongHongId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid ContractDraftId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid PriceListId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    public static void Apply(ModelBuilder b)
    {
        b.Entity<Customer>().HasData(
            new Customer { Id = MinhPhatId, Name = "Công ty Minh Phát", Status = CustomerStatus.Active },
            new Customer { Id = SongHongId, Name = "Công ty Sông Hồng", Status = CustomerStatus.Active });

        b.Entity<Contract>().HasData(
            new Contract
            {
                Id = ContractDraftId,
                ContractNo = "HD-2026-018",
                CustomerId = MinhPhatId,
                StartDate = new DateOnly(2026, 10, 1),
                EndDate = new DateOnly(2027, 9, 30),
                Status = ContractStatus.Draft
            });

        b.Entity<PriceList>().HasData(
            new PriceList { Id = PriceListId, Name = "Bảng giá dịch vụ cảng 2026", EffectiveDate = new DateOnly(2026, 10, 1) });

        b.Entity<PriceItem>().HasData(
            new PriceItem { PriceListId = PriceListId, ServiceCode = "PORT-HANDLING", UnitPrice = 150000m },
            new PriceItem { PriceListId = PriceListId, ServiceCode = "PORT-STORAGE", UnitPrice = 45000m });
    }
}
