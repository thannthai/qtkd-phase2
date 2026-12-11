using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.Dtos;
using QTKD.IntegrationTests.Infrastructure;

namespace QTKD.IntegrationTests.Tests;

public class PricingTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    private async Task<PriceListDto> CreatePriceListAsync()
    {
        var res = await PostAsync("/api/pricelists", new CreatePriceListRequest { Name = Unique("BG"), EffectiveDate = new DateOnly(2027, 1, 1) });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return await ReadAsync<PriceListDto>(res);
    }

    [Fact]
    public async Task Tao_PriceList_them_PriceItem_va_doc_lai_dung_lien_ket()
    {
        var list = await CreatePriceListAsync();

        var add = await PostAsync($"/api/pricelists/{list.Id}/items", new AddPriceItemRequest { ServiceCode = "PORT-HANDLING", UnitPrice = 150000 });
        Assert.Equal(HttpStatusCode.Created, add.StatusCode);

        var items = await ReadAsync<List<PriceItemDto>>(await Client.GetAsync($"/api/pricelists/{list.Id}/items"));
        var item = Assert.Single(items);
        Assert.Equal("PORT-HANDLING", item.ServiceCode);
        Assert.Equal(150000m, item.UnitPrice);

        var row = await Fixture.QueryDbAsync(db => db.PriceItems.AsNoTracking().SingleAsync(i => i.PriceListId == list.Id));
        Assert.Equal("PORT-HANDLING", row.ServiceCode);
    }

    [Fact]
    public async Task Don_gia_thap_phan_duoc_chap_nhan_khong_phu_thuoc_locale_may()
    {
        // Hồi quy: tuần 06 từng trả 500 vì [Range(typeof(decimal), "0.01", ...)] parse chuỗi theo locale của máy.
        var list = await CreatePriceListAsync();

        var res = await Client.PostAsync($"/api/pricelists/{list.Id}/items",
            new StringContent("{\"serviceCode\":\"SVC-DEC\",\"unitPrice\":150000.5}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var row = await Fixture.QueryDbAsync(db => db.PriceItems.AsNoTracking().SingleAsync(i => i.PriceListId == list.Id));
        Assert.Equal(150000.50m, row.UnitPrice);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Don_gia_khong_duong_bi_tu_choi_400_khong_phai_500(decimal price)
    {
        var list = await CreatePriceListAsync();

        var res = await PostAsync($"/api/pricelists/{list.Id}/items", new AddPriceItemRequest { ServiceCode = "SVC-BAD", UnitPrice = price });

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains((await ReadErrorAsync(res)).Errors!, e => e.Code == "UNIT_PRICE_INVALID");
        Assert.Empty(await Fixture.QueryDbAsync(db => db.PriceItems.AsNoTracking().Where(i => i.PriceListId == list.Id).ToListAsync()));
    }

    [Fact]
    public async Task Trung_ma_dich_vu_trong_cung_bang_gia_tra_409_va_khong_doi_gia_cu()
    {
        var list = await CreatePriceListAsync();
        await PostAsync($"/api/pricelists/{list.Id}/items", new AddPriceItemRequest { ServiceCode = "DUP", UnitPrice = 100 });

        var res = await PostAsync($"/api/pricelists/{list.Id}/items", new AddPriceItemRequest { ServiceCode = "DUP", UnitPrice = 999 });

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("DUPLICATE_SERVICE_CODE", (await ReadErrorAsync(res)).Code);
        var row = await Fixture.QueryDbAsync(db => db.PriceItems.AsNoTracking().SingleAsync(i => i.PriceListId == list.Id));
        Assert.Equal(100m, row.UnitPrice);
    }

    [Fact]
    public async Task Them_PriceItem_vao_bang_gia_khong_ton_tai_tra_404()
    {
        var res = await PostAsync($"/api/pricelists/{Guid.NewGuid()}/items", new AddPriceItemRequest { ServiceCode = "X", UnitPrice = 1 });
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Equal("NOT_FOUND", (await ReadErrorAsync(res)).Code);
    }
}
