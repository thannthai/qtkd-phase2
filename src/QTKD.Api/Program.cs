using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Chuỗi kết nối "QtkdDb" lấy từ user-secrets (xem README), không lưu mật khẩu trong repo.
var connectionString = builder.Configuration.GetConnectionString("QtkdDb")
    ?? throw new InvalidOperationException(
        "Chưa cấu hình ConnectionStrings:QtkdDb. Xem README (mục Cấu hình database).");

builder.Services.AddDbContext<QtkdDbContext>(o => o.UseNpgsql(connectionString));
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IContractService, ContractService>();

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
