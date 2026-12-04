using Microsoft.EntityFrameworkCore;
using QTKD.Api.Common;
using QTKD.Api.Data;
using QTKD.Api.Domain;
using QTKD.Api.Dtos;

namespace QTKD.Api.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken ct);
    Task<ServiceResult<CustomerDto>> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<CustomerDto>> CreateAsync(CreateCustomerRequest request, CancellationToken ct);
    Task<ServiceResult<CustomerDto>> UpdateAsync(Guid id, UpdateCustomerRequest request, CancellationToken ct);
}

public class CustomerService(QtkdDbContext db) : ICustomerService
{
    private static CustomerDto ToDto(Customer c) => new(c.Id, c.Name, c.Status.ToString());

    public async Task<IReadOnlyList<CustomerDto>> GetAllAsync(CancellationToken ct) =>
        await db.Customers.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerDto(c.Id, c.Name, c.Status.ToString()))
            .ToListAsync(ct);

    public async Task<ServiceResult<CustomerDto>> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var c = await db.Customers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return c is null
            ? ServiceResult<CustomerDto>.Fail(ApiError.NotFound("Không tìm thấy khách hàng."))
            : ServiceResult<CustomerDto>.Ok(ToDto(c));
    }

    public async Task<ServiceResult<CustomerDto>> CreateAsync(CreateCustomerRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrEmpty(name))
            return ServiceResult<CustomerDto>.Fail(ApiError.Validation("Tên khách hàng là bắt buộc."));

        var customer = new Customer { Id = Guid.NewGuid(), Name = name, Status = request.Status };
        db.Customers.Add(customer);
        await db.SaveChangesAsync(ct);
        return ServiceResult<CustomerDto>.Ok(ToDto(customer));
    }

    public async Task<ServiceResult<CustomerDto>> UpdateAsync(Guid id, UpdateCustomerRequest request, CancellationToken ct)
    {
        var customer = await db.Customers.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (customer is null)
            return ServiceResult<CustomerDto>.Fail(ApiError.NotFound("Không tìm thấy khách hàng."));

        var name = request.Name?.Trim();
        if (string.IsNullOrEmpty(name))
            return ServiceResult<CustomerDto>.Fail(ApiError.Validation("Tên khách hàng là bắt buộc."));

        customer.Name = name;
        customer.Status = request.Status!.Value;
        await db.SaveChangesAsync(ct);
        return ServiceResult<CustomerDto>.Ok(ToDto(customer));
    }
}
