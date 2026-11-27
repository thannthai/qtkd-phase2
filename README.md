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
   PostgreSQL chạy ở `localhost:5433` (không dùng 5432 để tránh trùng với Postgres khác trên máy).
2. Lưu chuỗi kết nối vào user-secrets (không đưa mật khẩu lên Git), dùng cùng mật khẩu ở `.env`:
   ```bash
   dotnet user-secrets set "ConnectionStrings:QtkdDb" \
     "Host=localhost;Port=5433;Database=qtkd;Username=qtkd;Password=<POSTGRES_PASSWORD>" \
     --project src/QTKD.Api
   ```

## Chạy migration và khởi động API

```bash
dotnet tool restore
dotnet ef database update --project src/QTKD.Api
dotnet run --project src/QTKD.Api --launch-profile http
```

Migration tạo 4 bảng (Customers, Contracts, PriceLists, PriceItems) và nạp dữ liệu mẫu:
2 Customer, 1 Contract `HD-2026-018` (Draft), 1 PriceList có 2 PriceItem.
Mã dịch vụ và đơn giá trong dữ liệu mẫu chỉ là minh họa.

Swagger: http://localhost:5216/swagger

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

## Trạng thái

- Tuần 05: nền tảng + GET `/api/customers`, GET `/api/contracts/{id}` — xong.
- Tuần 06, 07: chưa làm.

Sơ đồ thành phần: [docs/architecture.md](docs/architecture.md)
