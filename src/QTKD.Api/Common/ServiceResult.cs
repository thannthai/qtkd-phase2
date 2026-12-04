namespace QTKD.Api.Common;

public class ServiceResult<T>
{
    public T? Value { get; private init; }
    public ApiError? Error { get; private init; }
    public bool IsSuccess => Error is null;

    public static ServiceResult<T> Ok(T value) => new() { Value = value };
    public static ServiceResult<T> Fail(ApiError error) => new() { Error = error };
}
