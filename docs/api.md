# Tài liệu API – Tuần 06

Base URL (dev): `http://localhost:5216`. Swagger: `/swagger`. Dữ liệu JSON, enum dạng chuỗi
(`"Active"`, `"Draft"`…), ngày dạng `"2026-10-01"`.

## 1. Mẫu phản hồi lỗi thống nhất

Mọi lỗi nghiệp vụ và lỗi dữ liệu đầu vào đều trả cùng một mẫu:

```json
{
  "status": 400,
  "code": "CTR-02",
  "message": "Hợp đồng chưa đủ điều kiện gửi trình duyệt.",
  "errors": [
    { "code": "CONTENT_REQUIRED", "message": "Thiếu nội dung hợp đồng bắt buộc." }
  ]
}
```

| HTTP | Khi nào                                                         | `code`                                                                                                       |
| ---- | ---------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------- |
| 400  | Dữ liệu đầu vào sai hoặc không đạt CTR-02               | `VALIDATION_FAILED`, `CTR-02`                                                                              |
| 404  | Không tìm thấy khách hàng / hợp đồng / bảng giá        | `NOT_FOUND`                                                                                                  |
| 409  | Sai trạng thái, vi phạm CTR-01, trùng dữ liệu, gửi trùng | `CTR-01`, `INVALID_STATE`, `DUPLICATE_SUBMISSION`, `DUPLICATE_CONTRACT_NO`, `DUPLICATE_SERVICE_CODE` |

`errors` có thể là `null` (lỗi đơn) hoặc danh sách (lỗi validate, CTR-02). Khi trả lỗi, dữ liệu trong database **không thay đổi**.

## 2. Customer

| API                         | Mô tả    | Thành công | Lỗi              |
| --------------------------- | ---------- | ------------ | ----------------- |
| `GET /api/customers`      | Danh sách | 200          | –                |
| `GET /api/customers/{id}` | Chi tiết  | 200          | 404               |
| `POST /api/customers`     | Tạo       | 201          | 400 (thiếu tên) |
| `PUT /api/customers/{id}` | Cập nhật | 200          | 400, 404          |

```jsonc
// POST /api/customers
{ "name": "Công ty ABC", "status": "Active" }       // status tùy chọn, mặc định Active
// 201
{ "id": "512dc3cc-…", "name": "Công ty ABC", "status": "Active" }
```

Ràng buộc: `name` bắt buộc, tối đa 200 ký tự, không chỉ toàn khoảng trắng.

## 3. Contract

| API                                      | Mô tả                                               | Thành công | Lỗi          |
| ---------------------------------------- | ----------------------------------------------------- | ------------ | ------------- |
| `GET /api/contracts`                   | Danh sách                                            | 200          | –            |
| `GET /api/contracts/{id}`              | Chi tiết (kèm tệp đính kèm, `submissionId`)   | 200          | 404           |
| `POST /api/contracts`                  | Tạo, **luôn ở trạng thái Draft**           | 201          | 400, 409      |
| `PUT /api/contracts/{id}`              | Cập nhật (CTR-01)                                   | 200          | 400, 404, 409 |
| `POST /api/contracts/{id}/attachments` | Thêm tệp đính kèm (chỉ tên tệp), chịu CTR-01 | 201          | 400, 404, 409 |
| `POST /api/contracts/{id}/submit`      | **Gửi trình duyệt (US03)**                   | 200          | 400, 404, 409 |

```jsonc
// POST /api/contracts   (và PUT có cùng thân, trừ việc PUT là thay thế đầy đủ)
{
  "contractNo": "HD-2026-019",
  "customerId": "11111111-1111-1111-1111-111111111111",
  "startDate": "2026-10-01",
  "endDate": "2027-09-30",
  "content": "Hợp đồng dịch vụ cảng 12 tháng"      // tùy chọn khi tạo (Draft có thể chưa đủ)
}
// 201
{
  "id": "ba3c16b3-…", "contractNo": "HD-2026-019",
  "customerId": "1111…", "customerName": "Công ty Minh Phát",
  "startDate": "2026-10-01", "endDate": "2027-09-30",
  "status": "Draft", "content": "Hợp đồng dịch vụ cảng 12 tháng",
  "attachments": [], "submissionId": null
}
```

Kiểm tra khi **tạo/sửa** (chỉ kiểm tra dạng dữ liệu, chưa kiểm tra đủ để gửi):

- `contractNo` bắt buộc và không trùng (409 `DUPLICATE_CONTRACT_NO`).
- Customer được tham chiếu phải tồn tại và đang `Active` (400 `CUSTOMER_INVALID`).
- Ngày bắt đầu phải trước ngày kết thúc (400 `DATES_INVALID`).
- Trạng thái **không** nhận từ client: body không có `Status`; nếu client gửi kèm thì bị bỏ qua.

```jsonc
// POST /api/contracts/{id}/attachments
{ "fileName": "hop-dong-ky-ket.pdf" }
// 201
{ "id": "b6540c43-…", "fileName": "hop-dong-ky-ket.pdf" }
```

## 4. US03 – Gửi hợp đồng trình duyệt

`POST /api/contracts/{id}/submit` — thân tùy chọn: `{ "comment": "…" }`.

### 4.1 Điều kiện, trạng thái trước/sau

|                            | Nội dung                                                                                                                                                                                                                |
| -------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Trạng thái trước       | **Draft** (chỉ trạng thái này mới được gửi)                                                                                                                                                               |
| Điều kiện gửi (CTR-02) | (1) Customer hợp lệ: tồn tại và `Active`; (2) thời hạn hiệu lực hợp lệ: ngày bắt đầu < ngày kết thúc; (3) có nội dung hợp đồng (`content` không rỗng); (4) có ít nhất 1 tệp đính kèm |
| Khi thành công           | Trạng thái **Draft → PendingApproval** và tạo 1 bản ghi `ContractSubmission` (phiên phê duyệt mô phỏng), trong **cùng một lần lưu**                                                         |
| Khi từ chối              | Hợp đồng và database **giữ nguyên**, trả lỗi rõ ràng                                                                                                                                                     |

### 4.2 Phản hồi

```jsonc
// 200 OK
{ "contractId": "ba3c16b3-…", "status": "PendingApproval", "submissionId": "a4c9154a-…" }
```

```jsonc
// 400 – không đạt CTR-02: trả TOÀN BỘ điều kiện chưa đạt để UI hiển thị checklist
{
  "status": 400, "code": "CTR-02", "message": "Hợp đồng chưa đủ điều kiện gửi trình duyệt.",
  "errors": [
    { "code": "CONTENT_REQUIRED",    "message": "Thiếu nội dung hợp đồng bắt buộc." },
    { "code": "ATTACHMENT_REQUIRED", "message": "Thiếu tệp đính kèm bắt buộc (cần ít nhất 1 tệp)." }
  ]
}
// mã điều kiện có thể gặp: CUSTOMER_INVALID, DATES_INVALID, CONTENT_REQUIRED, ATTACHMENT_REQUIRED
```

```jsonc
// 409 – hợp đồng không ở Draft (kể cả gửi lần hai)
{ "status": 409, "code": "INVALID_STATE",
  "message": "Không thể gửi trình duyệt khi hợp đồng đang ở trạng thái PendingApproval; chỉ hợp đồng Draft mới được gửi.",
  "errors": null }
// 409 – hai yêu cầu đồng thời, bên đến sau
{ "status": 409, "code": "DUPLICATE_SUBMISSION", "message": "Hợp đồng đã được gửi trình duyệt; không tạo thêm phiên phê duyệt.", "errors": null }
// 404 – không có hợp đồng
```

### 4.3 Các trường hợp phải từ chối

| Tình huống                                              | Kết quả                                                                |
| --------------------------------------------------------- | ------------------------------------------------------------------------ |
| Hợp đồng không tồn tại                              | 404, không đổi gì                                                    |
| Hợp đồng không ở Draft (PendingApproval, Approved…) | 409 `INVALID_STATE`                                                    |
| Thiếu một hoặc nhiều điều kiện CTR-02              | 400 `CTR-02` + danh sách, vẫn Draft, không tạo phiên              |
| Gửi lần hai cùng hợp đồng                           | 409, **không tạo thêm** phiên xử lý (vẫn đúng 1 bản ghi) |
| Nhiều yêu cầu gửi đồng thời                        | đúng 1 yêu cầu thành công, còn lại 409; DB chỉ có 1 phiên     |
| Sửa/thêm tệp khi PendingApproval                       | 409 `CTR-01`, dữ liệu giữ nguyên                                   |
| Đưa Draft thẳng sang Approved                          | không có API nào làm được (CTR-03)                                |

## 5. Pricing

| API                                 | Mô tả                       | Thành công | Lỗi          |
| ----------------------------------- | ----------------------------- | ------------ | ------------- |
| `GET /api/pricelists`             | Danh sách (kèm items)       | 200          | –            |
| `GET /api/pricelists/{id}`        | Chi tiết (kèm items)        | 200          | 404           |
| `POST /api/pricelists`            | Tạo bảng giá               | 201          | 400           |
| `GET /api/pricelists/{id}/items`  | Xem PriceItem của bảng giá | 200          | 404           |
| `POST /api/pricelists/{id}/items` | Thêm PriceItem               | 201          | 400, 404, 409 |

```jsonc
// POST /api/pricelists
{ "name": "Bảng giá 2027", "effectiveDate": "2027-01-01" }
// POST /api/pricelists/{id}/items
{ "serviceCode": "PORT-HANDLING", "unitPrice": 150000 }
// 201
{ "serviceCode": "PORT-HANDLING", "unitPrice": 150000 }
```

- Đơn giá hợp lệ: **> 0** (400 `UNIT_PRICE_INVALID`).
- Bảng giá phải tồn tại (404) — đảm bảo liên kết PriceItem–PriceList đúng; khóa ngoại trong DB bảo đảm thêm một lớp.
- Trùng `serviceCode` trong cùng bảng giá: 409 `DUPLICATE_SERVICE_CODE`.

## 6. Bảng đối chiếu US03 / CTR với mã nguồn

Mọi đường dẫn tính từ `src/QTKD.Api/`.

| Mã              | Ý nghĩa                                                                          | Đoạn xử lý                                                                                                                                                                                                                 | Cách kiểm tra (đã chạy)                                                                                           |
| ---------------- | ---------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------- |
| **CTR-01** | Chỉ sửa ở Draft hoặc RevisionRequested                                         | Quy tắc: `Domain/ContractRules.cs` → `CanEdit`. Gọi trong `Services/ContractService.cs` → `UpdateAsync`, `AddAttachmentAsync`                                                                                    | `PUT` hợp đồng đang PendingApproval → 409 `CTR-01`, nội dung trong DB không đổi                           |
| **CTR-02** | Chỉ gửi khi Customer, ngày hiệu lực, nội dung/tệp hợp lệ                  | `Domain/ContractRules.cs` → `CheckSubmissionRequirements`. Gọi trong `ContractService.SubmitAsync`                                                                                                                     | Thiếu nội dung/tệp → 400 `CTR-02` + danh sách; Customer bị Inactive → 400 `CUSTOMER_INVALID`; DB vẫn Draft |
| **CTR-03** | Không chuyển Draft thẳng sang Approved                                          | `Domain/ContractRules.cs` → `CanTransition` (chỉ cho phép Draft → PendingApproval). Gọi trong `ContractService.SubmitAsync`; trạng thái không nhận từ client (`UpdateContractRequest` không có `Status`) | Submit thành công chỉ ra `PendingApproval`; `PUT` kèm `"status":"Approved"` bị bỏ qua, vẫn Draft          |
| **AC01**   | Không có quyền → từ chối                                                     | **Chưa làm** (xem mục 7)                                                                                                                                                                                              | –                                                                                                                     |
| **AC02**   | Sai trạng thái → từ chối                                                      | `ContractService.SubmitAsync` (kiểm tra `CanTransition`)                                                                                                                                                                  | Submit hợp đồng PendingApproval → 409 `INVALID_STATE`                                                            |
| **AC03**   | Không đạt CTR-02 → không tạo quy trình, hiển thị điều kiện chưa đạt | `ContractService.SubmitAsync`                                                                                                                                                                                                | 400 `CTR-02`, `ContractSubmissions` không có bản ghi mới                                                       |
| **AC04**   | Đủ điều kiện → tạo quy trình, sang Chờ phê duyệt                        | `ContractService.SubmitAsync` (đổi trạng thái + thêm `ContractSubmission` trong một lần `SaveChanges`)                                                                                                            | 200 `PendingApproval`, DB có đúng 1 bản ghi `ContractSubmissions`                                              |
| **AC05**   | Gửi lặp/đồng thời không tạo nhiều phiên                                   | Kiểm tra trạng thái (gửi lặp tuần tự) + unique index `IX_ContractSubmissions_ContractId` (đồng thời), bắt lỗi trong `SubmitAsync`                                                                              | Gửi lần hai → 409; 6 yêu cầu song song → 1×200 + 5×409, DB 1 bản ghi                                          |

## 7. Giả định và giới hạn của phiên bản hiện tại

**Giả định (Phase 1 chưa chốt, cần xác nhận với giảng viên/khách hàng):**

- Danh sách nội dung/tệp bắt buộc (câu hỏi Q2) được **giả định** là: `content` không rỗng **và** có ít nhất 1 tệp
  đính kèm. Tệp chỉ lưu tên (metadata), chưa upload thật. Đây không phải yêu cầu chính thức.
- "Thời hạn hiệu lực hợp lệ" được **giả định** là ngày bắt đầu < ngày kết thúc. Chưa có quy tắc nào về việc
  ngày bắt đầu không được ở quá khứ (không có trong tài liệu nguồn).
- "Customer hợp lệ" được **giả định** là tồn tại và có `Status = Active`.
- Đơn giá hợp lệ được **giả định** là > 0.

**Cách mô phỏng việc gửi (đề bước 12):** Approval đầy đủ chưa nằm trong phạm vi Phase 2, nên "phiên phê duyệt" được
mô phỏng bằng một bản ghi `ContractSubmission` (hợp đồng, thời điểm gửi, ghi chú). Mỗi hợp đồng chỉ có tối đa một bản
ghi nhờ unique index trên `ContractId`, nên gửi trùng không tạo thêm lần xử lý. Chưa có người duyệt, bước duyệt kế tiếp
hay thời hạn xử lý (câu hỏi Q4).

**Giới hạn đã biết:**

- **Chưa có xác thực và phân quyền** → chưa thực hiện AC01 (403) và chưa trả lời Q1 (ai được gửi). Phase 2 tuần 06
  không yêu cầu mục này.
- **Chưa dùng header `Idempotency-Key`** như bản thiết kế dự kiến ở Tuần 2. Việc chống gửi lặp dựa trên trạng thái
  hợp đồng và unique index.
- **Chưa xử lý gửi lại sau khi RevisionRequested**: không có API nào đưa hợp đồng sang RevisionRequested (thuộc các
  User Story phê duyệt khác); nếu có, một hợp đồng đã có `ContractSubmission` sẽ chưa gửi lại được.
- **Chưa ghi lịch sử xử lý riêng** (bước "Ghi nhận lịch sử" trong luồng): thời điểm và ghi chú gửi nằm trong
  `ContractSubmission`; chưa có bảng audit/event.
- Chưa có phân trang cho các API danh sách.
