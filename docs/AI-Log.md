# Nhật ký sử dụng AI trong mã nguồn

Nhật ký này ghi phần Codex hỗ trợ trên nhánh bàn giao. Các phần đã có trên GitHub giữ tác giả và lịch sử gốc. Hồ sơ AI dùng để soạn SRS, System Modeling và tài liệu kiến trúc được lưu với tài liệu thiết kế.

| Lời nhắc thực tế | Mã AI đề xuất | Kết quả tự rà và thay đổi | Người duyệt |
|---|---|---|---|
| “chi tiết phần việc từng tv cần làm để gom lại cho dễ và nhớ là xét trên trạng thái hiện tại của github các thứ ấy nha”, sau đó “thôi, nói thật là đợi mấy bố kia thì biết khi nào xong được, làm hết giúp t đi,” | Tích hợp thứ tự khóa chuyến trước khi cập nhật phiếu trong [DAL](../DAL/GiaoDich/SucChuaRepository.cs) và [SQL hủy phiếu](../database/04_job_huy_phieu.sql). | Chọn khóa PK chuyến trùng với BM1–BM3. Giữ thay đổi trạng thái và ghi audit trong một giao dịch, bổ sung kiểm tra lại cấu hình và [test procedure thật](../Tests/DAL/HuyPhieuQuaHanSqlTests.cs). | Chờ thành viên nhóm review PR. |
| Cùng yêu cầu tiếp quản và hoàn thành các việc của từng thành viên. | Tra phiếu theo hành khách trong [BLL](../BLL/GiaoDich/DatVeService.cs), [DAL](../DAL/GiaoDich/PhieuDatChoRepository.cs) và [BM3](../Web/Views/DatVe/TraCuuPhieu.cshtml). | Giữ đường tra bằng mã phiếu, kiểm tra định dạng và quyền, truyền CMND/điện thoại trong POST. [Test HTTP](../Tests/Http/GiaoDichHttpTests.cs) bao phủ hai tiêu chí, trường rỗng và cặp không khớp. | Chờ thành viên nhóm review PR. |

Ví dụ mã đề xuất được đưa vào DAL giao dịch:

```csharp
var khoaChuyen = coKhoa ? "WITH (UPDLOCK, HOLDLOCK, INDEX(PK_CHUYENBAY))" : "";
```

Ví dụ mã được đưa vào tra cứu theo hành khách:

```sql
WHERE (@CMND IS NULL OR CMND = @CMND)
  AND (@DienThoai IS NULL OR DienThoai = @DienThoai)
ORDER BY NgayDat DESC, MaPhieuDat DESC
```

Hai thay đổi nằm trong commit [`f571f34`](https://github.com/MichaelSkyman/AirlineBookingSystem/commit/f571f348bcf7b9d98368d4d0630f44b6940063ea) và [PR #15](https://github.com/MichaelSkyman/AirlineBookingSystem/pull/15). Cả hai nhóm kiểm thử mới đạt trong lượt 388/388 ca trên SQL Server. Xem [Test Report](Test-Report.md) để biết môi trường và kết quả. Cột người duyệt chỉ được cập nhật khi có xác nhận của thành viên nhóm.
