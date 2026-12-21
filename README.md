# Airline Booking System (SE104)

Ứng dụng bán vé máy bay tại quầy, dùng ASP.NET Core MVC (.NET 8), ADO.NET và SQL Server.

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `Web` | Controller, View và cấu hình ứng dụng |
| `BLL` | Dịch vụ và quy tắc nghiệp vụ |
| `DAL` | DbSession và repository |
| `Common` | DTO, quyền, hằng, lỗi và đồng hồ UTC+7 |
| `Tests` | xUnit, kiểm thử SQL và HTTP |
| `database` | Tạo CSDL, dữ liệu mẫu, job và script kiểm tra |

## Chạy từ bản clone mới

1. Cài .NET SDK 8, SQL Server 2022 hoặc SQL Server Express và `sqlcmd`.
2. Clone repo, mở terminal ở thư mục chứa `AirlineBookingSystem.sln`, rồi dựng DB theo [hướng dẫn CSDL](database/README.md).
3. Đặt chuỗi kết nối qua user-secrets. Ví dụ dưới đây dùng SQL Authentication:

   ```powershell
   dotnet user-secrets --project Web set "ConnectionStrings:AirlineBooking" "Server=localhost,1433;Database=AirlineBooking;User Id=sa;Password=<mat-khau-cuc-bo>;TrustServerCertificate=True"
   ```

   Nếu dùng Windows Authentication với SQL Server Express:

   ```powershell
   dotnet user-secrets --project Web set "ConnectionStrings:AirlineBooking" "Server=.\SQLEXPRESS;Database=AirlineBooking;Integrated Security=True;TrustServerCertificate=True"
   ```

4. Chạy `dotnet run --project Web --launch-profile http` và mở <http://localhost:5033>. Profile `https` dùng <https://localhost:7074> với chứng chỉ phát triển .NET.
5. Đăng nhập bằng một [tài khoản demo](docs/tv3-kiem-thu-va-du-lieu-demo.md). Chỉ dùng các tài khoản seed trong môi trường phát triển và demo. Có thể bấm F1 để xem trợ giúp.

## Kiểm thử

```powershell
dotnet build AirlineBookingSystem.sln --configuration Release
dotnet test AirlineBookingSystem.sln --configuration Release --no-build
```

Đặt `AIRLINE_TEST_DB` tới SQL Server kiểm thử. Fixture cần quyền tạo và xóa DB thử riêng. Khi thiếu biến này, các ca SQL và HTTP tích hợp được bỏ qua. Workflow [CI](.github/workflows/ci.yml) dùng container SQL Server riêng.

## Hồ sơ bàn giao

- [Coding guideline](docs/Coding_Guideline.md)
- [CSDL, script và cách cài lịch Windows](database/README.md)
- [Nhật ký sử dụng AI](docs/AI-Log.md)
- [Báo cáo Design-to-Code](docs/Design-to-Code.md)
- [Test Report và bằng chứng kiểm thử](docs/Test-Report.md)
- [Kịch bản và dữ liệu demo](docs/tv3-kiem-thu-va-du-lieu-demo.md)

## Quy ước tích hợp

`develop` nhận các pull request tích hợp, `main` dùng cho bản phát hành. Xem [Coding guideline](docs/Coding_Guideline.md) để biết chiều phụ thuộc và quy tắc giao dịch.
