#!/usr/bin/env bash
# Demo luồng tuần 06 (đề mục 4.3 bước 13):
#   tạo Customer -> tạo Contract Draft -> gửi khi thiếu dữ liệu (thất bại)
#   -> bổ sung dữ liệu -> gửi lại (thành công) -> xem trạng thái trong database
# Kèm: gửi lần hai (CTR/AC05), sửa khi PendingApproval (CTR-01), Pricing.
#
# Yêu cầu: API đang chạy (mặc định http://localhost:5216), container qtkd-postgres đang chạy.
# Chạy:    bash docs/demo-tuan06.sh
set -u
API="${API:-http://localhost:5216}"
DB_CONTAINER="${DB_CONTAINER:-qtkd-postgres}"
DB_NAME="${DB_NAME:-qtkd}"            # đổi sang qtkd_test để demo trên database kiểm thử
SUFFIX="$(date +%H%M%S)"   # để số hợp đồng không trùng giữa các lần chạy

say()  { printf '\n\033[1;36m=== %s\033[0m\n' "$*"; }
# call METHOD PATH [JSON]  -> in "HTTP <code>" và body; lưu body vào $BODY, mã vào $CODE
call() {
  local method="$1" path="$2" data="${3:-}"
  local out
  if [ -n "$data" ]; then
    out=$(curl -s -w $'\n%{http_code}' -X "$method" "$API$path" -H 'Content-Type: application/json' -d "$data")
  else
    out=$(curl -s -w $'\n%{http_code}' -X "$method" "$API$path")
  fi
  CODE="${out##*$'\n'}"; BODY="${out%$'\n'*}"
  printf 'HTTP %s\n' "$CODE"
  printf '%s' "$BODY" | python3 -m json.tool 2>/dev/null || printf '%s\n' "$BODY"
}
field() { printf '%s' "$BODY" | python3 -c "import sys,json; print(json.load(sys.stdin)$1)"; }
# sql "câu 1" ["câu 2" ...] -> chạy lần lượt từng câu truy vấn trong PostgreSQL
sql()   { local a=(); for q in "$@"; do a+=(-c "$q"); done; docker exec "$DB_CONTAINER" psql -U qtkd -d "$DB_NAME" "${a[@]}"; }

say "1. Tạo Customer"
call POST /api/customers '{"name":"Công ty Demo '"$SUFFIX"'"}'
CUST=$(field "['id']")

say "1b. Tạo Customer thiếu tên -> 400"
call POST /api/customers '{"name":""}'

say "2. Tạo Contract ở trạng thái Draft (chưa có nội dung và tệp)"
call POST /api/contracts '{"contractNo":"HD-DEMO-'"$SUFFIX"'","customerId":"'"$CUST"'","startDate":"2026-10-01","endDate":"2027-09-30"}'
CT=$(field "['id']")

say "3. Gửi trình duyệt khi thiếu dữ liệu -> 400 (CTR-02), hợp đồng giữ nguyên Draft"
call POST "/api/contracts/$CT/submit"
sql "select \"ContractNo\",\"Status\" from \"Contracts\" where \"Id\"='$CT'" \
    "select count(*) as so_phien_gui from \"ContractSubmissions\" where \"ContractId\"='$CT'"

say "4. Bổ sung dữ liệu: sửa nội dung (PUT) và thêm tệp đính kèm"
call PUT "/api/contracts/$CT" '{"contractNo":"HD-DEMO-'"$SUFFIX"'","customerId":"'"$CUST"'","startDate":"2026-10-01","endDate":"2027-09-30","content":"Hợp đồng dịch vụ cảng 12 tháng"}'
call POST "/api/contracts/$CT/attachments" '{"fileName":"hop-dong-ky-ket.pdf"}'

say "5. Gửi lại -> 200, chuyển sang PendingApproval (CTR-03: không đi thẳng sang Approved)"
call POST "/api/contracts/$CT/submit" '{"comment":"Gửi duyệt lần đầu"}'

say "6. Xem trạng thái trong database"
sql "select \"ContractNo\",\"Status\" from \"Contracts\" where \"Id\"='$CT'" \
    "select \"ContractId\",\"SubmittedAt\",\"Comment\" from \"ContractSubmissions\" where \"ContractId\"='$CT'"

say "7. Gửi lần hai cùng hợp đồng -> 409, không tạo thêm phiên xử lý"
call POST "/api/contracts/$CT/submit"
sql "select count(*) as so_phien_gui from \"ContractSubmissions\" where \"ContractId\"='$CT'"

say "8. Sửa hợp đồng đang PendingApproval -> 409 (CTR-01), dữ liệu giữ nguyên"
call PUT "/api/contracts/$CT" '{"contractNo":"HD-DEMO-'"$SUFFIX"'","customerId":"'"$CUST"'","startDate":"2026-10-01","endDate":"2027-09-30","content":"NỘI DUNG BỊ SỬA TRÁI PHÉP"}'
sql "select \"Content\" from \"Contracts\" where \"Id\"='$CT'"

say "9. Pricing: tạo PriceList, thêm PriceItem, các trường hợp lỗi"
call POST /api/pricelists '{"name":"Bảng giá demo '"$SUFFIX"'","effectiveDate":"2026-10-01"}'
PL=$(field "['id']")
call POST "/api/pricelists/$PL/items" '{"serviceCode":"PORT-HANDLING","unitPrice":150000}'
echo "-- trùng mã dịch vụ -> 409";  call POST "/api/pricelists/$PL/items" '{"serviceCode":"PORT-HANDLING","unitPrice":160000}'
echo "-- đơn giá <= 0 -> 400";      call POST "/api/pricelists/$PL/items" '{"serviceCode":"PORT-X","unitPrice":0}'
echo "-- bảng giá không tồn tại -> 404"; call POST "/api/pricelists/00000000-0000-0000-0000-000000000001/items" '{"serviceCode":"A","unitPrice":1}'
call GET "/api/pricelists/$PL"

say "Xong. (Chạy lại script được: số hợp đồng tự đổi theo giờ.)"
