# Rà soát bảo mật & thử tải hệ thống (Thành viên 1)

Tài liệu đối chiếu các đầu việc Phase 3 & Phase 4 còn lại của TV1 trên baseline `develop` (`3502030`).

## 1. Kết quả rà soát bảo mật tĩnh (`Web`, `BLL`, `DAL`, `Common`)

| Hạng mục | Kết quả kiểm tra trên mã nguồn | Ghi chú |
|---|---|---|
| **Mặc định bắt buộc đăng nhập (SE-1)** | Đạt | `Web/Program.cs:56-57` đặt `FallbackPolicy = RequireAuthenticatedUser()`. Chỉ `HomeController.Error` (`Web/Controllers/HomeController.cs:10`) và `XacThucController.DangNhap` (`GET`/`POST`, `Web/Controllers/XacThucController.cs:13,20`) mở `[AllowAnonymous]`. |
| **Phân quyền theo vai trò (SE-3)** | Đạt | Tất cả controller nghiệp vụ đều gắn `[Authorize(Roles = ...)]`: `BanVeController`, `DatVeController`, `TraCuuController`, `BaoCaoController`, `ChuyenBayController`, `QuyDinhController`, `TaiKhoanController`, `HuyPhieuQuaHanController`. |
| **Chống CSRF / Antiforgery** | Đạt | `Web/Program.cs:24` gắn toàn cục `AutoValidateAntiforgeryTokenAttribute`; chỉ `HomeController.Error` bỏ qua bằng `[IgnoreAntiforgeryToken]`. |
| **Bảo vệ Cookie & Security Headers (SE-4)** | Đạt | Cookie đăng nhập và Session đặt `HttpOnly = true`, `SameSite = Lax`, `SecurePolicy = Always` ngoài môi trường `Development`. Gắn header `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: same-origin` và `UseHsts()` ngoài `Development`. |
| **Giới hạn tần suất (BR-2.7 / HTTP 429)** | Đạt (ghi chú phạm vi) | `GioiHanIpMiddleware` áp dụng cho mọi request không phải `GET`/`HEAD`/`OPTIONS`/`TRACE` (bao gồm `POST /dang-nhap`). `[GioiHanTaiKhoan]` gắn trên thao tác ghi của `BanVeController` và `DatVeController`. Các controller quản trị khác (`ChuyenBay`, `QuyDinh`, `TaiKhoan`, `HuyPhieuQuaHan`) dùng kiểm tra quyền + giới hạn IP. |
| **Không hard-code bí mật kết nối** | Đạt | Quét `Web/appsettings*.json` không thấy `Password`, `Pwd=`, `User Id=` hay `Integrated Security`. |
| **Dùng đồng hồ chuẩn hóa (`IDongHo`)** | Đạt | Quét `BLL/`, `Common/`, `DAL/`, `Web/` không thấy `DateTime.Now`, `DateTime.UtcNow` hay `DateTimeOffset.Now` ngoài `DongHo.cs`. |
| **Tách lớp kiến trúc** | Đạt | Quét `Web/` không thấy tham chiếu `AirlineBooking.DAL` ngoài `Program.cs`. |
| **SQL dùng tham số** | Đạt | Các chuỗi nội suy SQL trong `DAL/` (`SucChuaRepository`, `NguoiDungRepository`, `ChuyenBayRepository`, `QuyDinhRepository`, `TraCuuRepository`) chỉ nội suy danh sách cột, lock hint hoặc mảnh điều kiện cố định; giá trị đầu vào đi qua `SqlParameter`. |

## 2. Thử tải đồng thời 10–20 người dùng (Phase 3)

Bổ sung [TaiHeThongTv1HttpTests.cs](../Tests/Http/TaiHeThongTv1HttpTests.cs) (dùng `GiaoDichHttpFixture` chạy host MVC thật + SQL Server):
- Chạy 2 ca `[DbFact]` với `10` và `20` người dùng đồng thời.
- Đo `avg`, `p95`, `max` (dòng log `TV1_METRIC,<buoc>,<soNguoi>,<avg>,<p95>,<max>`) cho:
  1. `POST /dang-nhap` (kiểm tra tất cả trả `302` thành công, không lỗi `500`).
  2. `GET /tra-cuu` (kiểm tra `200`, ngưỡng `PE-1`: `p95 < 2000ms`).
  3. `GET /bao-cao` (kiểm tra `200`, ngưỡng `PE-2`: `p95 < 5000ms`).
  4. `GET /tai-khoan` bằng tài khoản `QuanLy` (kiểm tra `403` đồng thời theo `SE-3`).

> Lưu ý môi trường: máy local chưa cài .NET 8 SDK và Docker daemon chưa chạy nên bài test cần được thực thi qua GitHub Actions CI khi mở PR vào `develop`.

## 3. Checklist phát hành `main` & dựng máy demo (Phase 4)

- [ ] Merge PR sửa TV4 (`fix/tv4-br21-and-expiry-tests`) và PR TV1 (`feat/tv1-load-test-and-security-review`) vào `develop` với CI `build-test` xanh.
- [ ] Review/đóng [Issue #10](https://github.com/MichaelSkyman/AirlineBookingSystem/issues/10) và [Issue #11](https://github.com/MichaelSkyman/AirlineBookingSystem/issues/11).
- [ ] Quyết định merge hoặc bỏ qua nhánh `origin/feature/tv5-phase3` (`docs/tv5-phase3-qa.md`).
- [ ] Tạo PR phát hành `develop` → `main` (`origin/main` hiện đang dừng ở `23820a4`).
- [ ] Dựng thử trên máy mang đi demo theo `README.md` và `database/README.md` (chạy `00..05` SQL + `Web` Release).
