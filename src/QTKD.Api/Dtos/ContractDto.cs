namespace QTKD.Api.Dtos;

public record ContractDto(
    Guid Id,
    string ContractNo,
    Guid CustomerId,
    string CustomerName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status);
