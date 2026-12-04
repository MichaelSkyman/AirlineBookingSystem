# Cơ sở dữ liệu

## Thứ tự chạy
| File | Nội dung | Phụ trách |
|---|---|---|
| `00_tao_database.sql` | Tạo CSDL `AirlineBooking` | |
| `01_schema.sql` | 10 bảng, ràng buộc, 8 chỉ mục, mặc định HANGVE và THAMSO | TV2 |
| `02_seed_flight.sql` | Dữ liệu mẫu khai thác bay | TV3 |
| `03_seed_system.sql` | Dữ liệu mẫu người dùng, vé, phiếu | TV4 |
| `04_job_huy_phieu.sql` | Tác vụ hủy phiếu 00:00 | TV5 |

## Chạy bằng sqlcmd
Luôn có `-I` (bật QUOTED_IDENTIFIER) và `-f 65001` (UTF-8):

    sqlcmd -S localhost -U sa -C -I -b -f 65001 -i 00_tao_database.sql
    sqlcmd -S localhost -U sa -C -I -b -f 65001 -d AirlineBooking -i 01_schema.sql

Thiếu `-I`, mọi lệnh INSERT/UPDATE/DELETE trên bảng `VE` sẽ lỗi 1934 vì bảng có chỉ mục duy nhất có điều kiện.
Dùng `sqlcmd` với SQL Server Express thì thay `-U sa` bằng `-E`.

## Kiểm tra ràng buộc
    sqlcmd -S localhost -U sa -C -I -b -f 65001 -d AirlineBooking -i kiem_tra/kiem_tra_schema.sql

Script thử 12 trường hợp phải bị chặn và công thức ghế trống, sau đó rollback toàn bộ.

## SQL Server bằng Docker (tùy chọn)
Sao chép `.env.example` thành `.env`, đặt mật khẩu, rồi chạy `docker compose --env-file .env up -d`.
