using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using QTKD.Api.Data;

namespace QTKD.IntegrationTests.Infrastructure;

/// <summary>
/// Chạy API thật trong bộ nhớ (WebApplicationFactory) nối tới database kiểm thử riêng.
/// Database qtkd_test được XÓA và DỰNG LẠI bằng migration trước mỗi lần chạy test,
/// nên cũng kiểm tra luôn migration và dữ liệu mẫu.
/// </summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<QtkdDbContext>()
            .UseNpgsql(TestDatabase.ConnectionString)   // đã được TestDatabase bảo đảm là *_test
            .Options;

        await using var db = new QtkdDbContext(options);
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program.cs đọc ConnectionStrings:QtkdDb khi khởi động -> ghi đè sang database test.
        builder.UseSetting("ConnectionStrings:QtkdDb", TestDatabase.ConnectionString);
        // Giữ output test gọn: bỏ log SQL/lỗi của EF (một số test cố ý gây vi phạm unique để kiểm tra mã 409).
        builder.ConfigureLogging(l =>
        {
            l.SetMinimumLevel(LogLevel.Warning);
            l.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
        });
    }

    /// <summary>Chạy truy vấn trực tiếp trên database (không qua API) để kiểm tra dữ liệu thật sự được lưu.</summary>
    public async Task<T> QueryDbAsync<T>(Func<QtkdDbContext, Task<T>> query)
    {
        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<QtkdDbContext>());
    }

    // xUnit gọi IAsyncLifetime.DisposeAsync (Task) rồi IDisposable.Dispose (đóng host của factory).
    Task IAsyncLifetime.DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        return Task.CompletedTask;
    }
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "Api";
}
