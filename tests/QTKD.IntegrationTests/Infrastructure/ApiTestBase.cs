using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.Common;
using QTKD.Api.Domain;
using QTKD.Api.Dtos;

namespace QTKD.IntegrationTests.Infrastructure;

/// <summary>Lớp cơ sở cho test tích hợp: client gọi API và các hàm tạo dữ liệu dùng chung.</summary>
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public abstract class ApiTestBase(ApiFixture fixture)
{
    protected readonly ApiFixture Fixture = fixture;
    protected readonly HttpClient Client = fixture.CreateClient();

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // ---------- dữ liệu duy nhất cho từng test (không đụng nhau, không phụ thuộc dữ liệu mẫu) ----------
    protected static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 13, 50)];

    // ---------- gọi API ----------
    protected Task<HttpResponseMessage> PostAsync<T>(string url, T body) => Client.PostAsJsonAsync(url, body, Json);
    protected Task<HttpResponseMessage> PutAsync<T>(string url, T body) => Client.PutAsJsonAsync(url, body, Json);

    protected Task<HttpResponseMessage> PutRawAsync(string url, string rawJson) =>
        Client.PutAsync(url, new StringContent(rawJson, Encoding.UTF8, "application/json"));

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    protected static Task<ApiError> ReadErrorAsync(HttpResponseMessage response) => ReadAsync<ApiError>(response);

    // ---------- tạo dữ liệu qua API (và kiểm tra luôn là tạo thành công) ----------
    protected async Task<CustomerDto> CreateCustomerAsync(string? name = null, CustomerStatus status = CustomerStatus.Active)
    {
        var res = await PostAsync("/api/customers", new CreateCustomerRequest { Name = name ?? Unique("KH"), Status = status });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return await ReadAsync<CustomerDto>(res);
    }

    protected static CreateContractRequest NewContractRequest(Guid customerId, string? content = null) => new()
    {
        ContractNo = Unique("HD"),
        CustomerId = customerId,
        StartDate = new DateOnly(2026, 10, 1),
        EndDate = new DateOnly(2027, 9, 30),
        Content = content
    };

    protected async Task<ContractDto> CreateContractAsync(Guid customerId, string? content = null)
    {
        var res = await PostAsync("/api/contracts", NewContractRequest(customerId, content));
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        return await ReadAsync<ContractDto>(res);
    }

    protected async Task AddAttachmentAsync(Guid contractId, string fileName = "hop-dong.pdf")
    {
        var res = await PostAsync($"/api/contracts/{contractId}/attachments", new AddAttachmentRequest { FileName = fileName });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
    }

    /// <summary>Hợp đồng Draft đã đủ điều kiện CTR-02 (khách hàng Active, có nội dung, có tệp).</summary>
    protected async Task<ContractDto> CreateSubmittableContractAsync()
    {
        var customer = await CreateCustomerAsync();
        var contract = await CreateContractAsync(customer.Id, "Nội dung hợp đồng");
        await AddAttachmentAsync(contract.Id);
        return contract;
    }

    protected Task<HttpResponseMessage> SubmitAsync(Guid contractId, string? comment = null) =>
        PostAsync($"/api/contracts/{contractId}/submit", new SubmitContractRequest { Comment = comment });

    protected static UpdateContractRequest ToUpdate(ContractDto c, string? content = null) => new()
    {
        ContractNo = c.ContractNo,
        CustomerId = c.CustomerId,
        StartDate = c.StartDate,
        EndDate = c.EndDate,
        Content = content ?? c.Content
    };

    // ---------- đọc thẳng database ----------
    protected Task<Contract> GetContractFromDbAsync(Guid id) =>
        Fixture.QueryDbAsync(db => db.Contracts.AsNoTracking().SingleAsync(c => c.Id == id));

    protected Task<List<ContractSubmission>> GetSubmissionsFromDbAsync(Guid contractId) =>
        Fixture.QueryDbAsync(db => db.ContractSubmissions.AsNoTracking().Where(s => s.ContractId == contractId).ToListAsync());
}
