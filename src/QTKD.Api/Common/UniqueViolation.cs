using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace QTKD.Api.Common;

public static class UniqueViolation
{
    /// <summary>True khi lỗi lưu do vi phạm unique constraint (PostgreSQL 23505).</summary>
    public static bool Is(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
