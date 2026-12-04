# Airline Booking System (SE104)

Web bán vé máy bay tại quầy: ASP.NET Core MVC (.NET 8), ba lớp, ADO.NET, SQL Server.

## Cấu trúc
| Thư mục | Nội dung |
|---|---|
| `Web` | Controller, View, Program.cs |
| `BLL` | Service nghiệp vụ |
| `DAL` | DbSession, repository |
| `Common` | DTO, hằng, lỗi nghiệp vụ, đồng hồ UTC+7 |
| `Tests` | xUnit |
| `database` | Script SQL, xem `database/README.md` |

## Chạy ứng dụng
1. Dựng CSDL theo `database/README.md`.
2. Đặt chuỗi kết nối (không ghi vào file được commit):

       dotnet user-secrets --project Web set "ConnectionStrings:AirlineBooking" "Server=localhost,1433;Database=AirlineBooking;User Id=sa;Password=...;TrustServerCertificate=True"

3. `dotnet run --project Web --launch-profile https`

## Kiểm thử
    dotnet test

Test cần SQL Server tự bỏ qua nếu chưa đặt biến môi trường `AIRLINE_TEST_DB`.

## Quy ước
- Nhánh: `main` (bản phát hành), `develop` (tích hợp), `feature/*`. Merge vào `develop` qua pull request.
- Chiều phụ thuộc: Web → BLL → DAL; mọi tầng → Common. Trong Web chỉ `Program.cs` được dùng namespace DAL.
- Repository lấy lệnh từ `IDbSession`; chỉ Service mở giao dịch (`session.ExecuteInTransactionAsync`).
- Giờ lấy từ `IDongHo`, không gọi `DateTime.Now`. Người dùng hiện tại lấy từ `IAuthContext`.
- Lỗi nghiệp vụ ném các lớp trong `Common/Loi`.
