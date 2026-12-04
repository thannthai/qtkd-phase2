using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QTKD.Api.Common;
using QTKD.Api.Data;
using QTKD.Api.Domain;
using QTKD.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    // Enum nhận/trả dạng chuỗi ("Active", "Draft"...), khớp với dữ liệu lưu trong database.
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    // Lỗi validate dữ liệu đầu vào cũng trả theo mẫu ApiError thống nhất (400 VALIDATION_FAILED).
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = ctx =>
    {
        var errors = ctx.ModelState
            .Where(kv => kv.Value is { Errors.Count: > 0 })
            .SelectMany(kv => kv.Value!.Errors.Select(e => new RuleViolation(
                kv.Key,
                string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Giá trị không hợp lệ." : e.ErrorMessage)))
            .ToList();
        return new ObjectResult(ApiError.Validation("Dữ liệu gửi lên không hợp lệ.", errors)) { StatusCode = 400 };
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Chuỗi kết nối "QtkdDb" lấy từ user-secrets (xem README), không lưu mật khẩu trong repo.
var connectionString = builder.Configuration.GetConnectionString("QtkdDb")
    ?? throw new InvalidOperationException(
        "Chưa cấu hình ConnectionStrings:QtkdDb. Xem README (mục Cấu hình database).");

builder.Services.AddDbContext<QtkdDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IContractService, ContractService>();
builder.Services.AddScoped<IPriceListService, PriceListService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();

// Để test tích hợp tuần 07 dùng WebApplicationFactory<Program>.
public partial class Program { }
