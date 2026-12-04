# Các thành phần chính (tuần 05–06)

```mermaid
flowchart LR
    Client[Swagger / Postman] --> C[Controllers<br/>Customers / Contracts / PriceLists]
    C --> S[Services<br/>CustomerService<br/>ContractService<br/>PriceListService]
    S --> R[Domain/ContractRules<br/>CTR-01, CTR-02, CTR-03]
    S --> D[QtkdDbContext<br/>EF Core]
    D --> P[(PostgreSQL)]
```

| Lớp        | Thư mục                   | Vai trò                                                   |
| ----------- | --------------------------- | ---------------------------------------------------------- |
| API         | `Controllers/`, `Dtos/` | Nhận request, trả HTTP status và DTO; lỗi theo mẫu `ApiError` thống nhất |
| Nghiệp vụ | `Services/`, `Domain/ContractRules.cs` | Service điều phối; quy tắc CTR-01/02/03 viết thành code thuần để unit test |
| Dữ liệu   | `Data/`, `Domain/`      | DbContext, entity, migration, dữ liệu mẫu               |

## Luồng gửi hợp đồng trình duyệt (US03)

```mermaid
sequenceDiagram
    participant UI as Swagger / Client
    participant API as ContractsController
    participant SVC as ContractService
    participant R as ContractRules
    participant DB as PostgreSQL
    UI->>API: POST /api/contracts/{id}/submit
    API->>SVC: SubmitAsync(id)
    SVC->>DB: nạp Contract + Customer + Attachments
    alt không tồn tại
        SVC-->>UI: 404
    else CanTransition(Draft → PendingApproval) = false
        SVC-->>UI: 409 INVALID_STATE (không đổi dữ liệu)
    else CheckSubmissionRequirements có lỗi (CTR-02)
        SVC-->>UI: 400 CTR-02 + danh sách điều kiện chưa đạt
    else hợp lệ
        SVC->>DB: Status = PendingApproval + thêm ContractSubmission (một lần lưu)
        alt vi phạm unique ContractId (gửi đồng thời)
            SVC-->>UI: 409 DUPLICATE_SUBMISSION
        else
            SVC-->>UI: 200 {contractId, status, submissionId}
        end
    end
```

## Mô hình dữ liệu

```mermaid
erDiagram
    Customer ||--o{ Contract : has
    Contract ||--o{ ContractAttachment : has
    Contract ||--o| ContractSubmission : "gửi duyệt (tối đa 1)"
    PriceList ||--o{ PriceItem : contains
    Customer { guid Id string Name string Status }
    Contract { guid Id string ContractNo guid CustomerId date StartDate date EndDate string Status string Content }
    ContractAttachment { guid Id guid ContractId string FileName }
    ContractSubmission { guid Id guid ContractId datetime SubmittedAt string Comment }
    PriceList { guid Id string Name date EffectiveDate }
    PriceItem { guid PriceListId string ServiceCode decimal UnitPrice }
```
