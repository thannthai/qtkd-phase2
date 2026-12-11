using System.Net;
using System.Text;
using QTKD.Api.Domain;
using QTKD.Api.Dtos;
using QTKD.IntegrationTests.Infrastructure;

namespace QTKD.IntegrationTests.Tests;

/// <summary>US03 – gửi hợp đồng trình duyệt (CTR-02, CTR-03, AC02–AC05).</summary>
public class ContractSubmitTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    [Fact, Trait("TC", "TC05")]
    public async Task TC05_Submit_Contract_thieu_dieu_kien_CTR02_bi_tu_choi_va_van_la_Draft()
    {
        var customer = await CreateCustomerAsync();
        var contract = await CreateContractAsync(customer.Id);   // không có nội dung, không có tệp

        var res = await SubmitAsync(contract.Id);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        var error = await ReadErrorAsync(res);
        Assert.Equal("CTR-02", error.Code);
        // trả đủ danh sách điều kiện chưa đạt (không dừng ở lỗi đầu tiên)
        Assert.Equal(new[] { "CONTENT_REQUIRED", "ATTACHMENT_REQUIRED" }, error.Errors!.Select(e => e.Code).ToArray());

        var row = await GetContractFromDbAsync(contract.Id);
        Assert.Equal(ContractStatus.Draft, row.Status);
        Assert.Empty(await GetSubmissionsFromDbAsync(contract.Id));   // không tạo phiên xử lý
    }

    [Fact]
    public async Task Submit_thieu_dung_mot_dieu_kien_chi_bao_dung_dieu_kien_do()
    {
        var customer = await CreateCustomerAsync();
        var contract = await CreateContractAsync(customer.Id, "Có nội dung");   // thiếu tệp

        var res = await SubmitAsync(contract.Id);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(new[] { "ATTACHMENT_REQUIRED" }, (await ReadErrorAsync(res)).Errors!.Select(e => e.Code).ToArray());
        Assert.Equal(ContractStatus.Draft, (await GetContractFromDbAsync(contract.Id)).Status);
    }

    [Fact]
    public async Task Submit_khi_Customer_da_bi_vo_hieu_hoa_sau_khi_tao_hop_dong_bi_tu_choi()
    {
        var customer = await CreateCustomerAsync();
        var contract = await CreateContractAsync(customer.Id, "Nội dung");
        await AddAttachmentAsync(contract.Id);
        var deactivate = await PutAsync($"/api/customers/{customer.Id}",
            new UpdateCustomerRequest { Name = customer.Name, Status = CustomerStatus.Inactive });
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        var res = await SubmitAsync(contract.Id);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(new[] { "CUSTOMER_INVALID" }, (await ReadErrorAsync(res)).Errors!.Select(e => e.Code).ToArray());
        Assert.Equal(ContractStatus.Draft, (await GetContractFromDbAsync(contract.Id)).Status);
    }

    [Fact, Trait("TC", "TC06")]
    public async Task TC06_Submit_Contract_hop_le_chuyen_sang_PendingApproval_va_tao_dung_mot_phien()
    {
        var contract = await CreateSubmittableContractAsync();

        var res = await SubmitAsync(contract.Id, "Gửi duyệt lần đầu");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var body = await ReadAsync<SubmitContractResponse>(res);
        Assert.Equal(contract.Id, body.ContractId);
        Assert.Equal("PendingApproval", body.Status);
        Assert.NotEqual(Guid.Empty, body.SubmissionId);

        // database: trạng thái mới + đúng một phiên, trùng với submissionId đã trả về
        var row = await GetContractFromDbAsync(contract.Id);
        Assert.Equal(ContractStatus.PendingApproval, row.Status);
        var submissions = await GetSubmissionsFromDbAsync(contract.Id);
        var only = Assert.Single(submissions);
        Assert.Equal(body.SubmissionId, only.Id);
        Assert.Equal("Gửi duyệt lần đầu", only.Comment);

        // đọc lại qua API (đúng luồng "gửi rồi đọc lại trạng thái")
        var get = await ReadAsync<ContractDto>(await Client.GetAsync($"/api/contracts/{contract.Id}"));
        Assert.Equal("PendingApproval", get.Status);
        Assert.Equal(body.SubmissionId, get.SubmissionId);
    }

    [Fact, Trait("TC", "TC07")]
    public async Task TC07_Chuyen_Draft_thang_sang_Approved_bi_tu_choi()
    {
        var customer = await CreateCustomerAsync();
        var contract = await CreateContractAsync(customer.Id, "Nội dung");

        // (a) client cố đặt Status = Approved qua PUT: trường này bị bỏ qua, hợp đồng vẫn là Draft
        var raw = $$"""
            { "contractNo": "{{contract.ContractNo}}", "customerId": "{{contract.CustomerId}}",
              "startDate": "2026-10-01", "endDate": "2027-09-30", "content": "Nội dung", "status": "Approved" }
            """;
        var put = await PutRawAsync($"/api/contracts/{contract.Id}", raw);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal("Draft", (await ReadAsync<ContractDto>(put)).Status);
        Assert.Equal(ContractStatus.Draft, (await GetContractFromDbAsync(contract.Id)).Status);

        // (b) đường duy nhất rời Draft là submit, và nó chỉ dẫn tới PendingApproval, không phải Approved
        await AddAttachmentAsync(contract.Id);
        var submit = await ReadAsync<SubmitContractResponse>(await SubmitAsync(contract.Id));
        Assert.Equal("PendingApproval", submit.Status);
        Assert.Equal(ContractStatus.PendingApproval, (await GetContractFromDbAsync(contract.Id)).Status);

        // (c) nguyên tắc CTR-03 được kiểm tra riêng ở unit test (ContractRulesTests: Draft -> Approved = false)
        Assert.False(ContractRules.CanTransition(ContractStatus.Draft, ContractStatus.Approved));
    }

    [Fact, Trait("TC", "TC08")]
    public async Task TC08_Submit_lap_mot_Contract_khong_tao_them_ket_qua_xu_ly_trung()
    {
        var contract = await CreateSubmittableContractAsync();
        var first = await SubmitAsync(contract.Id);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var firstBody = await ReadAsync<SubmitContractResponse>(first);

        var second = await SubmitAsync(contract.Id);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("INVALID_STATE", (await ReadErrorAsync(second)).Code);

        var submissions = await GetSubmissionsFromDbAsync(contract.Id);
        var only = Assert.Single(submissions);                 // vẫn đúng một phiên
        Assert.Equal(firstBody.SubmissionId, only.Id);          // và là phiên của lần gửi đầu
        Assert.Equal(ContractStatus.PendingApproval, (await GetContractFromDbAsync(contract.Id)).Status);
    }

    [Fact, Trait("TC", "TC08")]
    public async Task TC08_Nhieu_yeu_cau_submit_DONG_THOI_chi_mot_yeu_cau_thanh_cong()
    {
        var contract = await CreateSubmittableContractAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => SubmitAsync(contract.Id)));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(7, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.DoesNotContain(responses, r => (int)r.StatusCode >= 500);

        Assert.Single(await GetSubmissionsFromDbAsync(contract.Id));
        Assert.Equal(ContractStatus.PendingApproval, (await GetContractFromDbAsync(contract.Id)).Status);
    }

    [Fact]
    public async Task Submit_hop_dong_khong_ton_tai_tra_404()
    {
        var res = await SubmitAsync(Guid.NewGuid());
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Equal("NOT_FOUND", (await ReadErrorAsync(res)).Code);
    }

    [Fact]
    public async Task Submit_khong_co_body_van_hoat_dong_binh_thuong()
    {
        // Swagger/Postman có thể gửi POST không kèm body (và không có Content-Type).
        var contract = await CreateSubmittableContractAsync();

        var res = await Client.PostAsync($"/api/contracts/{contract.Id}/submit", content: null);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(ContractStatus.PendingApproval, (await GetContractFromDbAsync(contract.Id)).Status);
    }

    [Fact]
    public async Task Submit_voi_comment_qua_dai_bi_tu_choi_va_khong_doi_trang_thai()
    {
        var contract = await CreateSubmittableContractAsync();

        var res = await SubmitAsync(contract.Id, new string('x', 1001));

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("VALIDATION_FAILED", (await ReadErrorAsync(res)).Code);
        Assert.Equal(ContractStatus.Draft, (await GetContractFromDbAsync(contract.Id)).Status);
    }

    [Fact]
    public async Task Id_khong_phai_GUID_khong_khop_route_tra_404()
    {
        var res = await Client.PostAsync("/api/contracts/khong-phai-guid/submit", new StringContent("", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }
}
