# Phase 3 · Kiểm thử và báo cáo QA của TV5

Đối chiếu mã nguồn trên `develop` tại commit `48b522e6`, SRS mục 4.3–4.5 và bảng phân công Phase 3. Bảng dưới đây bao phủ phần trực tiếp của TV5. Các mã REQ/BR ngoài phạm vi này cần lấy từ kết quả kiểm thử của TV1–TV4 để chốt báo cáo toàn nhóm.

**Trạng thái:** Đạt = đủ bằng chứng cho kết quả kỳ vọng. Đạt giới hạn = có kết quả ở lượt trước hoặc chỉ đã kiểm tra một phần yêu cầu. Qua rà mã = đã xác định sai lệch bằng mã nguồn. Chưa chạy = thiếu kết quả thực nghiệm. Số liệu demo từng thấy chỉ dùng làm bằng chứng cho lượt đã chạy.

## Bảng ca kiểm thử

| ID | Mã SRS | Cách kiểm thử | Kết quả kỳ vọng | Trạng thái và bằng chứng |
|---|---|---|---|---|
| JOB-01 | REQ-3.4, BR-3.4 | Để máy demo hoạt động qua 00:00 UTC+7. Kiểm tra lịch sử task và dữ liệu demo trước/sau. | Tác vụ được kích hoạt bởi lịch 00:00, action thành công, phiếu đủ điều kiện chuyển 1 → 3 và có nhật ký. | Đạt phần chạy theo lịch. Lúc 00:00:01 ngày 18/12/2026, event 107 xác nhận kích hoạt theo thời gian, 200 ghi nhận chạy SQLCMD.EXE, 201 trả mã 0 và 102 xác nhận kết thúc task. Các sự kiện có cùng mã lượt chạy `24948827-f0fd-43e4-b767-a4b41079552c`. Truy vấn `NHATKY` trên DB `AirlineBooking` trong khoảng [00:00, 00:01) với đối tượng `PHIEUDATCHO` trả 0 dòng. Chưa có ảnh chụp trạng thái phiếu trước giờ chạy nên chưa xác định được lúc đó có phiếu đủ điều kiện hay không. Hành vi hủy trên dữ liệu có phiếu đủ điều kiện đã được kiểm chứng riêng ở JOB-03. |
| JOB-02 | REQ-3.4, BR-3.4 | Đối chiếu tác vụ thử khi bỏ lỡ lịch và chạy script SQL trên DB demo có seed gốc. | Tác vụ chạy bù, thủ tục xử lý cả phiếu còn giữ chỗ từ ngày trước. | Đạt giới hạn. Task thử hẹn 19:34:21, chạy lúc 19:41:06, mã 0. Script SQL mô phỏng phiếu chuyến hôm qua đã PASS. |
| JOB-03 | REQ-3.4, BR-3.4, REQ-4.3 | Trên DB demo dùng chuyến/hạng có 10 ghế, 4 vé, 2 phiếu giữ chỗ quá hạn. Đo ghế trống và số nhật ký ở trước lần đầu, sau lần đầu và sau lần hai. | Ghế trống 4 → 6 → 6. Lần hai hủy 0 phiếu và ghi thêm 0 nhật ký hủy. | Đạt. Trên DB test, số phiếu hủy theo hai lượt là 2 → 0, ghế trống ở ba mốc là 4 → 6 → 6 và số nhật ký hủy là 0 → 2 → 2. Script xác nhận hai phiếu ở trạng thái 3 và in `PASS JOB-03: Ghe trong 4 -> 6 -> 6. Da rollback du lieu thu.`. |
| JOB-04 | REQ-3.4, BR-3.4 | Chạy `database/kiem_tra/kiem_tra_job_huy_phieu.sql` trên DB test riêng có seed gốc. | Phiếu ngoài ngưỡng còn ở trạng thái 1. Phiếu đúng ngưỡng chuyển 3. Phiếu đã xuất vé giữ trạng thái 2. Nhật ký tự động có tác nhân hệ thống. Dữ liệu thử được rollback. | Đạt giới hạn. Lượt trước script trả 0, 2, 1, 1 và PASS rollback. |
| JOB-05 | Yêu cầu Phase 2, SE-3 | Đăng nhập từng vai trò vào web demo. Quản lý quét phiếu, quét lại, kiểm tra NHATKY. | Quản lý và Quản trị được quét. Nhân viên bán vé bị hạn chế. Nhật ký ghi đúng người quét. | Đạt giới hạn. Quản lý hủy 2 phiếu, nhật ký ghi `tv4.demo.quanly`. Đã kiểm tra hiển thị nút theo vai trò. |
| CON-01 | REQ-2.4, BR-2.4 | Phối hợp TV4 dùng hai phiên bán cùng một ghế cuối. | Chỉ một giao dịch tạo vé, giao dịch còn lại báo hết ghế. | Chưa có bằng chứng chạy. |
| CON-02 | REQ-2.5, REQ-3.4, BR-3.4 | Phối hợp TV4 cho xuất vé và chạy job hủy trên cùng phiếu đủ điều kiện trong DB test. | Phiếu chỉ nhận một kết quả cuối, trạng thái khớp với dữ liệu `VE` và `NHATKY`. | Chưa có bằng chứng chạy. |
| BM4-01 | REQ-4.1, BR-4.1 | Mở BM4, lọc Nội Bài, rồi thêm sân bay đến, hạng vé và khoảng ngày. Đối chiếu các chuyến khớp tất cả tiêu chí riêng với DB demo. | Bộ lọc AND, mặc định theo khoảng ngày và chuyến chưa khởi hành. | Đạt với dữ liệu kiểm thử. Lượt Edge trước 9 → 2 chuyến đi Nội Bài → 9 sau Đặt lại. Trên `develop` (`48b522e`), lọc Hà Nội (HAN) → Đà Nẵng (DAD) trong ngày 18/12/2026 trả đúng một chuyến VN106, khởi hành lúc 18:00, khớp danh sách trước khi lọc. Khi bổ sung Hạng 1 (HV1), giao diện vẫn trả VN106, tổng ghế và ghế trống đều là 12, đã bán và đang đặt đều là 0. Sức chứa HV1 khớp script seed. Truy vấn trực tiếp DB `AirlineBooking` xác nhận VN106 có HV1 = 12 và HV2 = 36. Tổng 48 ghế khớp màn hình khi để tất cả hạng vé. |
| BM4-02 | REQ-4.1, BR-4.3 | Tìm theo mã và thử cờ chỉ còn ghế với dữ liệu có chuyến đủ ghế và hết ghế. | Có thể dùng hai tiêu chí theo SRS. Kết quả rỗng có thông báo phù hợp. | Không đạt ở giao diện đã quan sát. Ảnh BM4 cho thấy form chỉ có sân bay đi, sân bay đến, khoảng ngày và hạng vé. Mã chuyến chỉ xuất hiện trong bảng và công tắc `Hiện nút Bán / Đặt vé` điều khiển hiển thị thao tác. Ảnh giao diện và log khởi động xác nhận lượt chạy trên `origin/develop` tại commit `48b522e`, trong thư mục `AirlineBookingSystem-QA`, ở môi trường Development. Báo TV2 theo REQ-4.1. |
| BM4-03 | REQ-4.1, BR-4.2 | Thử sân bay đi trùng sân bay đến, đảo từ/đến ngày, khoảng ngày dài hơn một năm. | Báo lỗi từng trường hợp, không trả dữ liệu tìm kiếm. | Không đạt trên `develop` (`48b522e`), 2/3 tình huống đạt. Chọn Hà Nội (HAN) cho cả hai ô, giao diện báo “Sân bay đi và sân bay đến không được trùng nhau.” Chọn từ 16/01/2027 đến 17/12/2026, giao diện báo “Từ ngày không được lớn hơn đến ngày.” Cả hai lượt hiển thị 0 chuyến bay. Với khoảng từ 17/12/2026 đến 18/12/2027, giao diện không báo lỗi và vẫn hiển thị 3 chuyến (VN106, VN107, VN110). `TraCuuService` kiểm tra thứ tự ngày và thiếu kiểm tra độ dài tối đa một năm theo BR-4.2. Chuyển TV2 xử lý. |
| BM4-04 | REQ-4.2 | Thêm đủ chuyến để vượt một trang, lọc và chuyển trang. | Thứ tự nhất quán, giữ bộ lọc, không lặp hay mất dòng giữa các trang. | Chưa chạy. |
| BM4-05 | REQ-4.3 | Đối chiếu từng hạng với tổng ghế, vé đã bán và phiếu trạng thái 1. Dùng cả phiếu trạng thái 2, 3. | Ghế trống = tổng ghế − vé đã bán − phiếu trạng thái 1. Không trừ thêm phiếu đã xuất vé hay đã hủy. | Chưa chạy trên DB đối chiếu. |
| BM4-06 | REQ-4.4, BR-4.4 | Từ một dòng BM4 thử mở Chi tiết, Bán vé và Đặt vé. Thử chuyến còn ghế nhưng đã quá hạn đặt, và chuyến hết ghế. | Mở đúng chuyến ở Chi tiết/BM2/BM3. Nút Bán và Đặt tuân thủ hai điều kiện riêng. | Qua rà mã. BM4 thiếu thao tác Chi tiết. Hai nút dùng chung điều kiện còn ghế và chưa khởi hành, chưa thấy kiểm tra hạn đặt riêng trong view. Trên `develop` (`48b522e`), từ dòng VN106 đang lọc HV1, Bán vé mở đúng BM2 và điền VN106. Liên kết BM4 chỉ truyền mã chuyến, ô mã hạng vé để trống và BM2 báo ngay “Mã chuyến bay hoặc hạng vé không hợp lệ.” Nhập HV1 thủ công và bấm Xem chuyến thì BM2 tải đúng VN106, HAN → DAD, 18/12/2026 lúc 18:00, ghế trống 12/12 và hiển thị form hành khách. Lượt thử dừng ở bước xem chuyến. Từ cùng dòng VN106 đang lọc HV1, Đặt vé mở đúng BM3 và điền VN106, nhưng ô mã hạng vé trống và màn hình báo “Mã chuyến bay hoặc hạng vé không hợp lệ.” Nhập HV1 thủ công và bấm Xem chuyến thì BM3 hiển thị đúng VN106, HAN → DAD, 18/12/2026 lúc 18:00, ghế trống 12/12 và form hành khách. Lượt thử dừng ở bước xem chuyến. Không đạt điều kiện bật nút Đặt vé ở ca quá hạn đặt (BR-4.4, BR-3.1). Ngày thử 18/12/2026, VN106 khởi hành 18:00 cùng ngày và còn ghế. DB `AirlineBooking` có `SoNgayDatVeTruocToiThieu = 1` và `SoNgayHuyPhieuTruocKhoiHanh = 0`, nhưng BM4 vẫn bật cả hai nút. Chỉ nút Bán vé được kỳ vọng bật trong tình huống này. Chưa thử chuyến hết ghế và chưa gửi yêu cầu tạo phiếu. |
| BM4-07 | REQ-4.2, BR-4.5 | Đo thời gian tra cứu trên dữ liệu đại diện, thử giới hạn truy vấn dài trong môi trường test. | Tra cứu dưới 2 giây theo PE-1. Quá 10 giây thì dừng và đề nghị thu hẹp điều kiện. | Chưa đo. |
| BM5-01 | REQ-5.1, REQ-5.3, BR-3.6, BR-5.3, BR-5.4 | Chọn tháng có vé bán trực tiếp, vé xuất từ phiếu và chuyến chưa bán vé. Đối chiếu danh sách chuyến trong tháng, số vé và tổng giá lưu trong VE. | Có chuyến 0 vé. Vé xuất từ phiếu được tính một lần. Phiếu đặt hoặc đã hủy không tạo doanh thu. | Đạt với dữ liệu kiểm thử VN101. BM5.1 tháng 12/2026 trên `develop` (`48b522e`) hiển thị VN101 có 4 vé, 6.300.000 VNĐ và 100,00%; các chuyến 0 vé vẫn xuất hiện. Tổng tháng là 4 vé và 6.300.000 VNĐ. Truy vấn `VE` trong DB `AirlineBooking` xác nhận riêng VN101 có 4 vé, tổng giá 6.300.000 VNĐ, gồm 1 vé xuất từ phiếu đặt. Dòng và tổng báo cáo khớp số liệu quan sát. |
| BM5-02 | REQ-5.2, REQ-5.3, BR-5.4, BR-5.6 | Chọn cả năm, đối chiếu từng dòng với tổng BM5.1 của tháng tương ứng. | Đủ 12 tháng. Từng tổng tháng khớp, tiền VNĐ có phân cách hàng nghìn. | Đạt giới hạn. Edge đã hiển thị đủ 12 tháng của 2026. Chưa đối chiếu 12 tổng. |
| BM5-03 | REQ-5.3, BR-5.5 | Dùng kỳ doanh thu bằng 0 và kỳ có nhiều dòng gây lệch làm tròn. | Kỳ 0 có toàn bộ tỉ lệ 0,00%. Kỳ dương làm tròn hai chữ số, dòng lớn nhất bù sai số để tổng đúng 100,00%. | Chưa chạy. |
| BM5-04 | BR-5.1 | Kiểm tra đường dẫn báo cáo và URL xuất tệp bằng Quản lý và vai trò không được phép. | Quản lý được truy cập. Vai trò khác bị từ chối truy cập. | Đạt giới hạn. Đã mở báo cáo bằng Quản lý. Chưa thử truy cập URL bằng vai trò khác. |
| BM5-05 | BR-5.2 | Chọn kỳ tương lai và kỳ hiện tại theo giờ UTC+7. | Kỳ tương lai bị từ chối. Kỳ hiện tại hiển thị ngày tạm tính. | Không đạt tình huống kỳ tương lai trên `develop` (`48b522e`). Ngày thử 18/12/2026, BM5.1 chấp nhận tháng 01/2027 và hiển thị VN110 với 0 vé, 0 VNĐ, 0,00%. Không hiện thông báo từ chối theo BR-5.2. Kỳ hiện tại 12/2026 có báo cáo nhưng không hiển thị ghi chú “Số liệu tạm tính đến …”. View BM5.1 cũng không có phần hiển thị ghi chú này. Cả hai tình huống không đạt BR-5.2. |
| BM5-06 | REQ-5.4 | Với từng loại báo cáo, xuất PDF, Excel và in thử. Mở tệp, so tiêu đề, kỳ, số dòng, tổng doanh thu với màn hình. | Tệp mở được, đúng kỳ và số liệu. Bản in đọc được và ẩn menu. | Đạt giới hạn. Đã xem trước bản in, chưa xác nhận nội dung tệp xuất. |

## Thu bằng chứng Task 00:00 trên Windows

Chạy bằng **PowerShell thường** trên máy đã tạo task, dùng cửa sổ Admin nếu quyền đọc nhật ký bị từ chối. Các lệnh sau chỉ đọc dữ liệu.

~~~powershell
$taskName = 'SE104-HuyPhieuQuaHan'
$task = Get-ScheduledTask -TaskName $taskName -ErrorAction Stop
$task | Get-ScheduledTaskInfo | Format-List LastRunTime, LastTaskResult, NextRunTime
$task.Triggers | Select-Object StartBoundary, Enabled
$task.Settings | Select-Object StartWhenAvailable, MultipleInstances

$taskFullName = "$($task.TaskPath)$($task.TaskName)"
$logName = 'Microsoft-Windows-TaskScheduler/Operational'
$log = Get-WinEvent -ListLog $logName -ErrorAction Stop
if (-not $log.IsEnabled) {
    Write-Output 'Task History chua bat. Can doi lan chay tiep theo sau khi bat History.'
} else {
    $filter = "*[EventData[Data[@Name='TaskName']='$taskFullName']]"
    Get-WinEvent -LogName $logName -FilterXPath $filter -MaxEvents 25 |
        Select-Object TimeCreated, Id, Message | Format-List
}
~~~

Đối chiếu sự kiện kích hoạt theo lịch quanh 00:00 và sự kiện hoàn tất cùng lượt. Ghi giờ địa phương, ngày chạy, mã thoát và mã phiếu demo. Nếu lịch sử đã tắt, bật **Enable All Tasks History** trong Task Scheduler rồi lấy bằng chứng ở lần chạy tiếp theo. Mã 0 của một lần chạy tay không chứng minh giờ kích hoạt tự động. Khi thử SQL hoặc chạy lặp có dữ liệu, dùng DB demo riêng.

## Test Report · Bản đang tổng hợp

- **Phạm vi đã có bằng chứng:** Luồng SQL hủy và rollback, task chạy bù mô phỏng, quét trên web kèm tác nhân, thao tác tra cứu cơ bản, báo cáo tháng/năm và xem trước bản in.
- **Sai lệch cần theo dõi:** BM4 thiếu thao tác xem chi tiết theo REQ-4.4 và thiếu một số tiêu chí theo REQ-4.1. Điều kiện riêng cho nút Đặt vé cần kiểm tra theo BR-4.4. Chuyển các mục BM4 cho TV2 xác nhận. PR #9 sửa liên kết và bố cục, cần kiểm tra lại các luồng bị ảnh hưởng sau khi gộp.
- **Kiểm thử tự động:** Lượt chạy trên máy Windows với .NET 8 sau khi sửa hai lỗi biên dịch trong `KhaiThacBayQuyDinhSqlTests.cs` cho thấy `HuyPhieuQuaHanServiceTests` đạt 7/7. Toàn project có 256 đạt, 0 lỗi và 59 bỏ qua trên tổng 315 ca. `AirlineBooking.BLL` đạt line coverage **89,54%**, vượt ngưỡng 70%. Các ca bỏ qua chưa có kết quả. Báo cáo Cobertura từ lượt chạy này nằm ở `Tests/TestResults/47916c3b-ca19-4da9-ae02-b6ec19c27498/coverage.cobertura.xml` trên máy kiểm thử.
- **Điều kiện chốt:** Nếu cần xác nhận hủy phiếu ngay trong lượt JOB-01, dùng DB test có phiếu đủ điều kiện và lưu đối chiếu trước/sau. Phối hợp TV4 chạy CON-01/02, chạy các ca còn thiếu bằng chứng ở BM4/BM5 và nhận kết quả test của TV1–TV4. Tổng hợp mỗi ca theo ID, kết quả, commit/môi trường, bằng chứng và lỗi cần xử lý.
