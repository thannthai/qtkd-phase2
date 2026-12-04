using System.ComponentModel.DataAnnotations;
using QTKD.Api.Domain;

namespace QTKD.Api.Dtos;

public record CustomerDto(Guid Id, string Name, string Status);

public class CreateCustomerRequest
{
    [Required, MaxLength(200)] public string? Name { get; set; }
    public CustomerStatus Status { get; set; } = CustomerStatus.Active;
}

public class UpdateCustomerRequest
{
    [Required, MaxLength(200)] public string? Name { get; set; }
    [Required] public CustomerStatus? Status { get; set; }
}
