using Microsoft.EntityFrameworkCore;
using Npgsql;
using QTKD.IntegrationTests.Infrastructure;

namespace QTKD.IntegrationTests.Tests;

/// <summary>Bảo đảm test chạy trên database kiểm thử riêng, đã được dựng bằng migration.</summary>
public class DatabaseSafetyTests(ApiFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task API_trong_test_ket_noi_vao_database_rieng_qtkd_test_khong_phai_database_that()
    {
        var database = await Fixture.QueryDbAsync(db =>
            Task.FromResult(new NpgsqlConnectionStringBuilder(db.Database.GetConnectionString()).Database));

        Assert.EndsWith("_test", database);
        Assert.Equal(TestDatabase.DefaultName, database);
    }

    [Fact]
    public async Task Migration_da_ap_dung_va_co_du_lieu_mau_cua_tuan_05()
    {
        var applied = await Fixture.QueryDbAsync(db => db.Database.GetAppliedMigrationsAsync());
        Assert.Contains(applied, m => m.EndsWith("_InitialCreate"));
        Assert.Contains(applied, m => m.EndsWith("_AddContractSubmission"));

        var seeded = await Fixture.QueryDbAsync(db =>
            db.Contracts.AsNoTracking().AnyAsync(c => c.ContractNo == "HD-2026-018"));
        Assert.True(seeded);
    }
}
