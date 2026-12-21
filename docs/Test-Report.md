# Báo cáo kiểm thử bàn giao

Phạm vi gồm dựng CSDL mới, build Release, kiểm thử xUnit có SQL Server, kiểm thử HTTP và các ca tích hợp liên quan đến [issue #10](https://github.com/MichaelSkyman/AirlineBookingSystem/issues/10) và [issue #11](https://github.com/MichaelSkyman/AirlineBookingSystem/issues/11).

## Kết quả trên bản bàn giao

| Hạng mục | Bằng chứng | Trạng thái |
|---|---|---|
| Build Release | `dotnet build AirlineBookingSystem.sln --configuration Release` với SDK 8.0.428 | Đạt, 0 warning và 0 error. |
| Dựng DB và đăng nhập | Script `00`–`04`, kiểm tra schema/job và mở ứng dụng với tài khoản seed | Chờ lượt xác nhận trên SQL Server. |
| xUnit và tích hợp SQL/HTTP | `dotnet test AirlineBookingSystem.sln --configuration Release --no-build` cùng `AIRLINE_TEST_DB` | Chờ lượt ghi kết quả đầy đủ. |
| BM1/QĐ6 và BM2/BM3 | Bộ test SQL của TV3/TV4, ca tranh chấp ghế cuối và khóa chuyến, issue #10 | Đang kiểm tra bản tích hợp. |
| Procedure hủy phiếu | `HuyPhieuQuaHanSqlTests`, script kiểm tra job và script vòng đời ghế | Bổ sung test chờ giao dịch hủy, rollback khi audit lỗi và chạy lặp. |
| Windows Task Scheduler | Task 00:00 trên máy UTC+7, lịch sử chạy và snapshot phiếu trước/sau | Cần xác nhận trên máy Windows dùng cho demo. |
| CI và phê duyệt | [GitHub Actions](https://github.com/MichaelSkyman/AirlineBookingSystem/actions) và review PR | Chờ xác nhận GitHub. |

## Bằng chứng từ các mốc trước

- [TV2](tv2-phase3-phase4.md) ghi 375/375 ca đạt, 0 skip và line coverage BLL 93,45% sau bản sửa BM4 dùng trước PR #14. Đây là lượt đo lịch sử của TV2.
- [TV3](tv3-kiem-thu-va-du-lieu-demo.md) ghi kiểm thử chéo BM2/BM3 và bộ dữ liệu demo.
- [TV5](https://github.com/MichaelSkyman/AirlineBookingSystem/blob/feature/tv5-phase3/docs/tv5-phase3-qa.md) ghi bằng chứng lịch gọi task, chạy bù và xác nhận ghế theo SQL trên các mốc khác nhau. Lượt Windows lúc 00:00 có bằng chứng task kích hoạt nhưng thiếu snapshot phiếu đủ điều kiện trước giờ chạy.
- [Design-to-Code](Design-to-Code.md) ghi các sai lệch còn lại và các yêu cầu cần môi trường nghiệm thu riêng.
