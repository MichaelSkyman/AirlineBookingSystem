# Tài liệu Kiểm thử Chéo & Bộ Dữ Liệu Demo Chuẩn (Thành viên 3)

Tài liệu phục vụ Phase 3 & Phase 4 của Thành viên 3 theo [task.md](file:///d:/STUDY/UIT/HK_5/SE104/AirlineBookingSystem/docs/tasks/task.md): tổng hợp kết quả kiểm thử chéo 4.2/4.3 của TV4, các điểm đối chiếu cho nhóm và bộ dữ liệu + kịch bản demo chuẩn cho buổi bảo vệ.

---

## 1. Kết quả rà soát & Test chéo 4.2, 4.3 (TV4)

Bộ test tự động bổ sung tại [TestCheoGiaoDichTv3Tests.cs](file:///d:/STUDY/UIT/HK_5/SE104/AirlineBookingSystem/Tests/BLL/TestCheoGiaoDichTv3Tests.cs) kiểm tra hộp đen và giá trị biên cho `BanVeService`, `DatVeService`, `QuyTacHanhKhach`:

| Hạng mục kiểm tra | Giá trị biên / Ca test | Kết quả trên code TV4 |
|---|---|---|
| **BR-2.2** Giờ khởi hành khi bán vé | `NgayGioKhoiHanh - 1 giây` (bán được) vs đúng `NgayGioKhoiHanh` (bị chặn 400) | Đạt |
| **BR-2.4** Ghế cuối khi bán vé | `SoGheTrong = 1` (bán thành công) vs `SoGheTrong = 0` (trả HTTP 409) | Đạt |
| **BR-2.5, BR-6.5** Xuất vé từ phiếu | Giữ nguyên giá chốt trên phiếu khi `HANGVE.TiLeDonGia` thay đổi; vẫn xuất được khi `SoGheTrong = 0`; chặn khi phiếu ở trạng thái `2` hoặc `3` | Đạt |
| **BR-2.6 / BR-3.3** Mã chứng từ | Sai độ dài `14`/`16`, sai tiền tố `PD`/`VE`, ký tự không phải số ở 13 ký tự cuối → HTTP 400 | Đạt |
| **BR-3.1** Biên nửa đêm QĐ3 | `D_kh - 1` lúc `23:59:59` (đặt được) vs `00:00:00` ngày `D_kh` (bị chặn 400); cập nhật `THAMSO` có hiệu lực ngay | Đạt |
| **BR-3.5** Hủy phiếu thủ công | Chặn `409` khi phiếu đã `DaXuatVe (2)` hoặc `DaHuy (3)` | Đạt |
| **BR-2.3** Hành khách | CMND `8/9/10/12/13` số; SĐT `9/10/11` số, không bắt đầu bằng `0` | Đạt |

### Lưu ý / Khoảng trống nhỏ cần thống nhất trước khi đóng gói (Phase 4)
1. **TV4 (`4.2`, `4.3`)**:
   - `QuyTacHanhKhach` không `Trim()` `CMND` và `DienThoai` (có test chủ đích từ chối khoảng trắng cuối); khi nhập liệu tại quầy cần chú ý không dính khoảng trắng.
   - `BR-2.1` ở BLL đang báo hết chỗ (`409`) mà chưa kèm gợi ý hạng vé khác còn ghế; `REQ-3.5` ở Web mới tìm phiếu theo `MaPhieuDat`, chưa có màn hình tìm phiếu theo `CMND`/`DienThoai`.
2. **TV2 (`4.4`, `4.5`)**:
   - `TraCuuService` chưa giới hạn khoảng ngày tra cứu tối đa 1 năm (`BR-4.2`) và khi không nhập khoảng ngày vẫn có thể hiển thị chuyến sáng hôm nay đã khởi hành (`BR-4.1`).
   - `BaoCaoService` chưa chặn kỳ báo cáo ở tương lai và chưa gắn ghi chú *"Số liệu tạm tính đến..."* cho tháng/năm hiện tại (`BR-5.2`).
3. **TV5 (`_Layout.cshtml`)**:
   - Menu trái trên `origin/develop` mới có link của TV4 (`BanVe`, `DatVe`); nhánh TV3 đã bổ sung thêm link `ChuyenBay` và `QuyDinh` vào [_Layout.cshtml](file:///d:/STUDY/UIT/HK_5/SE104/AirlineBookingSystem/Web/Views/Shared/_Layout.cshtml) và [Home/Index.cshtml](file:///d:/STUDY/UIT/HK_5/SE104/AirlineBookingSystem/Web/Views/Home/Index.cshtml). Cần TV5/nhóm bổ sung nốt link `TraCuu`, `BaoCao`, `TaiKhoan` vào menu trái nếu dùng chung layout.

---

## 2. Bộ dữ liệu Demo chuẩn (`01_schema.sql` → `04_job_huy_phieu.sql`)

Chạy tuần tự trong thư mục `database/`:
1. `00_tao_database.sql`
2. `01_schema.sql` (2 hạng vé `HV1` 105%, `HV2` 100%, 9 tham số `THAMSO`)
3. `02_seed_flight.sql` (10 sân bay hoạt động, 13 chuyến bay dùng mốc ngày tương đối theo `SYSDATETIME()`)
4. `03_seed_system.sql` (4 tài khoản demo + 4 vé + 4 phiếu đặt mẫu)
5. `04_job_huy_phieu.sql` (stored procedure `dbo.usp_HuyPhieuQuaHan`)

### Tài khoản demo (từ `03_seed_system.sql`)
- Điều hành lịch bay (demo 4.1): `tv4.demo.dieuhanh` / `Tv4DemoDieuHanh2026!`
- Bán vé (demo 4.2, 4.3): `tv4.demo.banve` / `Tv4DemoBanVe2026!`
- Quản lý (demo toàn bộ, 4.5, 4.6): `tv4.demo.quanly` / `Tv4DemoQuanLy2026!`
- Quản trị hệ thống (demo UC7/UC8): `tv4.demo.quantri` / `Tv4DemoQuanTri2026!`

### Dữ liệu chuyến bay tiêu biểu (từ `02_seed_flight.sql`)
| Mã chuyến | Tuyến & Trung gian | Mốc khởi hành | Sức chứa | Mục đích demo |
|---|---|---|---|---|
| `VN101` | `SGN → HAN` (bay thẳng) | `+3 ngày 08:00` | `HV1: 10`, `HV2: 30` | `03_seed_system.sql` gắn sẵn 4 vé + 2 phiếu chờ (`PD2026120599105/106`) ⇒ `HV1` còn đúng **4 ghế trống**; đồng thời demo chặn sửa/xóa (`BR-1.7`) |
| `VN102` | `SGN → HAN` (dừng `DAD` 15p) | `+5 ngày 13:30` | `HV1: 12`, `HV2: 40` | Chuyến chưa có giao dịch có 1 sân bay trung gian; demo xem chi tiết & sửa lịch |
| `VN103` | `HAN → PQC` (dừng `DAD` 15p, `SGN` 20p) | `+7 ngày 09:15` | `HV1: 16`, `HV2: 48` | Demo đủ 2 sân bay trung gian tối đa theo QĐ1 |
| `VN108` | `SGN → DLI` | `+1 ngày 19:30` | `HV1: 6`, `HV2: 18` | Biên đúng QĐ3: còn 1 ngày trước khởi hành (đặt chỗ được) |
| `VN109` | `HPH → SGN` | `Hôm nay 23:55` | `HV1: 6`, `HV2: 20` | Chỉ cho bán vé trực tiếp, bị chặn đặt giữ chỗ theo QĐ3 |
| `VN110` | `HAN → CXR` | `+35 ngày 11:00` | `HV1: 10`, `HV2: 30` | Ngoài khoảng 30 ngày mặc định của BM4; dùng demo xóa mềm (`DaXoa = 1`) |
| `VN111` | `SGN → HUI` | `-1 ngày 09:00` | `HV1: 10`, `HV2: 30` | Đã khởi hành, 0 vé: chặn bán vé quá khứ (`BR-2.2`) & hiện dòng 0 vé ở BM5.1 |
| `VN113` | `SGN → VCA` | `+6 ngày 16:00` | `HV1: 2`, `HV2: 4` | Ít ghế để demo hết chỗ / tranh chấp ghế cuối |

---

## 3. Kịch bản Demo nhanh cho TV3 (4.1 & 4.6)

1. **Demo 4.1 (`/chuyen-bay`)** bằng `tv4.demo.dieuhanh`:
   - Mở `Nhận lịch chuyến bay mới` → nhập `VN209`, kiểm tra blur check mã hợp lệ, thêm 2 sân bay trung gian, nhập số ghế các hạng xem tổng ghế nhảy tự động → nhấn `Lưu` (`Ctrl+S`).
   - Thử sửa `VN101` (nút Sửa/Xóa bị ẩn, truy cập URL `/chuyen-bay/VN101/sua` bị chặn theo `BR-1.7`).
   - Sửa `VN209` vừa tạo và xóa mềm `VN110`.
2. **Demo 4.6 (`/quy-dinh`)** bằng `tv4.demo.quanly`:
   - Thử thêm sân bay thứ 11 khi `SoSanBayToiDa = 10` → bị chặn theo `BR-6.3`.
   - Tăng `SoSanBayToiDa` từ `10 → 12` và `ThoiGianBayToiThieu` từ `30 → 45` → bấm `Lưu` xem bảng tóm tắt **Giá trị cũ → Giá trị mới** → bấm `Xác nhận` (kiểm tra bảng `NHATKY`).
   - Thêm mới sân bay `UIH` (Phù Cát - Bình Định) thành công; thử xóa `SGN` bị chặn (`BR-6.4`); mở 2 tab cùng sửa tham số để chứng minh bắt xung đột `RowVersion` (`BR-6.6`).
   - Kiểm tra lại `VN102` / `VN101` và các vé đã bán vẫn giữ nguyên giá trị cũ (`BR-6.5`), trong khi tạo chuyến mới `VN210` thời gian bay 40 phút sẽ bị chặn theo quy định mới `45 phút`.
