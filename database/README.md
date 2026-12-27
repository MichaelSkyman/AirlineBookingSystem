# Cơ sở dữ liệu

## Thứ tự chạy

| File | Nội dung | Phần phụ trách |
|---|---|---|
| `00_tao_database.sql` | Tạo CSDL `AirlineBooking` | Đóng gói CSDL |
| `01_schema.sql` | 10 bảng, ràng buộc, 8 chỉ mục và cấu hình gốc | TV2 |
| `02_seed_flight.sql` | Dữ liệu mẫu cho khai thác bay | TV3 |
| `03_seed_system.sql` | Tài khoản demo, vé và phiếu mẫu | TV4 |
| `04_job_huy_phieu.sql` | Cài procedure hủy phiếu hết hạn | TV5 |

## Chạy bằng sqlcmd

Mở PowerShell trong thư mục `database` và chạy lần lượt. Ví dụ dùng SQL Authentication, `sqlcmd` sẽ hỏi mật khẩu. Nếu dùng SQL Server Express với Windows Authentication, đặt `$MayChu = '.\SQLEXPRESS'` và thay `-U sa` bằng `-E`.

```powershell
$MayChu = 'localhost,1433'
sqlcmd -S $MayChu -U sa -C -I -b -f 65001 -d master -i 00_tao_database.sql
sqlcmd -S $MayChu -U sa -C -I -b -f 65001 -d AirlineBooking -i 01_schema.sql
sqlcmd -S $MayChu -U sa -C -I -b -f 65001 -d AirlineBooking -i 02_seed_flight.sql
sqlcmd -S $MayChu -U sa -C -I -b -f 65001 -d AirlineBooking -i 03_seed_system.sql
sqlcmd -S $MayChu -U sa -C -I -b -f 65001 -d AirlineBooking -i 04_job_huy_phieu.sql
```

Giữ `-I` để bật `QUOTED_IDENTIFIER` cho chỉ mục lọc của bảng `VE` và `-f 65001` để đọc UTF-8. Dừng nếu một lệnh trả lỗi. Script `01` dành cho DB mới. Script `02` và `03` là dữ liệu mẫu phát triển.

## Dữ liệu bổ sung cho luồng demo

Trên CSDL demo đã nạp `00`–`04`, chạy thêm `05_seed_demo_flow.sql`. Script thêm 5 chuyến tương lai (`DMSE201`–`DMSE205`), 5 vé và 5 phiếu mẫu trong một giao dịch. Chạy lại giữ nguyên bộ mẫu đã nạp.

```powershell
sqlcmd -S $MayChu -U sa -C -I -b -f 65001 -d AirlineBooking -i 05_seed_demo_flow.sql
```

Đăng nhập bằng tài khoản quản lý demo. Tra `DMSE201`, chọn hạng 2 và đặt một phiếu mới, rồi dùng mã phiếu vừa tạo để xuất vé. Với cấu hình giá gốc, hạng 2 ban đầu có 10 ghế trống và giá 1.600.000 VNĐ. Sau khi đặt còn 9 ghế trống. Sau khi xuất vé vẫn còn 9 ghế, còn doanh thu của `DMSE201` tăng từ 1.600.000 lên 3.200.000 VNĐ. Xem BM5.1 theo tháng khởi hành của `DMSE201` khi kỳ đó mở.

## Cài lịch Windows 00:00

Sau khi chạy `04`, mở PowerShell trên máy Windows múi giờ UTC+7 bằng tài khoản có quyền đăng ký task và thực thi procedure ở SQL Server cục bộ. Task dùng Windows Authentication của tài khoản chạy nó.

```powershell
.\cai_lich_huy_phieu.ps1 -Server '.\SQLEXPRESS'
Get-ScheduledTask -TaskName 'SE104-HuyPhieuQuaHan'
```

Task chạy hằng ngày lúc 00:00 và chạy bù khi máy hoạt động trở lại. Khi sửa thủ tục, chạy lại `04` trên DB tương ứng.

## Kiểm tra trên DB demo hoặc DB thử

```powershell
sqlcmd -S $MayChu -U sa -C -I -b -f 65001 -d AirlineBooking -i kiem_tra/kiem_tra_schema.sql
sqlcmd -S $MayChu -U sa -C -I -b -f 65001 -d AirlineBooking -i kiem_tra/kiem_tra_job_huy_phieu.sql
```

Script schema kiểm tra 12 trường hợp dữ liệu sai và công thức ghế trống. Script job kiểm tra quá hạn, chạy lặp và nhật ký theo tác nhân bằng dữ liệu seed. Hai script rollback dữ liệu kiểm thử.

## SQL Server bằng Docker

Sao chép `.env.example` thành `.env`, đặt mật khẩu rồi chạy `docker compose --env-file .env up -d` trong thư mục này. Khi SQL Server sẵn sàng, chạy bộ lệnh tạo DB qua cổng `1433`.


## Tên hạng vé

Seed mới dùng HV1 = Thương gia, HV2 = Phổ thông; giữ mã hạng. DB cũ có thể vẫn dùng nhãn trước đây. Chỉ sau khi chủ DB duyệt và đã sao lưu, xem dry-run trong `doi_ten_hang_mac_dinh.sql`. Không chạy script đổi tên trên DB thật theo mặc định.
