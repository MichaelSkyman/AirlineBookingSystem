# TV2: hoàn thiện Phase 3 và Phase 4

Kết quả kiểm tra ngày 16/12/2026. Phạm vi là Tra cứu 4.4, Báo cáo 4.5, test chéo 4.1/4.6 và kiểm tra INDEX theo phân công TV2.

## Căn cứ và trạng thái GitHub

- `Phan_Cong_Cong_Viec_SE104.docx`: các hàng Thành viên 2, Phase 1–4.
- `24521581_NguyenThanhTan_SRS.pdf`: mục 4.4–4.5, trang in 14–17 (trang PDF 16–19).
- `24521581_NguyenThanhTan_System Modeling.pdf`: phân hệ Tra cứu/Báo cáo, gồm thuyết minh trang PDF 19–20 và 24.
- `develop` khi đối chiếu: `48b522e`. TV2 Phase 1 ([PR #2](https://github.com/MichaelSkyman/AirlineBookingSystem/pull/2)) và Phase 2 ([PR #6](https://github.com/MichaelSkyman/AirlineBookingSystem/pull/6)) đã merge. Code Phase 2 của TV1/TV3/TV4/TV5 đã có trên `develop`.
- [PR #8](https://github.com/MichaelSkyman/AirlineBookingSystem/pull/8) chứa kiểm thử Phase 3 trên `feature/tv2-phase3-tests`. [PR #9](https://github.com/MichaelSkyman/AirlineBookingSystem/pull/9) chứa sửa chức năng và regression Phase 4 trên `fix/tv2-phase4-ui-baocao`, đặt trên nhánh PR #8 để diff không lặp phần QA. Tích hợp PR #8 trước PR #9.
- [PR #13 của TV3](https://github.com/MichaelSkyman/AirlineBookingSystem/pull/13) vẫn mở; chưa tích hợp toàn bộ thay đổi quyền trong PR này. Quyền Tra cứu/Báo cáo ở bản kiểm tra tuân theo SRS được cung cấp.

## Các mục đã hoàn thiện

| Mục | Hành vi và bằng chứng |
|---|---|
| REQ-4.1, BR-4.1 | Thêm mã chuyến, cờ còn ghế và lựa chọn bao gồm chuyến đã khởi hành. Mặc định 30 ngày, chỉ chuyến chưa khởi hành. Các tiêu chí kết hợp AND. |
| BR-4.2 | Chặn đảo ngày, khoảng lớn hơn một năm, sân bay trùng nhau và mã chuyến không hợp lệ trước khi tra cứu. Kiểm tra cả biên năm nhuận. |
| REQ-4.2, REQ-4.3, BR-4.3 | Lọc còn ghế trước khi đếm/phân trang; 20 dòng/trang, thứ tự giờ khởi hành rồi mã chuyến. Kiểm tra hai trang không lặp dòng, trang rất lớn không tràn số, phiếu đã hủy không chiếm ghế. |
| REQ-4.4, BR-4.4 | Có trang chi tiết chỉ đọc dành cho ba vai trò được tra cứu, hiển thị sân bay trung gian và ghế từng hạng. Bán/Đặt giữ mã chuyến và hạng đã chọn. Nút Đặt kiểm tra số ngày trong THAMSO riêng với nút Bán. |
| BR-4.5, PE-1 | Command timeout 10 giây; lỗi timeout trả hướng dẫn thu hẹp điều kiện. Test giữ khóa bảng xác nhận timeout thật. Test hiệu năng và execution plan có DB độc lập. |
| BR-5.1, BR-5.2 | Chỉ Quản lý xem/xuất báo cáo, kiểm tra cả Controller và BLL. Chặn tháng/năm tương lai trên cả bốn đường xuất; kỳ hiện tại có ghi chú tạm tính ở màn hình, Excel và PDF. |
| REQ-5.1–5.3, BR-5.3–5.6 | BM5.1 xếp doanh thu giảm dần; làm tròn hai chữ số và dồn chênh lệch vào dòng doanh thu lớn nhất. BM5.2 đủ 12 tháng. Đối chiếu đủ 12 tổng tháng với BM5.1 trên SQL Server, qua cả biên tháng/năm và giá lưu trên vé. Phiếu giữ chỗ/đã hủy không tạo doanh thu; vé xuất từ phiếu được tính một lần. |
| REQ-5.4 | Xuất đúng kỳ đang chọn trong form. Excel giữ số dạng numeric, định dạng tiền/tỉ lệ, vùng in A4, lặp tiêu đề và cố định hàng. PDF có tiêu đề lặp, tổng cộng và số trang; đã kiểm tra báo cáo rỗng, tháng/năm, 90 dòng qua ba trang. |
| Điều hướng, UI | Sửa link trang chủ khi Báo cáo và Quy định cùng nhóm quyền. Bổ sung F3 mở/tra cứu. Bộ lọc thích ứng CSS của TV5, ẩn form khi in. Đã kiểm tra trực tiếp BM4, chi tiết, BM5 ở 1366×768 và BM4/BM5 ở chiều rộng 768. |
| Test chéo TV3 | Tạo → sửa → xóa mềm lịch và đối chiếu BM4; thời gian bay tối thiểu BR-1.4; RowVersion cũ trả 409; quy định không hồi tố; nhân viên bán vé bị từ chối Quy định. Gửi đủ bộ RowVersion theo hợp đồng cập nhật hiện tại của TV3. |

Hai lỗi biên dịch sẵn có trong test TV3 đã được sửa để chạy suite: tiền tố `N` trước chuỗi C# và thiếu namespace `IDongHo`. Dữ liệu sân bay của test TV3 được khởi tạo có kiểm tra tồn tại để các test chạy độc lập với thứ tự thực thi.

## Kết quả kiểm thử

Môi trường: SDK .NET **8.0.428**, container Linux, SQL Server **2022**. Các fixture tạo database tên ngẫu nhiên và tự xóa sau test; không chạy thay đổi nghiệp vụ trên database demo thật.

| Kiểm tra | Kết quả |
|---|---|
| Build Release toàn solution | 0 warning, 0 error |
| Toàn bộ xUnit, SQL, HTTP integration | **346 passed, 0 failed, 0 skipped** |
| BLL line coverage | **93,29%**, cao hơn mốc 70% của phân công |
| BLL branch coverage | **83,12%** |
| TraCuuService, gộp các state machine async theo dòng nguồn | **94,74%** line coverage |
| BaoCaoService / XuatBaoCaoHelper | **100% / 100%** line coverage |
| PE-1: 10.000 chuyến, 20.000 vé, 10.000 phiếu | **151 ms** cho truy vấn có lọc AND và còn ghế, 867 kết quả, trả trang đầu 20 dòng |
| INDEX | Đủ 8 index và không bị disabled; đã thu estimated execution plan |
| BM5 SQL đối chiếu 12 tháng | Tổng năm 15.000.000 VNĐ, khớp từng tháng; tháng 1 có 3 vé, 6.000.000 VNĐ |
| PDF/Excel | Đọc lại giá trị ô Excel và nội dung PDF, xem đủ các trang PDF mẫu, tiếng Việt và tổng đúng |

Số đo PE-1 là một truy vấn trên dữ liệu tổng hợp, không thay cho stress test 10–20 người dùng thuộc TV1. Execution plan tra cứu có Index Seek trên `IX_CHUYENBAY_TraCuu`, `PK_CT_HVCB`, index VE và PHIEUDATCHO. Báo cáo có thể được optimizer chọn Scan/Merge Join tùy phân bố dữ liệu; không ép INDEX hoặc tuyên bố mọi truy vấn đều phải Seek. Đây là estimated plan, không phải actual plan kèm số dòng thực thi.

## Chạy lại và thu bằng chứng

Cần .NET SDK 8 và SQL Server cho phép fixture tạo/xóa database tạm. Đặt chuỗi kết nối bằng biến môi trường, không commit mật khẩu:

```powershell
$env:AIRLINE_TEST_DB = '<chuỗi kết nối SQL Server kiểm thử>'
$env:AIRLINE_TV2_ARTIFACTS = (Join-Path (Get-Location) 'TestResults/tv2-evidence')
dotnet build --configuration Release
dotnet test --configuration Release --no-build --collect 'XPlat Code Coverage' --logger 'trx;LogFileName=tv2.trx' --results-directory TestResults/tv2-complete
```

Build cả solution trước HTTP tests để Web và Tests dùng cùng phiên bản. Lượt kiểm tra này chạy trong Linux container vì Application Control trên Windows chặn nạp DLL test ở ổ D; không thay chính sách bảo mật của máy.

Các file bằng chứng local (thư mục `TestResults/` đã được gitignore):

- `TestResults/tv2-complete/tv2.trx`: kết quả toàn bộ suite.
- `TestResults/tv2-complete/*/coverage.cobertura.xml`: coverage.
- `TestResults/tv2-evidence/execution-plan.txt`: thời gian truy vấn và estimated plan.
- `TestResults/tv2-evidence/BM5.1.xlsx`, `BM5.2.xlsx`: báo cáo mẫu.
- `TestResults/tv2-evidence/BM5.1.pdf`, `BM5.2.pdf`, `BM5.1-nhieu-dong.pdf`, `BM5.1-rong.pdf`: PDF mẫu.

## Bàn giao để tích hợp

Phần bổ sung được chia thành PR #8 cho QA, test chéo và INDEX; PR #9 cho sửa BM4/BM5 và các regression test đi kèm. PR #9 phụ thuộc PR #8. Các sửa giao diện cũ của nhánh Phase 4 được giữ trong lịch sử Git; bản cuối dùng bố cục và điều hướng đã kiểm tra theo SRS. Sau tích hợp, chạy lại build/test toàn solution trên `develop`.

Chưa merge `develop` vào `main`, chưa code freeze, chưa chốt Test Report toàn nhóm. Các việc đó thuộc TV1/TV5 theo phân công. Chưa kiểm tra máy in vật lý; nút In dùng hộp thoại in của trình duyệt và CSS ẩn điều khiển. Các file xuất được tạo lại tại lúc yêu cầu nên giao dịch phát sinh giữa lúc xem và lúc xuất có thể làm số liệu thay đổi.

## Kiểm tra bổ sung Phase 1–2 và toàn project

Lượt kiểm tra tiếp theo cùng ngày 16/12/2026, theo yêu cầu rà lại phần TV2 và tình trạng project. Kết quả mới nhất là **347/347 test pass, 0 skip**; kết quả 346 test và coverage phía trên thuộc lượt trước khi thêm ca chuyển tiếp không chọn hạng vé.

| Phạm vi | Kết quả thực tế |
|---|---|
| Schema Phase 1 | Chạy `01_schema.sql` trên DB trống: đủ 10 bảng, 8 index người dùng, 2 hạng vé và 9 tham số. |
| Ràng buộc | `kiem_tra_schema.sql`: cả 12 ca sai bị chặn; bộ số 10 ghế − 4 vé − 2 phiếu = 4 đạt. `DBCC CHECKCONSTRAINTS` không trả vi phạm. |
| Ghép seed và job | Chạy 02 → 03 → 04, rồi chạy lại 02/03: vẫn 10 sân bay, 13 chuyến, 4 tài khoản, 4 vé, 4 phiếu. Test job chạy thường/chạy bù/chạy lặp và tác nhân ghi nhật ký đạt, dữ liệu test được rollback. Giờ SQL khớp UTC+7. |
| Test TV2 Phase 1–2 | **68 test** Common/Tra cứu/Báo cáo đạt trong lượt regression cuối. |
| Lỗi bổ sung đã sửa | BM4 khi hạng vé là “Tất cả” từng sinh link Bán/Đặt thiếu mã hạng vé, không đáp ứng đầu vào của form TV4. Hiện nút “Chọn hạng vé” mở chi tiết trước; chọn hạng xong mở được cả form Bán và Đặt (HTTP 200). Nếu đã lọc hạng cụ thể thì vẫn mở thẳng form. Regression test bổ sung ngay trong `TraCuuBaoCaoHttpTests.cs`, không thêm file code. |
| Build và regression toàn project local | Release 0 warning/error; **347 passed, 0 failed, 0 skipped**, khoảng 29 giây. |
| Tải giao dịch trong suite sẵn có | 30 dòng metric của TV4, tổng 1.264 request mô phỏng BLL với các mức đến 20 tác nhân: không deadlock/timeout/lỗi khác; P95 cao nhất 145,38 ms. Các ca tranh chấp có HTTP 409 theo kỳ vọng. Đây không phải đo tải HTTP toàn hệ thống. |

### Blocker và việc còn lại của toàn project

1. **P1 — Job hủy phiếu vẫn có thể deadlock, chưa thể chốt nghiệm thu tích hợp.** [Issue #11](https://github.com/MichaelSkyman/AirlineBookingSystem/issues/11) vẫn mở. Probe độc lập chạy procedure thật hiện tại, cho giao dịch A giữ khóa primary key của phiếu, khởi động job B rồi cho A cập nhật trạng thái. Quan sát job giữ U trên `IX_PHIEUDATCHO_TrangThai_ChuyenBay`, chờ U trên `PK_PHIEUDATCHO`; A nhận **SQL 1205**, job hoàn tất hủy 2 phiếu. Probe kiểm soát thứ tự khóa bằng SQL, không phải luồng HTTP đầy đủ. Thay đổi chỉ ở DB audit riêng. Cần TV5 phối hợp TV4/TV3 thống nhất thứ tự khóa rồi chạy lại. Suite xanh không phủ nhận ca này: test hiện có dùng worker mô phỏng, không bao phủ đủ thứ tự khóa của procedure thật.
2. **P1 — Bản `develop` chính thức còn lỗi build của TV3.** [Issue #10](https://github.com/MichaelSkyman/AirlineBookingSystem/issues/10) vẫn mở; source `origin/develop` đối chiếu còn `N"Dừng kỹ thuật"` trong C#. PR #8 bổ sung sửa tối thiểu về cú pháp, namespace và trùng dữ liệu fixture để suite QA chạy được. Phần locking và tích hợp rộng hơn của issue không nằm trong các sửa này; PR #13 của TV3 vẫn cần được review riêng.
3. **P2 — Tra cứu phiếu TV4 chưa đủ REQ-3.5.** Controller/service/view hiện chỉ nhận `maPhieuDat`, chưa có tìm theo CMND/điện thoại như SRS. Chưa sửa ngoài phạm vi TV2.
4. **Tích hợp/phát hành chưa chốt.** PR #8, #9, #13 vẫn mở; nhánh `feature/tv5-phase3` còn thay đổi chưa vào `develop`; `main` vẫn ở commit khởi tạo. API GitHub trả 0 workflow và 0 lượt Actions, nên chưa có bằng chứng CI từ GitHub. Trong repo chưa thấy User Manual PDF hoặc slide bàn giao; có thể các tài liệu này đang được giữ ngoài repo.

Bằng chứng lượt bổ sung: `TestResults/tv2-phase12/project-audit.trx`, `link-hang-ve-before.trx`, `link-hang-ve-after.trx`, `project-probe.txt`. Các file này đều thuộc thư mục đã gitignore. Không sửa procedure/job hoặc locking protocol của TV3/TV4/TV5 trong lần rà này.

## Đóng ba finding P2 sau deep review local

Các sửa bổ sung nằm trong PR #9; PR #8 giữ nguyên phạm vi QA độc lập.

| Finding | Sửa và regression |
|---|---|
| Timeout danh mục trả HTTP 500 | Toàn bộ truy vấn của TraCuuRepository dùng chung xử lý command timeout. Controller tải danh mục trong khối xử lý lỗi nghiệp vụ, giữ được biểu mẫu/thông báo khi thất bại. Ba HTTP test giữ khóa lần lượt SANBAY, HANGVE, THAMSO xác nhận có thông báo hướng dẫn; sau rollback, request tiếp theo hoạt động bình thường. |
| Mã bộ lọc bị SQL cắt ngắn | BLL kiểm tra độ dài/ký tự của mã sân bay đi, đến, hạng vé và chuyến bay trước DAL. Có 12 ca mã sai bị chặn trước truy vấn, ca mã hợp lệ đúng 10 ký tự và HTTP regression xác nhận mã 11 ký tự không còn khớp nhầm chuyến của mã 10 ký tự. |
| Test hạn Đặt phụ thuộc giờ sau 23:00 | Ca HTTP đặt quy định tối thiểu 2 ngày trong DB fixture và khôi phục giá trị cũ bằng finally. Chuyến khởi hành sau 1 giờ luôn chưa đủ hạn Đặt, kể cả qua nửa đêm. Đã kiểm tra model thật tại 12:00, 22:59, 23:00, 23:30, 23:59: Bán được, Đặt bị chặn đúng kỳ vọng. |

Kết quả sau sửa: build Release **0 warning/error**; regression tập trung **35/35 đạt**; toàn suite **364/364 đạt, 0 lỗi, 0 skip**, khoảng 42 giây. BLL line coverage **93,37%**, branch coverage **83,41%**. Các regression đã tái hiện lỗi trên bản trước khi sửa; kết quả lưu trong `TestResults/tv2-reviewfix/before-fix.trx`, `after-fix.trx`, `final/full.trx` và báo cáo Cobertura dưới `final/` (đều gitignore).

Việc đóng ba finding P2 của TV2 không thay trạng thái blocker deadlock của issue #11 hay tự nghiệm thu các phần ngoài phạm vi TV2.
