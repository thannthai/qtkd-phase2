using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Common;

namespace QTKD.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Trả lỗi nghiệp vụ theo mẫu ApiError thống nhất, với đúng HTTP status của lỗi.</summary>
    protected ObjectResult Fail(ApiError error) => StatusCode(error.Status, error);
}
