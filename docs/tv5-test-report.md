# Test Report toàn nhóm

Người lập: TV5. Ngày chạy: 28/12/2026 (UTC+7). Mã nguồn: `develop` tại `1383b88` ghép với nhánh `feature/tv5-hoan-thien`, gồm phần sửa phím tắt theo review của TV4.

## 1. Kết luận

| Nội dung | Kết quả |
|---|---|
| Test tự động | **480/480 đạt**, 0 lỗi, 0 bỏ qua, 55 giây, gồm test SQL Server và HTTP |
| Độ phủ tầng BLL | **91,70%** dòng, 82,27% nhánh. Phân công yêu cầu từ 70% |
| Yêu cầu trong SRS | 66 mã: **65 đạt, 1 đạt một phần** (BR-2.5), 0 không đạt |
| Tự hủy phiếu lúc 00:00 | Đạt toàn luồng, xem JOB-01 đến JOB-06 |
| Tải 20 người dùng | Tra cứu lâu nhất 319 ms, lưu vé 255 ms, lưu phiếu 271 ms, 0 hạng vé bị bán vượt ghế |
| Build Release | 0 lỗi, 1 cảnh báo xUnit2013 tại `Tests/Http/GiaoDichHttpTests.cs:415` |

BR-2.5 chỉ khác câu thông báo so với SRS. TV4 quyết định giữ câu hiện tại, chi tiết ở mục 7.

## 2. Môi trường và cách chạy

- Windows 11, .NET SDK 8.0.428, SQL Server 15.0 cục bộ.
- **Test tự động:** mỗi nhóm test tự tạo DB tên ngẫu nhiên rồi tự xóa. Bộ test của TV4 chỉ cho chạy trên `.\SQLEXPRESS` hoặc `localhost,1433`. Máy này dùng `localhost`, nên lượt chạy dùng một bản sao có thêm `localhost` vào danh sách trong `Tests/DAL/DichThu.cs`. Thay đổi đó không nằm trong mã nộp.
- **Web:** các DB thử dựng mới bằng script 01–05. Thao tác thật gửi tới web, đọc trang và thông báo trả về. DB demo `AirlineBooking` chỉ được đọc.
- **Chạy lại trên `1383b88`:** toàn bộ test tự động, UI-01, tải 20 người và ca web của BR-2.4, BR-2.5, BR-2.7, BR-3.1.
- **Chạy trên `e54155a`:** UI-02 và các ca web còn lại của mục 4.1, 4.2, 4.3, 4.6 trong bảng 66 mã. JOB-02 có thêm lượt chạy bù ngày 28/12 trên DB thử riêng.
- **Chạy trên `2992e7d` hoặc bản cũ hơn:** bằng chứng web của các ca JOB, BM4, BM5 khác, UI-03, PE-2 và thời gian đăng nhập ở PE-3.
- **Đạt một phần:** quy tắc chạy đúng nhưng thiếu hoặc khác một yêu cầu cụ thể của SRS.

Lệnh chạy lại toàn bộ test nằm trong `README.md` của repo.

## 3. Kết quả theo phân hệ

| Phân hệ | Phụ trách | Test chính | Kết quả |
|---|---|---|---|
| Đăng nhập, phân quyền, tài khoản, giới hạn tần suất | TV1 | `DangNhapServiceTests`, `TaiKhoanServiceTests`, `PhanQuyenTests`, `TanSuatTests`, `TaiHeThongTv1HttpTests` | Đạt |
| Tra cứu, báo cáo | TV2 | `TraCuuServiceTests`, `BaoCaoServiceTests`, `TraCuuBaoCaoHttpTests`, `TraCuuHieuNangSqlTests` | 19/19 mã đạt |
| Lịch chuyến bay, quy định | TV3 | `ChuyenBayServiceTests`, `QuyDinhServiceTests`, `KhaiThacBayQuyDinhSqlTests` | 23/23 mã đạt |
| Bán vé, đặt trước | TV4 | `BanVeServiceTests`, `DatVeServiceTests`, `GiaoDichHttpTests`, `GiaoDichTaiTests`, `Issue27HttpTests` | 23/24 mã đạt, 1 đạt một phần. REQ-3.4 và BR-3.4 do TV5 làm |
| Tự hủy phiếu, giao diện chung | TV5 | `HuyPhieuQuaHanServiceTests`, `HuyPhieuQuaHanSqlTests`, `HuyPhieuQuaHanHttpTests`, `JobHuyPhieuSqlTests` | Đạt |

Độ phủ theo service: `HuyPhieuQuaHanService`, `TaiKhoanService`, `DangNhapService`, `BaoCaoService`, `TimChuyenService` đạt 100%. `TraCuuService` 98,5%, `BanVeService` 97,4%, `ChuyenBayService` 95,1%, `DatVeService` 87,3%, `QuyDinhService` 87,2%. Thấp nhất là `ChonChuyenService` 62,3%.

## 4. Ca kiểm thử của TV5

| ID | Mã SRS | Cách kiểm thử | Kết quả kỳ vọng | Kết quả thực tế |
|---|---|---|---|---|
| JOB-01 | REQ-3.4, BR-3.4 | Để máy demo hoạt động qua 00:00 UTC+7. Kiểm tra lịch sử task và dữ liệu demo. | Tác vụ được kích hoạt bởi lịch 00:00, action thành công, phiếu đủ điều kiện chuyển 1 → 3 và có nhật ký. | Đạt. (1) Trên DB demo, `NHATKY` ghi hủy `PD2026120599105` và `PD2026120599106` lúc 00:00:02 ngày 11/12/2026, tác nhân NULL (hệ thống). (2) Từ 20/12 đến 27/12/2026, tác vụ `SE104-HuyPhieuQuaHan` chạy đủ 8 ngày, mã 0. Các lượt đúng lịch gần nhất chạy lúc 00:00:01 (20, 22, 24, 26/12). Lịch sử Task Scheduler chỉ còn từ 17/12 nên không có event của lượt 11/12. |
| JOB-02 | REQ-3.4, BR-3.4 | Đối chiếu lịch sử tác vụ khi máy bỏ lỡ 00:00 và chạy script SQL trên DB test có seed gốc. | Tác vụ chạy bù, thủ tục xử lý cả phiếu còn giữ chỗ từ ngày trước. | Đạt. Tác vụ thật chạy bù lúc 01:20:55 ngày 23/12, 00:29:54 ngày 25/12 và 12:12:56 ngày 27/12/2026, đều có event 114 và mã 0. Các lượt này không có phiếu đủ điều kiện trên DB demo. `kiem_tra_job_huy_phieu.sql` mô phỏng phiếu của chuyến hôm qua trả PASS. Ngày 28/12/2026, trên DB thử riêng: máy ngủ đông từ 00:47:23, bỏ lỡ lịch 00:53, mở lại lúc 01:02:52. Tác vụ chạy bù lúc 01:08:50, event 114, mã 0. 3/3 phiếu quá hạn bị hủy, mỗi phiếu có một nhật ký, 2 phiếu còn hạn giữ nguyên. Chạy lần hai không hủy thêm. |
| JOB-03 | REQ-3.4, BR-3.4, REQ-4.3 | Chạy `database/kiem_tra/kiem_tra_quay_vong_ghe_tv5.sql` với chuyến/hạng có 10 ghế, 4 vé, 2 phiếu giữ chỗ quá hạn. Đo ghế trống và số nhật ký ở trước lần đầu, sau lần đầu và sau lần hai. | Ghế trống 4 → 6 → 6. Lần hai hủy 0 phiếu và ghi thêm 0 nhật ký hủy. | Đạt. Số phiếu hủy theo hai lượt là 2 → 0, ghế trống 4 → 6 → 6. Script in `PASS JOB-03: Ghe trong 4 -> 6 -> 6. Da rollback du lieu thu.` |
| JOB-04 | REQ-3.4, BR-3.4 | Chạy `database/kiem_tra/kiem_tra_job_huy_phieu.sql` trên DB test riêng có seed gốc. | Phiếu ngoài ngưỡng còn ở trạng thái 1. Phiếu đúng ngưỡng chuyển 3. Phiếu đã xuất vé giữ trạng thái 2. Nhật ký tự động có tác nhân hệ thống. Dữ liệu thử được rollback. | Đạt. Script in `PASS - Da rollback du lieu thu.` |
| JOB-05 | Yêu cầu Phase 2, SE-3 | Đăng nhập từng vai trò vào web test. Quản lý quét phiếu, quét lại, kiểm tra `NHATKY`. | Quản lý và Quản trị được quét. Vai trò khác bị từ chối. Nhật ký ghi đúng người quét. | Đạt. Nhân viên bán vé và Nhân viên điều hành không thấy nút, gửi POST trực tiếp nhận 403. Quản lý quét lần đầu báo “Đã hủy 2 phiếu đặt chỗ quá hạn.”, lần hai báo “Không có phiếu đặt chỗ quá hạn cần hủy.” Quản trị quét được. Nhật ký của hai phiếu ghi `tv4.demo.quanly`. |
| JOB-06 | REQ-3.4, BR-3.4 | Chạy trọn luồng qua Task Scheduler với thủ tục mới: đặt giờ cho một tác vụ tạm, để Windows tự kích hoạt, rồi quét lại trên web. DB thử được đổi quy định hủy để có phiếu đến hạn. | Tác vụ chạy đúng giờ, chỉ hủy phiếu đến hạn, hoàn ghế một lần, nhật ký ghi hệ thống. | Đạt. Hẹn 17:45:00, chạy đúng 17:45:00, mã 0. VN101/HV1 từ 4 ghế trống thành 6, DMSE201/HV2 từ 10 thành 11, DMSE203/HV2 chưa đến hạn giữ nguyên 10. Có 3 dòng nhật ký, tác nhân NULL. Quét lại trên web báo “Không có phiếu đặt chỗ quá hạn cần hủy.”, ghế không đổi. |
| CON-01 | REQ-2.4, BR-2.4 | Phối hợp TV4 dùng hai phiên bán cùng một ghế cuối. | Chỉ một giao dịch tạo vé, giao dịch còn lại báo hết ghế. | Đạt. `BanGheCuoi_HaiKetNoi_DungMotVe` đạt. `BanBan_TranhGheCuoi` với 20 người: 4 lượt thử, mỗi lượt đúng 1 vé. |
| CON-02 | REQ-2.5, REQ-3.4, BR-3.4 | Phối hợp TV4 cho xuất vé qua web và chạy thủ tục thật `dbo.usp_HuyPhieuQuaHan` trên cùng phiếu đến hạn hủy trong DB test. | Phiếu chỉ nhận một kết quả cuối, trạng thái khớp với dữ liệu `VE` và `NHATKY`. | Đạt. Dùng thủ tục thật, kiểm cả hai thứ tự khóa: `ProcedureHuyThat_GiuKhoaTruoc_XuatKhongTaoVeVaChiTraGheMotLan`, `XuatGiuKhoaTruoc_ProcedureHuyThatChoVaGiuNguyenVeDaXuat`, `F01_XuatVeVaJobThat_HaiThuTu`. |
| BM4-01 | REQ-4.1, BR-4.1 | Mở BM4 mặc định, rồi kết hợp sân bay đi, sân bay đến, ngày và hạng vé. Có một chuyến đã khởi hành lúc 00:05 cùng ngày. | Bộ lọc AND, mặc định 30 ngày và chỉ chuyến chưa khởi hành. | Đạt. Mặc định trả 16 chuyến chưa khởi hành trong 30 ngày, không có VN111 đã bay. Lọc HAN → DAD, ngày 06/01/2027, HV1 trả đúng VN106 với 12 ghế trống. Phần hiện chuyến đã khởi hành do `TraCuu_MaConGheKhoiHanhVaPhanTrang_LocTruocKhiDem` kiểm. |
| BM4-02 | REQ-4.1, BR-4.3 | Tìm theo mã và thử cờ chỉ còn ghế với hạng đã bán hết. | Có thể dùng hai tiêu chí theo SRS. Kết quả rỗng có thông báo phù hợp. | Đạt. Tìm VN106 trả đúng một chuyến. VN113/HV1 đã bán hết 2 ghế: không bật cờ thì hiện 0 ghế trống, bật “Chỉ chuyến còn ghế” thì báo “Không tìm thấy chuyến bay phù hợp.” |
| BM4-03 | REQ-4.1, BR-4.2 | Thử sân bay đi trùng sân bay đến, đảo từ/đến ngày, khoảng ngày dài hơn một năm. | Báo lỗi từng trường hợp, không trả dữ liệu tìm kiếm. | Đạt 3/3. Thông báo lần lượt là “Sân bay đi và sân bay đến không được trùng nhau.”, “Từ ngày không được lớn hơn đến ngày.” và “Khoảng tra cứu tối đa một năm.” |
| BM4-04 | REQ-4.2 | Thêm đủ chuyến để vượt một trang, lọc và chuyển trang. | Thứ tự nhất quán, giữ bộ lọc, không lặp hay mất dòng giữa các trang. | Đạt bằng HTTP test `TraCuu_ChiTuNgay_GioiHan30NgayVaGiuKhoangKhiPhanTrang` và `TraCuu_ChiDenNgay_GioiHan30NgayVaGiuKhoangKhiPhanTrang`, mỗi ca 22 chuyến. |
| BM4-05 | REQ-4.3 | Đối chiếu từng hạng với tổng ghế, vé đã bán và phiếu trạng thái 1. Dùng cả phiếu trạng thái 2, 3. | Ghế trống = tổng ghế − vé đã bán − phiếu trạng thái 1. Không trừ thêm phiếu đã xuất vé hay đã hủy. | Đạt. VN101/HV1 hiển thị 10 / 4 / 2 / 4, có thêm phiếu trạng thái 2 và 3 không bị trừ vào ghế trống. |
| BM4-06 | REQ-4.4, BR-4.4 | Từ BM4 mở Chi tiết, Bán vé và Đặt vé. Thử chuyến còn ghế nhưng đã quá hạn đặt, và chuyến hết ghế. | Mở đúng chuyến ở Chi tiết/BM2/BM3. Nút Bán và Đặt tuân thủ hai điều kiện riêng. | Đạt. Chi tiết VN102 có ghế và giá từng hạng, sân bay trung gian DAD dừng 15 phút. Hai liên kết Bán vé và Đặt trước mở thẳng biểu mẫu hành khách. VN109/HV1 bay trong ngày: bật Bán vé, khóa Đặt trước. VN113/HV1 hết ghế: khóa cả hai. |
| BM4-07 | REQ-4.2, BR-4.5 | Đo thời gian tra cứu. Giữ khóa độc quyền trên `CHUYENBAY` để truy vấn vượt 10 giây. | Tra cứu dưới 2 giây theo PE-1. Quá 10 giây thì dừng và đề nghị thu hẹp điều kiện. | Đạt. 20 lượt tuần tự: trung vị 15 ms, lớn nhất 37 ms. Khi giữ khóa bảng, trang trả lời sau 10,02 giây với câu “Tra cứu quá 10 giây. Vui lòng thử lại sau hoặc thu hẹp điều kiện tìm kiếm.” Sau khi nhả khóa: 28 ms. |
| BM5-01 | REQ-5.1, REQ-5.3, BR-3.6, BR-5.3, BR-5.4 | Chọn tháng có vé bán trực tiếp, vé xuất từ phiếu và chuyến chưa bán vé. Đối chiếu số vé và tổng giá lưu trong `VE`. | Có chuyến 0 vé. Vé xuất từ phiếu được tính một lần. Phiếu đặt hoặc đã hủy không tạo doanh thu. | Đạt. Tháng 12/2026 có 9 chuyến, gồm 5 chuyến 0 vé, sắp theo doanh thu giảm dần. Trên DB thử thứ nhất, tổng 11 vé và 16.280.000 VNĐ khớp truy vấn SQL. |
| BM5-02 | REQ-5.2, REQ-5.3, BR-5.4, BR-5.6 | Chọn cả năm, đối chiếu từng dòng với tổng BM5.1 của tháng tương ứng. | Đủ 12 tháng. Từng tổng tháng khớp, tiền VNĐ có phân cách hàng nghìn. | Đạt đủ 12/12 tháng của năm 2026, từng tháng khớp BM5.1. Ca `BaoCao_DoiChieuDu12Thang_TheoNgayKhoiHanhVaGiaLuuTrenVe` kiểm dữ liệu có doanh thu ở nhiều tháng. |
| BM5-03 | REQ-5.3, BR-5.5 | Dùng kỳ doanh thu bằng 0 và kỳ có nhiều dòng gây lệch làm tròn. | Kỳ 0 có toàn bộ tỉ lệ 0,00%. Kỳ dương làm tròn hai chữ số, dòng lớn nhất bù sai số để tổng đúng 100,00%. | Đạt. Tháng 11/2026 có doanh thu 0, tổng tỉ lệ 0,00%. Với 6 chuyến có doanh thu, tổng 15.469.000 VNĐ, cộng các tỉ lệ làm tròn riêng ra 100,01%. Giao diện hiện VN101 là 40,72% và tổng đúng 100,00%. |
| BM5-04 | BR-5.1 | Kiểm tra đường dẫn báo cáo và URL xuất tệp bằng cả bốn vai trò. | Quản lý được truy cập. Vai trò khác bị từ chối truy cập. | Đạt. Quản lý xem và xuất được. Ba vai trò còn lại nhận 403 ở cả ba đường dẫn. |
| BM5-05 | BR-5.2 | Chọn kỳ tương lai và kỳ hiện tại theo giờ UTC+7. | Kỳ tương lai bị từ chối. Kỳ hiện tại hiển thị ngày tạm tính. | Đạt. Tháng 01/2027 và năm 2027 báo “Kỳ báo cáo không được ở tương lai. – BR-5.2”. Bốn yêu cầu xuất tệp trả 400. Kỳ hiện tại hiện “Số liệu tạm tính đến 27/12/2026 17:51”. |
| BM5-06 | REQ-5.4 | Với từng loại báo cáo, xuất PDF, Excel và in thử. Mở tệp, so kỳ, số dòng, tổng doanh thu với màn hình. | Tệp mở được, đúng kỳ và số liệu. Bản in đọc được và ẩn menu. | Đạt. Bốn tệp đúng kỳ, có ghi chú tạm tính. BM5.1 đủ 8 chuyến, tổng 8 vé, 10.170.000 VNĐ. BM5.2 đủ 12 tháng, tổng 9 chuyến, 10.170.000 VNĐ. Bản in được xuất ra PDF từ Edge trên DB `_P4`: BM5.1 đủ 8 chuyến, BM5.2 đủ 12 tháng, có dòng tạm tính, mỗi báo cáo gọn một trang và không còn menu, nút bấm. |
| UI-01 | SRS 3.1, thông báo và phím tắt | Mở trình duyệt thật, lưu vé, tạo phiếu, đổi quy định, tạo tài khoản bằng bàn phím. | Thông báo ẩn sau 3 giây. Ctrl+S lưu, Esc hủy, Enter sang trường kế tiếp, F1 và F3 giữ nguyên. | Đạt trên bản có phần sửa của TV5. Thông báo ẩn sau khoảng 3,1 giây. BM1, BM2, BM3, QĐ6 đều nhận phím tắt. Ở BM2, Ctrl+S không lưu khi chưa chọn “Đã nhận đủ tiền tại quầy”, và không sang bước xem lại khi hạng vé thiếu ghế. Sau review của TV4, đã kiểm thêm trên Edge với bán trực tiếp, đặt trước và xuất vé từ phiếu. Esc đưa số khách, tổng tiền, cảnh báo ghế, lỗi thiếu tiền, hướng dẫn thanh toán và ô xác nhận về trạng thái ban đầu. Ctrl+S và Esc chỉ chạy khi con trỏ ở trong biểu mẫu, nhấn từ menu trái không gửi hay xóa gì. |
| UI-02 | SRS 3.1, bố cục 1366×768 | Đo 23 màn hình ở ba bề rộng 1366, 1536 và 1920: bảng tràn, nút xuống dòng, trang cuộn ngang. | Không tràn, không có nút xuống dòng. | Đạt trên bản có phần sửa của TV5. 69/69 lượt đo đạt. Bước đổi hạng và xem lại với 5 khách của TV4 đo riêng ở 1366 và 1920, không tràn. |
| UI-03 | REQ-2.6, REQ-3.3 | Mở bản in của vé và phiếu đặt chỗ. | Đủ thông tin, đúng mã. | Đạt. Bản in vé có hành trình, giờ khởi hành, hành khách và giá. Bản in phiếu có thêm hạn xuất vé. |

## 5. Đối chiếu 66 mã REQ và BR

Cột “Ca tự động” ghi tên ca trong thư mục `Tests`, tất cả đều đạt trong lượt 480 ca. Mã JOB, CON, BM4, BM5 nằm ở mục 4.

### 4.1 Nhận lịch chuyến bay (TV3)

| Mã | Nội dung kiểm | Ca tự động | Bằng chứng web hoặc QA | Trạng thái |
|---|---|---|---|---|
| REQ-1.1 | Nhập thông tin chung BM1 | `DieuHanhVaQuanLy_TaoThanhCongGhiNhatKyTrongGiaoDich` | Lưu VN209, báo “Đã lưu lịch chuyến bay VN209.” | Đạt |
| REQ-1.2 | Nhập ghế theo hạng đang hoạt động | `KhoiTaoBm1_ChiTraDanhMucHoatDongVaKiemTraDuDanhMuc` | Nhập 10 và 30 ghế, tổng trên form hiện 40 | Đạt |
| REQ-1.3 | Nhập sân bay trung gian | `Tao_ThoiGianBayVaTrungGian_DocDongThamSoQd1` | Lưu 2 sân bay dừng 10 và 20 phút, DB có đủ 2 dòng | Đạt |
| REQ-1.4 | Kiểm tra QĐ1 rồi lưu | `Tao_SanBayNgungHoacQuaSoToiDa_TuChoiBr12`, `ChuyenBay41_TaoSuaXoaMem_HienThiVaAnTrenTraCuu44` | 10 trường hợp sai đều bị chặn (400 hoặc 409) | Đạt |
| REQ-1.5 | Sửa, xóa chuyến chưa có giao dịch | `SuaVaXoa_ChuyenChuaGiaoDich_ThanhCong` | Sửa VN209 thành 1.300.000, xóa VN110 (`DaXoa` = 1) | Đạt |
| BR-1.1 | Mã 3–10 ký tự, không trùng | `Tao_MaKhongHopLe_TuChoiBr11`, `Tao_TrungMa_Tra409`, `KiemTraMa_PhatHienSaiDinhDangVaTrungMa` | `V-` nhận 400, VN101 nhận 409 “Mã chuyến bay đã tồn tại.” | Đạt |
| BR-1.2 | Sân bay đang hoạt động, không vượt số tối đa | `Tao_SanBayNgungHoacQuaSoToiDa_TuChoiBr12` | Không chạy riêng trên web | Đạt |
| BR-1.3 | Các sân bay phải khác nhau | `Tao_SanBayTrungNhau_TuChoiBr13` | SGN–SGN và hai lần DAD đều nhận 400 | Đạt |
| BR-1.4 | Thời gian bay ≥ 30 phút | `ChuyenBay41_ViPhamThoiGianBayToiThieu_BiChan400` | 29 phút nhận 400 | Đạt |
| BR-1.5 | Tối đa 2 sân bay trung gian, dừng 10–20 phút | `Tao_ThoiGianBayVaTrungGian_DocDongThamSoQd1` | 9 phút và 3 sân bay nhận 400, biên 10 và 20 phút lưu được | Đạt |
| BR-1.6 | Ngày tương lai, giá > 0, tổng ghế > 0 | `Tao_NgayQuaKhuGiaKhongDuongHoacTongGheBang0_TuChoiBr16` | Ba trường hợp đều nhận 400 | Đạt |
| BR-1.7 | Chặn sửa, xóa khi đã có vé hoặc phiếu | `SuaVaXoa_DaPhatSinhGiaoDich_TuChoiBr17`, `KhoaChuyenBay_TichHopSuaLichVaBanVe`, `KhoaChuyenBay_TichHopSuaLichVaDatVe` | Sửa và xóa VN101 đều bị từ chối | Đạt |
| BR-1.8 | Lỗi CSDL thì rollback, giữ dữ liệu form | `Tao_NhatKyLoi_RollbackGiaoDich` | Dùng trigger gây lỗi khi thêm chuyến: báo “Không thể lưu, vui lòng thử lại”, form còn VN209, DB có 0 dòng | Đạt |

### 4.2 Bán vé (TV4)

| Mã | Nội dung kiểm | Ca tự động | Bằng chứng web hoặc QA | Trạng thái |
|---|---|---|---|---|
| REQ-2.1 | Chọn chuyến, xem ghế trống | `XemChuyenHang_HetGheVanHienThi_KhongMoTransactionGhi` | Bước 1 của BM2 hiện VN101/HV1 còn 4 / 10 ghế | Đạt |
| REQ-2.2 | Nhập hành khách, chọn hạng | `HopLe_TrimHoTenVaGiuSoKhongDau`, `FormNhapLieu_400GiuLoiTrenBieuMau` | Nhập 1 khách và 2 khách trong một giao dịch, xem lại rồi lưu thành công | Đạt |
| REQ-2.3 | Tự tính giá, chỉ đọc | `BanTrucTiep_GiaTuChuyenVaHang_LuuActorVaAudit`, `BanVe_PrgGiaVaActorTuServer_InLaiChiDoc` | VN101/HV1: 1.500.000 × 105% = 1.575.000 VNĐ | Đạt |
| REQ-2.4 | Lưu vé, cập nhật ghế, cấp mã | `SucChua_BanTrucTiepGiamMotGhe_XuatTuPhieuGiuNguyen` | Cấp mã `VE2026122700001`. Giao dịch 2 khách cấp hai mã liên tiếp | Đạt |
| REQ-2.5 | Xuất vé từ phiếu | `XuatTuPhieu_DungDuLieuDuoiKhoa_VaXuatDuocKhiHetGheTrong`, `DatVaXuatVe_PrgBangDuLieuPhieuDaLuu` | `PD2026122698206` chuyển sang trạng thái 2 và có đúng 1 vé | Đạt |
| REQ-2.6 | In vé, in lại | `BanVe_PrgGiaVaActorTuServer_InLaiChiDoc` | Mở trang in theo mã vé, trả 200 và đúng mã | Đạt |
| BR-2.1 | Còn ghế mới bán, hết ghế thì gợi ý hạng khác | `BanTrucTiep_HetGhe_TraXungDot`, `HetGhe_409_VaChungTuKhongTonTai_404` | VN113/HV1 hết ghế: báo “Hạng vé của chuyến bay đã hết ghế.”, gợi ý Phổ thông còn 4 ghế kèm nút “Chọn hạng này”. Nhóm 5 khách khi hạng Thương gia còn 4 ghế: báo thiếu 1 ghế, bấm “Đổi sang Phổ thông (HV2)” thì giữ nguyên thông tin khách | Đạt |
| BR-2.2 | Không bán chuyến đã khởi hành | `BanTrucTiep_DaDenGioKhoiHanh_TuChoi`, `BanVe_GiaTriBienThoiDiemKhoiHanh` | VN111 bị chặn ngay khi mở. Chuyến đến giờ bay giữa lúc xem lại và lúc xác nhận: nhận 400, không lưu vé | Đạt |
| BR-2.3 | Họ tên, CMND, điện thoại | `HoTen_Thieu`, `Cmnd_SaiDinhDang`, `DienThoai_SaiDinhDang`, `HanhKhach_HopDenVaGiaTriBien` | CMND `123` và số `1912345678` nhận 400 | Đạt |
| BR-2.4 | Trừ ghế và ghi vé trong một giao dịch, báo “Ghế vừa hết, vui lòng chọn hạng khác” | `BanGheCuoi_HaiKetNoi_DungMotVe`, `BanTrucTiep_LoiSauGhiAudit_RollbackCaVeVaNhatKy`, `BanBan_TranhGheCuoi`, `BanVe_GheCuoiBiLaySauXem_ChiGoiYDeDoiSoat` | Hai người cùng xem lại ghế cuối, một người lưu trước: người sau nhận 409, DB chỉ có thêm 1 vé. Trang báo “Hạng vé của chuyến bay đã hết ghế.”, giữ thông tin khách và gợi ý Phổ thông còn 4 ghế. Vì đã thu tiền nên gợi ý chỉ để tham khảo, nhân viên phải đối soát trước. | Đạt |
| BR-2.5 | Phiếu trạng thái 1, giá theo phiếu, không trừ thêm ghế, báo “Phiếu đặt không còn hiệu lực” | `XuatTuPhieu_TrangThaiDaDoiSauDinhVi_TuChoi`, `GiaGiuCho_KhiDonGiaDoi_Bm2VanXuatDungGiaCu` | Xuất lại phiếu trạng thái 2 và 3 đều nhận 409, không phát sinh vé. Câu hiện ra là “Phiếu đặt chỗ không còn ở trạng thái chờ xuất vé.”, khác câu “Phiếu đặt không còn hiệu lực” của SRS. TV4 giữ câu này vì nêu rõ lý do phiếu không xuất được vé. | Đạt một phần |
| BR-2.6 | Mã `VE` + ngày + 5 số, in lại được | `MaVe_DongThoiTrenHaiCap_KhongTrung`, `MaVe_VaNgayLuu_DoiCungNhauQuaNuaDemUtc7`, `LayVe_MaChungTuSaiBien_Tra400` | Hai vé liên tiếp có mã 00001 và 00002 | Đạt |
| BR-2.7 | 20 lượt/phút/tài khoản, 60 lượt/phút/IP | `TaiKhoan_20LuotDat_Luot21Bi429VaGhiNhatKy`, `Ip_60LuotDat_Luot61Bi429_IpKhacKhongAnhHuong`, `GioiHanTaiKhoan_QuaNguongTra429`, `BanVe_XemLaiDoiHang_KhongTruHanMucLuu` | Lưu được đủ 20 vé trong một phút. Bước xem lại đếm riêng, lần thứ 21 nhận 429. | Đạt |

### 4.3 Đặt vé (TV4, phần tự động hủy của TV5)

| Mã | Nội dung kiểm | Ca tự động | Bằng chứng web hoặc QA | Trạng thái |
|---|---|---|---|---|
| REQ-3.1 | Nhập phiếu BM3 | `TaoPhieu_HopLe_LuuGiaGiuChoActorVaAudit` | Tạo `PD2026122700001` cho DMSE205/HV2 | Đạt |
| REQ-3.2 | Kiểm tra thời hạn và còn chỗ | `TaoPhieu_BienNgayLichTheoQuyTacTamThoi`, `TaoPhieu_HetGhe_Tra409` | VN109 bay trong ngày và VN113/HV1 hết ghế đều không mở được biểu mẫu đặt | Đạt |
| REQ-3.3 | Lưu phiếu, giữ ghế, chốt giá, trả mã phiếu và hạn chót xuất vé | `SucChua_CacFixtureDocLap_DatConBa_HuyLenNam_XuatVanBon` | Phiếu có mã, giá giữ chỗ và dòng “Xuất vé trước 02/01/2027 00:00 (UTC+7)”. Bản in phiếu cũng có dòng này. | Đạt |
| REQ-3.4 | Tự động hủy lúc 00:00 | `QuetThat_ChoGiaoDichDangKhoaChuyen_HuyThuCongThang`, `JobThat_KhongGhiDuocAudit_RollbackRoiChayBu` | JOB-01 đến JOB-06, CON-02 | Đạt |
| REQ-3.5 | Hủy theo yêu cầu, tìm theo mã, CMND, điện thoại | `TimPhieuTheoHanhKhach_TheoTungTieuChiVaTheoCap`, `HuyPhieu_GetChiXacNhan_PostHuyVaHuyLapTra409` | Tìm bằng CMND ra đúng phiếu, hủy thành công | Đạt |
| BR-3.1 | Đặt chậm nhất 1 ngày trước, báo “Chỉ được đặt vé chậm nhất 1 ngày trước ngày khởi hành” | `DatVe_GiaTriBienNuaDemTheoQd3`, `HetHanDat_HienSoNgayTheoQd3` | VN109 bay trong ngày bị chặn. Hết hạn giữa lúc xem lại và lúc xác nhận: nhận 400, không lưu phiếu. Câu hiện ra là “Chỉ được đặt trước chậm nhất 1 ngày trước ngày khởi hành.”, số ngày lấy từ `THAMSO`. | Đạt |
| BR-3.2 | Còn ghế mới giữ chỗ, chống tranh chấp | `HaiDatGheCuoi_ChiMotPhieuVaMotAudit`, `BanVaDatGheCuoi_ChiMotChungTuVaMotAudit`, `DatDat_TranhGheCuoi` | Hết ghế thì không mở được biểu mẫu, có gợi ý hạng khác | Đạt |
| BR-3.3 | Hành khách theo BR-2.3, mã `PD` + ngày + 5 số | `TaoPhieu_HanhKhachSai_KhongKhoaHayGhi`, `MaPhieu_DongThoiTrenHaiCap_KhongTrung` | `PD2026122700001` | Đạt |
| BR-3.4 | Hủy phiếu trạng thái 1 vào ngày khởi hành, chạy bù, không hoàn ghế hai lần | `QuetThat_AuditLoiThiRollback_SauDoQuetLaiDungMotLan`, `ProcedureHuyThat_GiuKhoaTruoc_XuatKhongTaoVeVaChiTraGheMotLan` | JOB-01 đến JOB-06 | Đạt |
| BR-3.5 | Chỉ hủy phiếu trạng thái 1, có xác nhận | `HuyPhieu_TrangThaiKetThuc_KhongDoiHayGhiAudit`, `HuyPhieu_GetChiXacNhan_PostHuyVaHuyLapTra409` | Hủy lần hai nhận 409 | Đạt |
| BR-3.6 | Phiếu không vào doanh thu, áp dụng giới hạn tần suất | `BaoCaoRepository_LeftJoinVeGomCaChuyenKhongCoVe`, `TaiKhoan_20LuotDat_Luot21Bi429VaGhiNhatKy` | BM5-01 | Đạt |

### 4.4 Tra cứu chuyến bay (TV2, TV5 test chéo)

| Mã | Nội dung kiểm | Ca tự động | Bằng chứng web hoặc QA | Trạng thái |
|---|---|---|---|---|
| REQ-4.1 | Tra cứu nhiều tiêu chí | `TraCuuRepository_LocAndVaTinhGheTrong3NFChinhXac`, `ChuanHoaMaVaCoGhe_MacDinhChiChuyenChuaKhoiHanh` | BM4-01, BM4-02, BM4-03 | Đạt |
| REQ-4.2 | Bảng BM4, sắp xếp, phân trang | `TraCuu_MaConGheKhoiHanhVaPhanTrang_LocTruocKhiDem` | BM4-04, BM4-07 | Đạt |
| REQ-4.3 | Ghế trống và ghế đặt đúng | `SucChua_MuoiGheBonVeHaiPhieuDangCho_ConBonGhe` | BM4-05, JOB-03 | Đạt |
| REQ-4.4 | Mở chi tiết, BM2, BM3 từ kết quả | `TraCuu_KhongLocHangVe_ChonHangTruocKhiMoBanDat`, `TraCuu_NhanVienBanVeXemChiTietVaGiuHangVe_KhongCanQuyenLichBay` | BM4-06 | Đạt |
| BR-4.1 | Kết hợp AND, khoảng ngày mặc định | `KhongChonNgay_MacDinh30NgayVa20DongMoiTrang` | BM4-01 | Đạt |
| BR-4.2 | Từ ≤ đến, tối đa 1 năm, hai sân bay khác nhau | `TuNgayLonHonDenNgay_NemDuLieuKhongHopLe`, `KhoangHonMotNam_BaoLoiTruocKhiTruyVan_KhoangDungMotNamHopLe`, `SanBayDiTrungDen_NemDuLieuKhongHopLe` | BM4-03 | Đạt |
| BR-4.3 | Cờ còn ghế, thông báo không có kết quả | `ChuanHoaMaVaCoGhe_MacDinhChiChuyenChuaKhoiHanh` | BM4-02 | Đạt |
| BR-4.4 | Điều kiện bật nút Bán và Đặt | `TraCuu_QuaHanDatNhungChuaKhoiHanh_ChiBatBanVe` | BM4-06 | Đạt |
| BR-4.5 | Dưới 2 giây, quá 10 giây thì dừng | `DuTamIndex_TraCuu10000ChuyenDuoi2Giay_VaThuExecutionPlan`, `TraCuu_Qua10Giay_DungVaHuongDanThuHepDieuKien` | BM4-07 | Đạt |

### 4.5 Báo cáo (TV2, TV5 test chéo)

| Mã | Nội dung kiểm | Ca tự động | Bằng chứng web hoặc QA | Trạng thái |
|---|---|---|---|---|
| REQ-5.1 | Báo cáo tháng BM5.1 | `LapBaoCaoThang_CoChuyen0Ve_TinhTongVaTiLe100` | BM5-01 | Đạt |
| REQ-5.2 | Báo cáo năm BM5.2 | `LapBaoCaoNam_Du12ThangKeCaThang0DoanhThu` | BM5-02 | Đạt |
| REQ-5.3 | Tính doanh thu và tỉ lệ | `TinhTiLeLamTron100_ChiaDeuBaPhan_TongBang100` | BM5-01, BM5-02, BM5-03 | Đạt |
| REQ-5.4 | Xuất PDF, Excel, in | `XuatExcelVaPdf_TaoFileHopLe`, `Excel_DungKyThuTuSoLieuTongVaThietLapIn` | BM5-06 | Đạt |
| BR-5.1 | Chỉ Quản lý | `NgoaiQuanLy_KhongDuocXemHayXuatBaoCao`, `BaoCao_XemVaBonDuongXuat_ChanNhanVien403` | BM5-04 | Đạt |
| BR-5.2 | Chặn kỳ tương lai, ghi chú tạm tính | `KyTuongLai_BiChanTrenCaXemVaBonDuongXuat`, `KyHienTai_CoGhiChuTamTinh_KyCuKhongCo` | BM5-05 | Đạt |
| BR-5.3 | Doanh thu theo giá lưu trên vé | `BaoCao_DoiChieuDu12Thang_TheoNgayKhoiHanhVaGiaLuuTrenVe` | BM5-01 | Đạt |
| BR-5.4 | Có chuyến 0 vé, đủ 12 tháng | `BaoCaoRepository_LeftJoinVeGomCaChuyenKhongCoVe`, `LapBaoCaoNam_KhongCoDoanhThu_VanDu12ThangVaTong0` | BM5-01, BM5-02 | Đạt |
| BR-5.5 | Làm tròn, tổng đúng 100,00% | `LamTron_BuChenhLechAmVaDuongVaoDongDoanhThuLonNhat`, `TinhTiLeLamTron100_TongDoanhThuBang0_TatCaBang0` | BM5-03 | Đạt |
| BR-5.6 | Tháng khớp năm, tiền có dấu chấm | `BaoCao_DoiChieuDu12Thang_TheoNgayKhoiHanhVaGiaLuuTrenVe`, `TienVnd_DinhDangDung` | BM5-02 | Đạt |

### 4.6 Thay đổi quy định (TV3)

| Mã | Nội dung kiểm | Ca tự động | Bằng chứng web hoặc QA | Trạng thái |
|---|---|---|---|---|
| REQ-6.1 | Đổi tham số QĐ1, danh sách sân bay | `SanBay_ThemSuaNgungXoa_TuanThuBr63Br64Br66` | Tăng số sân bay tối đa 10 → 12, thêm được UIH | Đạt |
| REQ-6.2 | Đổi hạng vé, tỉ lệ | `HangVe_ThemSuaNgungXoa_TuanThuBr63Br64` | Thêm HV3 với tỉ lệ 90% | Đạt |
| REQ-6.3 | Đổi thời hạn QĐ3 | `DatVe_ApDungThamSoMoiNgayKhiQuyDinhThayDoi` | Đổi thành 2 ngày, VN108 lập tức không đặt được | Đạt |
| REQ-6.4 | Lưu và áp dụng quy định | `XemTruocVaCapNhatThamSo_ThanhCongGhiNhatKyVaTangRowVersion` | Có trang xác nhận giá trị cũ và mới trước khi lưu | Đạt |
| BR-6.1 | Chỉ Quản lý, có xác nhận và nhật ký | `KhongPhaiQuanLy_BiTuChoi403`, `QuyDinh46_NhanVienBanVeKhongCoQuyen_BiChan403` | `NHATKY` lưu giá trị cũ và mới | Đạt |
| BR-6.2 | Miền giá trị | `ThamSo_NgoaiMienHopLe_TuChoi` | Dừng tối thiểu 25 > tối đa 20 và hạn đặt 0 đều nhận 400 | Đạt |
| BR-6.3 | Tối thiểu 2 sân bay, 1 hạng, không vượt số tối đa | `SanBay_ThemSuaNgungXoa_TuanThuBr63Br64Br66`, `HangVe_ThemSuaNgungXoa_TuanThuBr63Br64` | Thêm sân bay thứ 11 khi tối đa là 10 nhận 400 | Đạt |
| BR-6.4 | Không xóa danh mục đang được dùng | `QuyDinhService_HieuLucKhongHoiTo_VaCamXoaDanhMucDangThamChieu` | Xóa SGN bị từ chối | Đạt |
| BR-6.5 | Hiệu lực ngay, không hồi tố | `ThayDoiQuyDinh_CoHieuLucNgayKhongHoiTo_Br65` | Chuyến mới 40 phút bị chặn sau khi đổi thành 45, VN108 vẫn 50 phút | Đạt |
| BR-6.6 | Hai người cùng sửa | `QuyDinhService_XungDotRowVersion_Tra409VaRollback`, `QuyDinh46_RowVersionCuBiXungDot409_VaKhongHoiToChuyenDaTao` | Lưu lại phiên bản cũ nhận 409 “Quy định đã được người khác thay đổi.” | Đạt |

## 6. Yêu cầu phi chức năng

| Mã | Bằng chứng | Trạng thái |
|---|---|---|
| PE-1 | 20 người dùng cùng lúc: tra cứu lâu nhất 319 ms (1.380 lượt), lưu vé 255 ms (537 lượt), lưu phiếu 271 ms (529 lượt). 295 lượt bị từ chối ở bước xem lại, chưa lưu gì. `DuTamIndex_TraCuu10000ChuyenDuoi2Giay_VaThuExecutionPlan` đạt với 10.000 chuyến. | Đạt trên máy phát triển |
| PE-2 | Xem, xuất PDF, xuất Excel hai loại báo cáo, mỗi loại 5 lượt: lâu nhất 40 ms. Test của TV1 với 20 người: 52 ms. | Đạt với dữ liệu demo |
| PE-3 | Test tải của TV1 với 10 và 20 người đăng nhập, tra cứu, xem báo cáo đều đạt. Lượt 25 giây của TV5 không có lỗi 5xx. Đăng nhập 20 người cùng lúc mất trung bình 1,45 giây. | Đạt |
| SA-1 | `ExecuteInTransaction_CoLoiThiRollbackVaGiuLoiGoc`, `HuyPhienKhiChuaCommit_DuLieuKhongDuocLuu` | Đạt |
| SA-2 | `BanGheCuoi_HaiKetNoi_DungMotVe`, `BanDat_TranhGheCuoi`. Sau tải, 0 hạng vé vượt ghế. | Đạt |
| SA-3 | Hủy phiếu có trang xác nhận. `NHATKY` có dòng “Hủy phiếu”, “Xóa chuyến bay”. | Đạt |
| SE-1 | `QuyTac_ViPhamSe1`, `ChuaDangNhap_DocVaGhiYeuCauDangNhap` | Đạt |
| SE-2 | `Tao_BamMatKhauGhiNhatKyTrongGiaoDich`, `BamRoiKiemTra_DungMatKhauThiDat` | Đạt |
| SE-3 | `MaTranQuyen`, `NhanVienDieuHanh_DocVaGhiBiTuChoi403`. 20 yêu cầu sai quyền cùng lúc đều nhận 403. | Đạt |
| SE-4 | Mã có `UseHttpsRedirection`, HSTS và cookie `Secure` ngoài môi trường Development. | Qua rà mã, chưa thử trên máy demo |
| SE-5 | `NHATKY` ghi đăng nhập, bán vé, đặt trước, hủy phiếu, sửa lịch bay, đổi quy định, vượt tần suất. | Đạt |

Cách đo tải của TV5: 20 phiên trong 25 giây, khoảng một nửa là tra cứu, dùng hai tài khoản demo. Hạn mức tần suất và số ghế trong DB thử được nâng lên. Web và SQL Server chạy cùng một máy.

## 7. Việc còn lại

| Người phụ trách | Mã | Việc cần làm | Vị trí |
|---|---|---|---|
| Cả nhóm | BR-2.5 | TV4 giữ câu “Phiếu đặt chỗ không còn ở trạng thái chờ xuất vé.” Nếu nhóm đồng ý thì sửa câu tương ứng trong SRS | `BLL/GiaoDich/BanVeService.cs:136` |
| TV1 | Code Freeze | Đưa `develop` lên `main`. `origin/main` vẫn ở `23820a4` | Git |
| Người giữ máy demo | Thủ tục hủy phiếu | Nếu demo trên máy khác: chạy `04_job_huy_phieu.sql`. Máy TV5 đã sao lưu và chạy ngày 28/12/2026, thủ tục khớp repo, dữ liệu không đổi | `database/README.md` |
| Cả nhóm | SRS mục 6 | Chuỗi giao diện chưa tách tệp tài nguyên. Cần thống nhất làm hay điều chỉnh SRS | `Web/Views` |

**Chưa xác minh:** bản phát hành trên `main` và việc chạy trên máy mang đi demo. Kết quả GitHub Actions xem tại PR 24.

## 8. Lấy bằng chứng tác vụ 00:00

Chạy bằng PowerShell trên máy đã cài tác vụ. Các lệnh chỉ đọc dữ liệu.

~~~powershell
Get-ScheduledTaskInfo -TaskName 'SE104-HuyPhieuQuaHan' | Format-List LastRunTime, LastTaskResult, NextRunTime
$loc = "*[EventData[Data[@Name='TaskName']='\SE104-HuyPhieuQuaHan']]"
Get-WinEvent -LogName 'Microsoft-Windows-TaskScheduler/Operational' -FilterXPath $loc -MaxEvents 25 | Select-Object TimeCreated, Id
~~~

`LastTaskResult` bằng 0 là chạy thành công. Event 107 là chạy theo lịch, 114 là chạy bù, 201 là hoàn tất. Mã phiếu đã hủy xem trong bảng `NHATKY`, dòng do tác vụ tạo có `MaNguoiDung` là NULL.
