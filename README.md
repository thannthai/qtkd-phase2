# QTKD – Phase 2 (Tuần 05–07)

Hệ thống QTKD: quản lý Customer, Contract, PriceList/PriceItem và thao tác gửi hợp đồng trình duyệt (US03).
Công nghệ: C# · .NET 8 · ASP.NET Core Web API · EF Core 8 · PostgreSQL 16 · xUnit (tuần 07).

## Cấu trúc

```
src/QTKD.Api/   mã nguồn API (Controllers, Services, Data, Domain, Dtos)
tests/          kiểm thử (tuần 07)
docs/           thiết kế / API / minh chứng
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

  Nếu muốn chạy lại từ dữ liệu sạch: `docker compose down -v && docker compose up -d --wait && dotnet ef database update --project src/QTKD.Api`.

## Trạng thái

- Tuần 05: nền tảng + GET `/api/customers`, GET `/api/contracts/{id}` — xong.
- Tuần 06: Customer/Contract/Pricing, US03 gửi trình duyệt (CTR-01/02/03) — xong; chưa có xác thực (AC01) và chưa có Approval đầy đủ (xem giới hạn trong `docs/api.md`).
- Tuần 07: chưa làm (thư mục `tests/` còn trống).

Sơ đồ thành phần: [docs/architecture.md](docs/architecture.md)
