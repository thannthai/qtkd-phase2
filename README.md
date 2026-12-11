# QTKD – Phase 2 (Tuần 05–07)

Hệ thống QTKD: quản lý Customer, Contract, PriceList/PriceItem và thao tác gửi hợp đồng trình duyệt (US03).
Công nghệ: C# · .NET 8 · ASP.NET Core Web API · EF Core 8 · PostgreSQL 16 · xUnit (tuần 07).

## Cấu trúc

```
src/QTKD.Api/                    mã nguồn API (Controllers, Services, Data, Domain, Dtos)
tests/QTKD.UnitTests/            unit test CTR-01/02/03 (không dùng database)
tests/QTKD.IntegrationTests/     test tích hợp: API thật + PostgreSQL riêng (qtkd_test)
docs/                            thiết kế, API, báo cáo kiểm thử, minh chứng (docs/test-results/)
```

## Yêu cầu

- .NET SDK 8 (repo ghim 8.0.403 trong `global.json`)
- Docker (để chạy PostgreSQL)

## Cấu hình database

1. Tạo file `.env` từ mẫu và đặt mật khẩu (file `.env` đã được gitignore):

   ```bash
   cp .env.example .env      # sửa POSTGRES_PASSWORD
   docker compose up -d --wait
   ```

   PostgreSQL chạy ở `localhost:5434` (không dùng 5432 để tránh trùng với Postgres khác trên máy).
   Nếu cổng 5434 đã bị chiếm, đổi `POSTGRES_PORT` trong `.env` rồi dùng cùng cổng đó ở bước 2.
2. Lưu chuỗi kết nối vào user-secrets (không đưa mật khẩu lên Git), dùng cùng mật khẩu và cổng ở `.env`:

   ```bash
   dotnet user-secrets set "ConnectionStrings:QtkdDb" \
     "Host=localhost;Port=5434;Database=qtkd;Username=qtkd;Password=<POSTGRES_PASSWORD>" \
     --project src/QTKD.Api
   ```

## Chạy migration và khởi động API

```bash
dotnet tool restore
dotnet ef database update --project src/QTKD.Api
dotnet run --project src/QTKD.Api --launch-profile http
```

Migration tạo các bảng Customers, Contracts, PriceLists, PriceItems (tuần 05) và ContractAttachments,
ContractSubmissions (tuần 06), đồng thời nạp dữ liệu mẫu:
2 Customer, 1 Contract `HD-2026-018` (Draft), 1 PriceList có 2 PriceItem.
Mã dịch vụ và đơn giá trong dữ liệu mẫu chỉ là minh họa.

Swagger: http://localhost:5216/swagger

> **Lỗi `MSB4062 ... Microsoft.NET.ProjectData.Tasks` khi build trong terminal của VS Code?**
> Extension C# Dev Kit đặt hai biến môi trường làm MSBuild nạp nhầm targets của .NET 10. Chạy
> `unset CustomAfterMicrosoftCommonTargets CustomAfterMicrosoftCommonCrossTargetingTargets`
> trong terminal đó, hoặc build từ Terminal ngoài VS Code.

## Thử endpoint

```bash
curl http://localhost:5216/api/customers
curl http://localhost:5216/api/contracts/aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa   # 200
curl -i http://localhost:5216/api/contracts/00000000-0000-0000-0000-000000000001 # 404
```

Đối chiếu với database:

```bash
docker exec qtkd-postgres psql -U qtkd -d qtkd -c 'select * from "Customers"' -c 'select * from "Contracts"'
```

## Tuần 06 – Chức năng nghiệp vụ

API gồm Customer (tạo, xem danh sách/chi tiết, cập nhật), Contract (tạo, xem, cập nhật, thêm tệp đính kèm,
**gửi trình duyệt** `POST /api/contracts/{id}/submit`) và Pricing (PriceList, PriceItem).
Các quy tắc CTR-01, CTR-02, CTR-03 nằm trong `src/QTKD.Api/Domain/ContractRules.cs` và được gọi từ
`Services/ContractService.cs`.

- Tài liệu API (request/response mẫu, mẫu lỗi, bảng đối chiếu US03/AC/CTR với mã nguồn,
  **giả định và giới hạn**): [docs/api.md](docs/api.md)
- Chạy demo luồng Customer → Contract → Submit (có cả trường hợp thất bại và thành công), với API đang chạy:

  ```bash
  bash docs/demo-tuan06.sh
  ```

  Dọn dữ liệu test về đúng dữ liệu mẫu (không cần tắt API): `bash docs/reset-db.sh`.
  Reset hoàn toàn: `docker compose down -v && docker compose up -d --wait && dotnet ef database update --project src/QTKD.Api`.

## Tuần 07 – Kiểm thử

Bộ test gồm 55 test: **22 unit test** (CTR-01/02/03, không cần database) và **33 integration test**
(gọi API thật qua `WebApplicationFactory`, kiểm tra cả mã HTTP, nội dung trả về và dữ liệu trong database).
Các test `TC01`–`TC08` trong đề nằm ở `tests/QTKD.IntegrationTests/Tests/` (tên phương thức bắt đầu bằng `TC01_`…`TC08_`).

**Chạy test** (cần container PostgreSQL đang chạy, xem mục *Cấu hình database*):

```bash
dotnet test                                  # tất cả (55 test)
dotnet test --filter "Category=Unit"         # chỉ unit test (22), không cần database
dotnet test --filter "Category=Integration"  # chỉ test tích hợp (33)
dotnet test --filter "TC=TC06"               # chỉ một TC trong đề (TC01..TC08)
```

(Khi lọc, project không có test khớp sẽ in dòng `No test matches the given testcase filter`; đó chỉ là thông báo, không phải lỗi.)

- Test tích hợp dùng database **`qtkd_test`** riêng trên cùng container, **bị xóa và dựng lại bằng migration mỗi lần chạy**;
  không bao giờ đụng vào database `qtkd`. Chuỗi kết nối lấy từ biến môi trường `QTKD_TEST_CONNECTION`
  hoặc suy ra từ user-secrets đã cấu hình ở trên (đổi tên database thành `qtkd_test`).
  Tên database bắt buộc kết thúc bằng `_test`, nếu không test từ chối chạy.
- Ví dụ khi không dùng user-secrets (máy mới / CI):
  `QTKD_TEST_CONNECTION="Host=localhost;Port=5434;Database=qtkd_test;Username=qtkd;Password=<POSTGRES_PASSWORD>" dotnet test`
- Lưu kết quả dạng TRX: `dotnet test --logger "trx;LogFileName=results.trx" --results-directory docs/test-results`.
- Báo cáo (bảng TC01–TC08 Pass/Fail, lỗi đã tìm thấy, lỗi còn tồn tại, các tình huống đã thử):
  [docs/test-report.md](docs/test-report.md). Minh chứng lần chạy: [docs/test-results/](docs/test-results/).

**Demo cuối: clone → cấu hình → migration → chạy API → chạy test**

```bash
git clone <repo-url> qtkd && cd qtkd
cp .env.example .env                       # sửa POSTGRES_PASSWORD
docker compose up -d --wait
dotnet user-secrets set "ConnectionStrings:QtkdDb" "Host=localhost;Port=5434;Database=qtkd;Username=qtkd;Password=<POSTGRES_PASSWORD>" --project src/QTKD.Api
dotnet tool restore && dotnet ef database update --project src/QTKD.Api
dotnet run --project src/QTKD.Api --launch-profile http     # terminal 1
dotnet test                                                 # terminal 2
```

> **Nếu máy đã có sẵn container `qtkd-postgres`** từ lần chạy trước: hãy dùng lại đúng `POSTGRES_PASSWORD` và cổng đã cấu hình
> (đổi mật khẩu trong `.env` không có tác dụng với volume dữ liệu cũ), hoặc chạy `docker compose down -v` trước để tạo mới từ đầu.
> Nếu build trong terminal của VS Code gặp lỗi `MSB4062`, xem ghi chú ở trên (hai biến `CustomAfter…`).

## Trạng thái

- Tuần 05: nền tảng + GET `/api/customers`, GET `/api/contracts/{id}` — xong.
- Tuần 06: Customer/Contract/Pricing, US03 gửi trình duyệt (CTR-01/02/03) — xong; chưa có xác thực (AC01) và chưa có Approval đầy đủ (xem giới hạn trong `docs/api.md`).
- Tuần 07: 55/55 test đạt (22 unit + 33 integration); đã chạy lại luồng demo tuần 06.
  Lỗi còn tồn tại và giới hạn: xem `docs/test-report.md` mục 7.

Sơ đồ thành phần: [docs/architecture.md](docs/architecture.md)
