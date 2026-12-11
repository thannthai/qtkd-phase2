using System.Net;
using QTKD.Api.Domain;
using QTKD.Api.Dtos;
using QTKD.IntegrationTests.Infrastructure;

namespace QTKD.IntegrationTests.Tests;

public class ContractEditTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    [Fact, Trait("TC", "TC03")]
    public async Task TC03_Sua_Contract_o_Draft_thanh_cong_khi_du_lieu_hop_le()
    {
        var customer = await CreateCustomerAsync();
        var contract = await CreateContractAsync(customer.Id);
        var update = ToUpdate(contract, "Nội dung đã sửa");
        update.EndDate = new DateOnly(2028, 3, 31);

        var res = await PutAsync($"/api/contracts/{contract.Id}", update);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await ReadAsync<ContractDto>(res);
        Assert.Equal("Nội dung đã sửa", body.Content);
        Assert.Equal(new DateOnly(2028, 3, 31), body.EndDate);
        Assert.Equal("Draft", body.Status);

        var row = await GetContractFromDbAsync(contract.Id);
        Assert.Equal("Nội dung đã sửa", row.Content);
        Assert.Equal(new DateOnly(2028, 3, 31), row.EndDate);
        Assert.Equal(ContractStatus.Draft, row.Status);
    }

    [Fact, Trait("TC", "TC04")]
    public async Task TC04_Sua_Contract_o_PendingApproval_bi_tu_choi_va_du_lieu_giu_nguyen()
    {
        var contract = await CreateSubmittableContractAsync();
        var submit = await SubmitAsync(contract.Id);
        Assert.Equal(HttpStatusCode.OK, submit.StatusCode);
        var before = await GetContractFromDbAsync(contract.Id);
        Assert.Equal(ContractStatus.PendingApproval, before.Status);

        var update = ToUpdate(contract, "NỘI DUNG SỬA TRÁI PHÉP");
        update.EndDate = new DateOnly(2030, 1, 1);
        var res = await PutAsync($"/api/contracts/{contract.Id}", update);

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        var error = await ReadErrorAsync(res);
        Assert.Equal("CTR-01", error.Code);
        Assert.Contains("PendingApproval", error.Message);

        // dữ liệu trong DB không đổi
        var after = await GetContractFromDbAsync(contract.Id);
        Assert.Equal(before.Content, after.Content);
        Assert.Equal(before.EndDate, after.EndDate);
        Assert.Equal(ContractStatus.PendingApproval, after.Status);
    }

    [Fact]
    public async Task Them_tep_dinh_kem_khi_PendingApproval_cung_bi_tu_choi_theo_CTR01()
    {
        var contract = await CreateSubmittableContractAsync();
        await SubmitAsync(contract.Id);

        var res = await PostAsync($"/api/contracts/{contract.Id}/attachments", new AddAttachmentRequest { FileName = "them.pdf" });

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("CTR-01", (await ReadErrorAsync(res)).Code);
        var attachments = await Fixture.QueryDbAsync(db =>
            Task.FromResult(db.ContractAttachments.Count(a => a.ContractId == contract.Id)));
        Assert.Equal(1, attachments);   // vẫn chỉ có tệp ban đầu
    }

    [Fact]
    public async Task Tao_Contract_voi_Customer_khong_hop_le_bi_tu_choi()
    {
        // không tồn tại
        var missing = await PostAsync("/api/contracts", NewContractRequest(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Contains((await ReadErrorAsync(missing)).Errors!, v => v.Code == "CUSTOMER_INVALID");

        // đang Inactive
        var inactive = await CreateCustomerAsync(status: CustomerStatus.Inactive);
        var res = await PostAsync("/api/contracts", NewContractRequest(inactive.Id));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains((await ReadErrorAsync(res)).Errors!, v => v.Code == "CUSTOMER_INVALID");
    }

    [Fact]
    public async Task Tao_Contract_ngay_bat_dau_sau_ngay_ket_thuc_bi_tu_choi()
    {
        var customer = await CreateCustomerAsync();
        var request = NewContractRequest(customer.Id);
        request.StartDate = new DateOnly(2027, 10, 1);
        request.EndDate = new DateOnly(2026, 10, 1);

        var res = await PostAsync("/api/contracts", request);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Contains((await ReadErrorAsync(res)).Errors!, v => v.Code == "DATES_INVALID");
    }

    [Fact]
    public async Task Tao_Contract_trung_so_hop_dong_tra_409()
    {
        var customer = await CreateCustomerAsync();
        var first = await CreateContractAsync(customer.Id);
        var duplicate = NewContractRequest(customer.Id);
        duplicate.ContractNo = first.ContractNo;

        var res = await PostAsync("/api/contracts", duplicate);

        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("DUPLICATE_CONTRACT_NO", (await ReadErrorAsync(res)).Code);
    }

    [Fact]
    public async Task Sua_Contract_khong_ton_tai_tra_404_va_Contract_moi_luon_la_Draft()
    {
        var customer = await CreateCustomerAsync();
        var contract = await CreateContractAsync(customer.Id);
        Assert.Equal("Draft", contract.Status);

        var res = await PutAsync($"/api/contracts/{Guid.NewGuid()}", ToUpdate(contract));
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }
}
