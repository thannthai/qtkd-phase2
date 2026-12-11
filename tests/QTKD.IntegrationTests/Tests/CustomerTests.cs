using System.Net;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.Domain;
using QTKD.Api.Dtos;
using QTKD.IntegrationTests.Infrastructure;

namespace QTKD.IntegrationTests.Tests;

public class CustomerTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    [Fact, Trait("TC", "TC01")]
    public async Task TC01_Tao_Customer_hop_le_tao_duoc_va_doc_lai_tu_DB()
    {
        var name = Unique("Công ty TC01");

        // HTTP status + nội dung trả về
        var res = await PostAsync("/api/customers", new CreateCustomerRequest { Name = name });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = await ReadAsync<CustomerDto>(res);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(name, created.Name);
        Assert.Equal("Active", created.Status);
        Assert.NotNull(res.Headers.Location);

        // đọc lại qua API
        var get = await Client.GetAsync($"/api/customers/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(name, (await ReadAsync<CustomerDto>(get)).Name);

        // dữ liệu thật sự có trong database
        var row = await Fixture.QueryDbAsync(db => db.Customers.AsNoTracking().SingleAsync(c => c.Id == created.Id));
        Assert.Equal(name, row.Name);
        Assert.Equal(CustomerStatus.Active, row.Status);
    }

    [Theory, Trait("TC", "TC02")]
    [InlineData("{\"name\":\"\"}")]
    [InlineData("{\"name\":\"   \"}")]
    [InlineData("{}")]
    public async Task TC02_Tao_Customer_thieu_ten_bi_tu_choi_co_thong_bao_loi_va_khong_luu_DB(string body)
    {
        var before = await Fixture.QueryDbAsync(db => db.Customers.CountAsync());

        var res = await Client.PostAsync("/api/customers", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var error = await ReadErrorAsync(res);
        Assert.Equal("VALIDATION_FAILED", error.Code);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));

        // không có bản ghi mới nào trong database (các test cùng collection chạy tuần tự nên so sánh số lượng là an toàn)
        var after = await Fixture.QueryDbAsync(db => db.Customers.CountAsync());
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Tao_Customer_ten_dai_qua_200_ky_tu_bi_tu_choi()
    {
        var res = await PostAsync("/api/customers", new CreateCustomerRequest { Name = new string('A', 201) });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", (await ReadErrorAsync(res)).Code);
    }

    [Fact]
    public async Task Status_khong_hop_le_bi_tu_choi_theo_dung_mau_loi()
    {
        var res = await Client.PostAsync("/api/customers",
            new StringContent("{\"name\":\"x\",\"status\":\"Bogus\"}", System.Text.Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", (await ReadErrorAsync(res)).Code);
    }

    [Fact]
    public async Task Cap_nhat_Customer_luu_vao_DB_va_Customer_khong_ton_tai_tra_404()
    {
        var c = await CreateCustomerAsync();
        var newName = Unique("Đổi tên");

        var res = await PutAsync($"/api/customers/{c.Id}", new UpdateCustomerRequest { Name = newName, Status = CustomerStatus.Inactive });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var row = await Fixture.QueryDbAsync(db => db.Customers.AsNoTracking().SingleAsync(x => x.Id == c.Id));
        Assert.Equal(newName, row.Name);
        Assert.Equal(CustomerStatus.Inactive, row.Status);

        var missing = await PutAsync($"/api/customers/{Guid.NewGuid()}", new UpdateCustomerRequest { Name = "x", Status = CustomerStatus.Active });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("NOT_FOUND", (await ReadErrorAsync(missing)).Code);
    }
}
