# Báo cáo kiểm thử – Tuần 07

Kết quả dưới đây lấy từ lần chạy thật được lưu tại [`test-results/`](test-results/): `unit-tests.trx`,
`integration-tests.trx` (file TRX), `console.txt` (log console, có tên từng test) và
`demo-tuan06-rerun.txt` (chạy lại luồng demo tuần 06).

| Nhóm | Tổng | Đạt | Thất bại |
|---|---|---|---|
| Unit test (`QTKD.UnitTests`, không dùng database) | 22 | 22 | 0 |
| Integration test (`QTKD.IntegrationTests`, API thật + PostgreSQL riêng) | 33 | 33 | 0 |
| **Tổng** | **55** | **55** | **0** |

## 1. Bảng TC01–TC08

Cột "Kết quả" được lấy tự động từ file TRX (Pass khi mọi test thuộc TC đó đều đạt). Tất cả TC đều tự động hóa; **không có TC nào phải chạy thủ công**.

| Test | Dữ liệu/thao tác | Kết quả mong đợi | Tự động? | Kết quả | Test | Điều đã kiểm tra |
|---|---|---|---|---|---|---|
| **TC01** | Tạo Customer hợp lệ | Tạo được và đọc lại từ DB | Tự động | **Pass** (1 test) | `CustomerTests.TC01_…` | 201 + body; GET lại; đọc thẳng bảng Customers |
| **TC02** | Tạo Customer thiếu thông tin bắt buộc (tên rỗng / chỉ khoảng trắng / không có trường) | Bị từ chối; có thông báo lỗi | Tự động | **Pass** (3 test) | `CustomerTests.TC02_…` (3 trường hợp) | 400 `VALIDATION_FAILED` + message; số dòng Customers không đổi |
| **TC03** | Sửa Contract ở Draft | Thành công khi dữ liệu hợp lệ | Tự động | **Pass** (1 test) | `ContractEditTests.TC03_…` | 200 + body; đọc thẳng DB thấy nội dung và ngày mới |
| **TC04** | Sửa Contract ở PendingApproval | Bị từ chối; dữ liệu giữ nguyên | Tự động | **Pass** (1 test) | `ContractEditTests.TC04_…` | 409 `CTR-01`; DB: nội dung, ngày, trạng thái không đổi |
| **TC05** | Submit Contract thiếu điều kiện CTR-02 | Bị từ chối; vẫn là Draft | Tự động | **Pass** (1 test) | `ContractSubmitTests.TC05_…` | 400 `CTR-02` + đủ danh sách lỗi; DB vẫn Draft, 0 phiên gửi |
| **TC06** | Submit Contract hợp lệ | Chuyển sang PendingApproval | Tự động | **Pass** (1 test) | `ContractSubmitTests.TC06_…` | 200 + `submissionId`; DB: PendingApproval, đúng 1 phiên trùng id; GET lại cho cùng kết quả |
| **TC07** | Thử chuyển Draft thẳng Approved | Bị từ chối | Tự động | **Pass** (1 test) | `ContractSubmitTests.TC07_…` + unit `CTR03_…` | Xem ghi chú bên dưới bảng |
| **TC08** | Submit lặp một Contract | Không tạo thêm kết quả xử lý trùng | Tự động | **Pass** (2 test) | `ContractSubmitTests.TC08_…` (2 test: tuần tự và 8 yêu cầu đồng thời) | Lần 2: 409 `INVALID_STATE`; đồng thời: đúng 1×200 + 7×409; DB luôn đúng 1 phiên |

**Ghi chú về TC07.** API **không có endpoint nào đặt trạng thái Approved** (Approval đầy đủ chưa nằm trong phạm vi Phase 2),
nên không thể "gọi thử chuyển Draft → Approved" trực tiếp. TC07 vì vậy được kiểm tra bằng ba cách bổ trợ nhau:
(a) client gửi `PUT` kèm `"status":"Approved"` thì trường này bị bỏ qua, hợp đồng vẫn Draft ở cả response và database;
(b) đường duy nhất rời Draft là submit và nó chỉ ra `PendingApproval`; (c) unit test khẳng định quy tắc
`CanTransition(Draft, Approved) = false` và đó là chuyển trạng thái *duy nhất* bị cấm trong mọi cặp trạng thái (chỉ Draft → PendingApproval được phép).
Nếu sau này có API phê duyệt, cần bổ sung một test gọi thẳng API đó.

**Cách kiểm tra mỗi test tích hợp:** (1) mã HTTP, (2) nội dung/mã lỗi trong body, (3) đọc thẳng database bằng một DbContext riêng
(không tin riêng vào mã 200). Ví dụ TC06 không chỉ kiểm tra "200" mà còn kiểm tra trạng thái trong DB, số bản ghi
`ContractSubmissions` và việc `submissionId` trả về trùng với bản ghi đó.

## 2. Unit test CTR-01 / CTR-02 / CTR-03 (22 test)

Mỗi quy tắc đều có cả trường hợp đúng và sai. Các quy tắc là code thuần (`Domain/ContractRules.cs`) nên không cần database.

| Quy tắc | Trường hợp đúng | Trường hợp sai |
|---|---|---|
| **CTR-01** `CanEdit` | Draft, RevisionRequested được sửa | PendingApproval, Approved, Rejected, Active bị từ chối; chỉ đúng 2 trạng thái được sửa |
| **CTR-02** `CheckSubmissionRequirements` | Hợp đồng đầy đủ → không có vi phạm | Thiếu nội dung (null / rỗng / chỉ khoảng trắng); thiếu tệp; Customer Inactive hoặc null; ngày bắt đầu sau hoặc bằng ngày kết thúc; thiếu nhiều điều kiện → trả **đủ cả 4 mã** |
| **CTR-03** `CanTransition` | Draft → PendingApproval | Draft → Approved bị từ chối; trong mọi cặp trạng thái chỉ đúng 1 cặp được phép |

## 3. Test tích hợp bổ sung ngoài TC01–TC08

Customer inactive/không tồn tại khi tạo Contract; ngày sai; trùng số hợp đồng (409); thêm tệp khi PendingApproval (CTR-01);
Customer bị vô hiệu sau khi tạo hợp đồng rồi submit; submit không có body; comment quá dài; id không phải GUID;
submit hợp đồng không tồn tại (404); Pricing (tạo, thêm item, trùng mã dịch vụ 409, đơn giá ≤ 0 → 400, bảng giá không tồn tại 404).
Hai test đầu kiểm tra test chạy đúng database riêng `qtkd_test` và migration + dữ liệu mẫu đã được áp dụng.

## 4. Cách tách database kiểm thử

- Test tích hợp dùng database **`qtkd_test`** trên cùng container PostgreSQL, được **xóa và dựng lại bằng migration** trước mỗi lần chạy
  (nên kiểm tra luôn migration và dữ liệu mẫu).
- Chuỗi kết nối lấy từ biến môi trường `QTKD_TEST_CONNECTION`, hoặc suy ra từ user-secrets của API với tên database đổi thành `qtkd_test`.
- Chốt chặn: tên database **bắt buộc kết thúc bằng `_test`**, nếu không test dừng ngay trước khi xóa bất cứ thứ gì.
- Bằng chứng không đụng database thật: `test-results/console.txt` ghi số dòng của database `qtkd` trước và sau khi chạy test (giống hệt nhau).

## 5. Kiểm tra chất lượng bộ test (kiểm tra đột biến thủ công)

Để chắc các test không "đạt cho có", tôi cố ý phá từng quy tắc trong code API rồi chạy test; mỗi lần đều có test thất bại, sau đó khôi phục code nguyên bản.

| Cố ý phá | Test thất bại |
|---|---|
| CTR-01 luôn cho sửa | TC04, test thêm tệp khi PendingApproval, 5 unit test CTR-01 |
| CTR-03 cho Draft đi mọi nơi | TC07, 2 unit test CTR-03 |
| Bỏ kiểm tra CTR-02 khi submit | TC05 và 2 test CTR-02 khác |
| Bỏ kiểm tra trạng thái khi submit | TC08 (tuần tự); test đồng thời vẫn đạt vì unique index trên `ContractSubmissions.ContractId` chặn ở tầng DB |
| Đưa lại lỗi đơn giá tuần 06 (xem mục 6.1) | 6 test Pricing |

## 6. Lỗi đã tìm thấy

### 6.1 HTTP 500 khi thêm PriceItem (phát hiện ở tuần 06, đã sửa)
- **Cách tái hiện:** trên máy có locale dùng dấu phẩy thập phân, `POST /api/pricelists/{id}/items` với `{"serviceCode":"X","unitPrice":150000}` trả **500**
  (`System.FormatException: 0.01 is not a valid value for Decimal`).
- **Nguyên nhân:** `[Range(typeof(decimal), "0.01", "999999999999")]` trên `AddPriceItemRequest.UnitPrice` parse chuỗi `"0.01"` theo culture của máy.
- **Cách sửa:** bỏ attribute, kiểm tra `UnitPrice > 0` trong `PriceListService.AddItemAsync` (trả 400 `UNIT_PRICE_INVALID`).
- **Commit:** bản sửa nằm trong commit `b592fc4` (commit tuần 06). Lỗi được phát hiện khi chạy demo và sửa *trước khi commit*, nên **không có commit sửa lỗi riêng**.
- **Test hồi quy (tuần 07):** `PricingTests` (đơn giá thập phân, đơn giá ≤ 0, thêm item). Đã xác nhận bằng cách hoàn tác bản sửa: cả 6 test Pricing thất bại.

### 6.2 Phiên bản gói EF Core không đồng bộ (phát hiện ở tuần 07)
- **Cách tái hiện:** tạo project test tham chiếu `QTKD.Api` rồi `dotnet build` → cảnh báo `MSB3277` về xung đột `Microsoft.EntityFrameworkCore.Relational` 8.0.11 và 8.0.34.
- **Nguyên nhân:** `Microsoft.EntityFrameworkCore.Design` được ghim 8.0.34 trong khi `Npgsql.EntityFrameworkCore.PostgreSQL` 8.0.11 kéo EF Core 8.0.11, nên hai phiên bản EF cùng tồn tại.
- **Cách sửa:** đưa `Microsoft.EntityFrameworkCore.Design` về 8.0.11 trong `src/QTKD.Api/QTKD.Api.csproj`; sau đó build và test không còn cảnh báo.
- **Commit sửa lỗi:** `c02e770` ("Sửa lỗi: đồng bộ phiên bản EF Core Design với Npgsql provider").

## 7. Lỗi và giới hạn còn tồn tại

- **Chưa có xác thực/phân quyền:** không thực hiện AC01 (403) và chưa trả lời câu hỏi Q1 (ai được gửi).
- **Race condition với CTR-01 (chưa tái hiện được):** `PUT`/thêm tệp kiểm tra trạng thái Draft rồi mới lưu, không có khóa hay concurrency token.
  Về lý thuyết, một `PUT` bắt đầu khi hợp đồng còn Draft có thể được lưu *sau* khi một yêu cầu submit đồng thời đã chuyển hợp đồng sang PendingApproval.
  Đây là phân tích từ mã nguồn, **tôi chưa tái hiện được bằng test**. Cách khắc phục dự kiến: dùng `xmin` làm concurrency token (cần thêm migration).
- **Chưa dùng header `Idempotency-Key`** như thiết kế dự kiến ở Tuần 2 (chống gửi lặp dựa trên trạng thái và unique index).
- **Chưa gửi lại được sau RevisionRequested** và chưa có bảng lịch sử/audit riêng.
- **Giả định chưa được xác nhận:** danh sách nội dung/tệp bắt buộc (Q2), thời hạn hiệu lực hợp lệ, đơn giá > 0 (xem `docs/api.md` mục 7).
- Chưa có phân trang cho API danh sách; test đồng thời mới thử với 8 yêu cầu song song.

## 8. Các tình huống đã thử

Customer: hợp lệ, thiếu tên, tên rỗng, tên chỉ khoảng trắng, tên quá dài, status không hợp lệ, cập nhật, cập nhật không tồn tại.
Contract: tạo với Customer không tồn tại / Inactive, ngày sai, trùng số hợp đồng, sửa ở Draft, sửa ở PendingApproval, thêm tệp ở PendingApproval, `status` trong PUT bị bỏ qua.
Submit: thiếu cả nội dung và tệp, thiếu đúng một điều kiện, Customer bị vô hiệu sau khi tạo, hợp lệ, gửi lần hai, 8 yêu cầu đồng thời, không có body, comment quá dài, hợp đồng không tồn tại, id không phải GUID.
Pricing: thêm item, đơn giá thập phân, đơn giá 0 và âm, trùng mã dịch vụ, bảng giá không tồn tại.
Hạ tầng: chạy trên database `qtkd_test` riêng; dựng DB bằng migration; kiểm tra DB thật không đổi.

## 9. Chạy lại luồng demo tuần 06 (đề bước 18)

`test-results/demo-tuan06-rerun.txt` là kết quả chạy lại `docs/demo-tuan06.sh` sau các thay đổi của tuần 07 (API riêng ở cổng 5217 nối vào `qtkd_test`).
Chuỗi mã HTTP trùng lần chạy ở tuần 06: 201, 400, 201, 400, 200, 201, 200, 409, 409, 201, 201, 409, 400, 404, 200.
