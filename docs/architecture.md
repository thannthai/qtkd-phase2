# Các thành phần chính (tuần 05)

```mermaid
flowchart LR
    Client[Swagger / Postman] --> C[Controllers<br/>CustomersController<br/>ContractsController]
    C --> S[Services<br/>CustomerService<br/>ContractService]
    S --> D[QtkdDbContext<br/>EF Core]
    D --> P[(PostgreSQL)]
```

| Lớp | Thư mục | Vai trò |
|---|---|---|
| API | `Controllers/`, `Dtos/` | Nhận request, trả HTTP status và DTO |
| Nghiệp vụ | `Services/` | Xử lý logic (tuần 06 sẽ thêm CTR-01/02/03 và submit) |
| Dữ liệu | `Data/`, `Domain/` | DbContext, entity, migration, dữ liệu mẫu |

## Mô hình dữ liệu

```mermaid
erDiagram
    Customer ||--o{ Contract : has
    PriceList ||--o{ PriceItem : contains
    Customer { guid Id string Name string Status }
    Contract { guid Id string ContractNo guid CustomerId date StartDate date EndDate string Status }
    PriceList { guid Id string Name date EffectiveDate }
    PriceItem { guid PriceListId string ServiceCode decimal UnitPrice }
```
