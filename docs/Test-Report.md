# Báo cáo kiểm thử bàn giao

Phạm vi gồm dựng CSDL mới, build Release, kiểm thử xUnit có SQL Server, kiểm thử HTTP và các ca tích hợp liên quan đến [issue #10](https://github.com/MichaelSkyman/AirlineBookingSystem/issues/10) và [issue #11](https://github.com/MichaelSkyman/AirlineBookingSystem/issues/11).

## Kết quả trên bản bàn giao

Mã ứng dụng và bộ test ở commit `f571f34`, trong [PR #15](https://github.com/MichaelSkyman/AirlineBookingSystem/pull/15). Lượt xác nhận dùng .NET SDK 8.0.428 trên Docker Linux và SQL Server 2022 CU28. Kết quả BLL do Coverlet ghi nhận là **93,20% line coverage** và **82,61% branch coverage**.

| Hạng mục | Bằng chứng | Trạng thái |
|---|---|---|
| Build Release | `dotnet build AirlineBookingSystem.sln --configuration Release` với SDK 8.0.428 | Đạt, 0 warning và 0 error. |
| Dựng DB và đăng nhập | Script `00`–`04`, kiểm tra schema/job, thử đăng nhập bằng tài khoản quản lý seed | Đạt trên DB mới. Cả 12 ca dữ liệu sai bị chặn. Trang chủ sau đăng nhập có hai link Báo cáo và Quy định riêng. |
| xUnit và tích hợp SQL/HTTP | `dotnet test AirlineBookingSystem.sln --configuration Release --no-build` cùng `AIRLINE_TEST_DB` | **388/388 đạt, 0 lỗi, 0 skip**, khoảng 42 giây. Ca HTTP tra phiếu theo CMND/điện thoại đạt. |
| BM1/QĐ6 và BM2/BM3 | Bộ test SQL của TV3/TV4 và hai ca `KhoaChuyenBay_TichHopSuaLichVaBanVe`, `KhoaChuyenBay_TichHopSuaLichVaDatVe` | Hai thứ tự lấy khóa đều được kiểm tra. Bên chờ nhận 1222 trong lúc test cố ý giữ khóa, sau đó thấy đúng dữ liệu đã commit. Trạng thái nghiệm thu nhóm theo [issue #10](https://github.com/MichaelSkyman/AirlineBookingSystem/issues/10). |
| Procedure hủy phiếu | `HuyPhieuQuaHanSqlTests`, script kiểm tra job và script vòng đời ghế | Đạt các ca hủy thủ công đang giữ khóa, rollback khi audit lỗi và chạy lặp. Kịch bản SQL xác nhận ghế trống 4 → 6 → 6 và số audit 0 → 2 → 2. Đo tải job với dữ liệu nghiệm thu vẫn theo [issue #11](https://github.com/MichaelSkyman/AirlineBookingSystem/issues/11). |
| Windows Task Scheduler | Task 00:00 trên máy UTC+7, lịch sử chạy và snapshot phiếu trước/sau | Cần xác nhận trên máy Windows dùng cho demo. |
| CI và phê duyệt | [GitHub Actions cho bản tích hợp](https://github.com/MichaelSkyman/AirlineBookingSystem/actions/runs/50811295457) và [PR #15](https://github.com/MichaelSkyman/AirlineBookingSystem/pull/15) | Trạng thái CI và review được cập nhật trên GitHub. |

## Bằng chứng từ các mốc trước

- [TV2](tv2-phase3-phase4.md) ghi 375/375 ca đạt, 0 skip và line coverage BLL 93,45% sau bản sửa BM4 dùng trước PR #14. Đây là lượt đo lịch sử của TV2.
- [TV3](tv3-kiem-thu-va-du-lieu-demo.md) ghi kiểm thử chéo BM2/BM3 và bộ dữ liệu demo.
- [TV5](https://github.com/MichaelSkyman/AirlineBookingSystem/blob/feature/tv5-phase3/docs/tv5-phase3-qa.md) ghi bằng chứng lịch gọi task, chạy bù và xác nhận ghế theo SQL trên các mốc khác nhau. Lượt Windows lúc 00:00 có bằng chứng task kích hoạt nhưng thiếu snapshot phiếu đủ điều kiện trước giờ chạy.
- [Design-to-Code](Design-to-Code.md) ghi các sai lệch còn lại và các yêu cầu cần môi trường nghiệm thu riêng.
