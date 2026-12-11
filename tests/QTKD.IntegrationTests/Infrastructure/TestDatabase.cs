using Microsoft.Extensions.Configuration;
using Npgsql;

namespace QTKD.IntegrationTests.Infrastructure;

/// <summary>
/// Xác định chuỗi kết nối tới database KIỂM THỬ RIÊNG (qtkd_test), không bao giờ dùng database thật.
///
/// Thứ tự ưu tiên:
///   1. Biến môi trường QTKD_TEST_CONNECTION (dùng khi clone về máy mới / CI)
///   2. Chuỗi kết nối trong user-secrets của API, đổi tên database thành "qtkd_test"
/// Bắt buộc tên database kết thúc bằng "_test"; nếu không, test dừng ngay (chống xóa nhầm dữ liệu thật).
/// </summary>
public static class TestDatabase
{
    public const string EnvVar = "QTKD_TEST_CONNECTION";
    public const string DefaultName = "qtkd_test";

    public static string ConnectionString { get; } = Build();

    private static string Build()
    {
        var fromEnv = Environment.GetEnvironmentVariable(EnvVar);

        string baseConnection = fromEnv
            ?? new ConfigurationBuilder().AddUserSecrets<Program>(optional: true).Build()["ConnectionStrings:QtkdDb"]
            ?? throw new InvalidOperationException(
                $"Chưa có chuỗi kết nối cho test. Đặt biến môi trường {EnvVar} hoặc cấu hình user-secrets " +
                "ConnectionStrings:QtkdDb cho project QTKD.Api (xem README).");

        var builder = new NpgsqlConnectionStringBuilder(baseConnection);
        if (fromEnv is null) builder.Database = DefaultName;   // suy ra từ chuỗi kết nối thật, chỉ đổi tên database

        if (string.IsNullOrEmpty(builder.Database) ||
            !builder.Database.EndsWith("_test", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Từ chối chạy: database '{builder.Database}' không kết thúc bằng '_test'. " +
                "Test tích hợp chỉ được dùng database kiểm thử riêng.");
        }

        return builder.ConnectionString;
    }
}
