# Coding Guideline · Airline Booking System

## 1. Cấu trúc và phụ thuộc

- Web nhận yêu cầu, xác thực quyền, kiểm tra dữ liệu biểu mẫu và trả view hoặc chuyển trang.
- BLL giữ quy tắc nghiệp vụ. DAL truy cập SQL Server qua `IDbSession`. Common chứa DTO, quyền và hằng dùng chung.
- Theo chiều Web → BLL → DAL. `Program.cs` là điểm cấu hình kết nối và khởi tạo các lớp phụ thuộc của ứng dụng. Đăng ký service hoặc repository ở `DependencyInjection.cs` của tầng tương ứng.
- Dùng `CancellationToken` xuyên các lời gọi bất đồng bộ. Dùng `await using` với lệnh và trình đọc dữ liệu hỗ trợ giải phóng bất đồng bộ.

## 2. Tên và cách trình bày

- Giữ cách viết tên hiện tại của hệ thống. Dùng PascalCase cho kiểu và thành viên công khai, camelCase cho biến cục bộ và tham số, hậu tố `Async` cho phương thức bất đồng bộ.
- Tuân theo `.editorconfig` của repo. Viết chú thích cho quy tắc nghiệp vụ hoặc quyết định cần giải thích.

## 3. Dữ liệu, giao dịch và quyền

- Bắt giá trị đầu vào bằng tham số SQL có kiểu dữ liệu rõ ràng. Đọc quy định từ `THAMSO`. Dùng `IDongHo` cho giờ nghiệp vụ trong C# và giữ ngày lịch UTC+7 nhất quán khi xử lý trong SQL.
- Gộp cập nhật nghiệp vụ và nhật ký vào cùng giao dịch. Nếu stored procedure sở hữu giao dịch, gọi procedure một lần qua DAL.
- Kiểm tra role ở endpoint và lấy tác nhân từ phiên đã xác thực. Dùng POST kèm chống giả mạo yêu cầu cho thao tác cập nhật. Dùng quyền tương ứng khi hiện nút trên giao diện.
- Đặt chuỗi kết nối và bí mật trong user-secrets hoặc biến môi trường của máy triển khai.

## 4. Biểu mẫu BM1–BM5

- Dùng layout chung, tiêu đề rõ, label gắn với điều khiển, thông báo validation cạnh trường và thông báo chung ở layout.
- Dùng bảng trong vùng `.table-responsive`, và cho nhóm nút xuống dòng khi cần. Kiểm tra ở 1366 × 768.
- Dùng `.d-print-none` với vùng điều khiển chỉ dành cho giao diện. Kiểm tra nội dung biểu mẫu, bảng và tiêu đề trong bản xem trước bằng Ctrl+P.
- Giữ phím F1 mở trợ giúp chung. Tránh gán phím tắt trùng với hành vi nhập liệu.
- `layout-tv5.js` xử lý Ctrl+S, Esc và Enter cho biểu mẫu POST có trường nhập và nút `btn-primary`. Ctrl+S và Esc chỉ chạy khi focus nằm trong biểu mẫu. Sau Esc, trường `select` và `ThanhToan` nhận sự kiện `change`, nên phần tính toán phụ thuộc phải nghe sự kiện này. Màn hình tự xử lý phím phải gọi `preventDefault()`.

## 5. Kiểm thử và gộp code

- Làm trên nhánh `feature/*`; mở pull request vào `develop`.
- Kiểm tra các file đã stage. Chạy build, test liên quan và thao tác UI trên dữ liệu thử. Ghi rõ môi trường và kết quả đã quan sát trong pull request.

## 6. Kiểm tra tác vụ hủy phiếu

- Cài lại `database/04_job_huy_phieu.sql` trên CSDL phát triển sau khi cập nhật mã nguồn. Procedure có tham số người thực hiện mặc định `NULL`, nên lời gọi đã đăng ký trong Windows Task Scheduler dùng được.
- Chạy `database/kiem_tra/kiem_tra_job_huy_phieu.sql` trên CSDL test có seed ban đầu. Script kiểm tra quét tự động và quét có người thực hiện rồi rollback.
- Kiểm tra nút quét và thông báo bằng vai trò Quản trị hệ thống, Quản lý và Nhân viên bán vé. Dùng dữ liệu demo khi xác nhận quét và thử quét lại để đối chiếu số phiếu.
