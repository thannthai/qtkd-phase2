using Microsoft.EntityFrameworkCore;
using QTKD.Api.Data;
using QTKD.Api.Dtos;

namespace QTKD.Api.Services;

public interface IContractService
{
    Task<ContractDto?> GetByIdAsync(Guid id, CancellationToken ct);
}

public class ContractService(QtkdDbContext db) : IContractService
{
    public async Task<ContractDto?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await db.Contracts.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new ContractDto(
                c.Id, c.ContractNo, c.CustomerId, c.Customer.Name,
                c.StartDate, c.EndDate, c.Status.ToString()))
            .SingleOrDefaultAsync(ct);
}
