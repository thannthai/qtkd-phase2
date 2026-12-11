#!/usr/bin/env bash
# Dọn dữ liệu test, đưa database về đúng dữ liệu mẫu của migration:
#   2 Customer, hợp đồng HD-2026-018 (Draft), bảng giá có 2 PriceItem.
# Không cần tắt API, không cần chạy lại migration.
#
# Chạy:  bash docs/reset-db.sh
#        bash docs/reset-db.sh --dry-run   # chạy thử trong giao dịch rồi hủy, không đổi dữ liệu
set -eu
DB_CONTAINER="${DB_CONTAINER:-qtkd-postgres}"
END="COMMIT;"; [ "${1:-}" = "--dry-run" ] && END="ROLLBACK;"

docker exec -i "$DB_CONTAINER" psql -U qtkd -d qtkd -v ON_ERROR_STOP=1 <<SQL
BEGIN;

-- 1) Xóa mọi thứ phát sinh khi test (thứ tự theo khóa ngoại)
DELETE FROM "ContractSubmissions";
DELETE FROM "ContractAttachments";
DELETE FROM "Contracts"  WHERE "Id" <> 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa';
DELETE FROM "PriceItems" WHERE NOT ("PriceListId" = 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb'
                                    AND "ServiceCode" IN ('PORT-HANDLING','PORT-STORAGE'));
DELETE FROM "PriceLists" WHERE "Id" <> 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';
DELETE FROM "Customers"  WHERE "Id" NOT IN ('11111111-1111-1111-1111-111111111111',
                                            '22222222-2222-2222-2222-222222222222');

-- 2) Khôi phục dữ liệu mẫu nếu đã lỡ sửa khi test
UPDATE "Customers" SET "Name"='Công ty Minh Phát', "Status"='Active' WHERE "Id"='11111111-1111-1111-1111-111111111111';
UPDATE "Customers" SET "Name"='Công ty Sông Hồng', "Status"='Active' WHERE "Id"='22222222-2222-2222-2222-222222222222';
UPDATE "Contracts" SET "ContractNo"='HD-2026-018', "CustomerId"='11111111-1111-1111-1111-111111111111',
       "StartDate"='2026-10-01', "EndDate"='2027-09-30', "Status"='Draft', "Content"=NULL
 WHERE "Id"='aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa';
UPDATE "PriceLists" SET "Name"='Bảng giá dịch vụ cảng 2026', "EffectiveDate"='2026-10-01'
 WHERE "Id"='bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb';
UPDATE "PriceItems" SET "UnitPrice"=150000 WHERE "PriceListId"='bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb' AND "ServiceCode"='PORT-HANDLING';
UPDATE "PriceItems" SET "UnitPrice"=45000  WHERE "PriceListId"='bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb' AND "ServiceCode"='PORT-STORAGE';

-- 3) Kết quả sau khi dọn
SELECT (SELECT count(*) FROM "Customers")           AS customers,
       (SELECT count(*) FROM "Contracts")           AS contracts,
       (SELECT count(*) FROM "ContractAttachments") AS attachments,
       (SELECT count(*) FROM "ContractSubmissions") AS submissions,
       (SELECT count(*) FROM "PriceLists")          AS pricelists,
       (SELECT count(*) FROM "PriceItems")          AS priceitems;
SELECT "ContractNo","Status","Content" FROM "Contracts";

$END
SQL

if [ "$END" = "ROLLBACK;" ]; then echo "(dry-run: đã hủy, dữ liệu không đổi)"; else echo "Đã dọn xong. Có thể quay lại từ Bước 1."; fi
