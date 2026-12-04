using QTKD.Api.Domain;

namespace QTKD.Api.Common;

/// <summary>Mẫu phản hồi lỗi thống nhất cho toàn bộ API.</summary>
public record ApiError(int Status, string Code, string Message, IReadOnlyList<RuleViolation>? Errors = null)
{
    public static ApiError NotFound(string message) => new(404, "NOT_FOUND", message);
    public static ApiError Validation(string message, IReadOnlyList<RuleViolation>? errors = null) =>
        new(400, "VALIDATION_FAILED", message, errors);
    public static ApiError Conflict(string code, string message) => new(409, code, message);
}
