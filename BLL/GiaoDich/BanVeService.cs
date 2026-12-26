using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Enums;
using AirlineBooking.Common.HangSo;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.Common.ThoiGian;
using AirlineBooking.DAL.Data;
using AirlineBooking.DAL.GiaoDich;
using AirlineBooking.DAL.HeThong;

namespace AirlineBooking.BLL.GiaoDich;

public sealed class BanVeService(
    IDbSession session,
    ISucChuaRepository sucChua,
    IVeRepository veRepository,
    IPhieuDatChoRepository phieuRepository,
    IThamSoRepository thamSo,
    IAuthContext auth,
    IDongHo dongHo,
    INhatKyService nhatKy) : IBanVeService
{
    public async Task<ChuyenHangGiaoDichDto> XemChuyenHangAsync(string maChuyenBay, string maHangVe, CancellationToken ct = default)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        QuyTacGiaoDich.KiemTraMaCap(maChuyenBay, maHangVe);
        var cap = await sucChua.DocAsync(maChuyenBay, maHangVe, ct)
            ?? throw new KhongTimThayException("Không tìm thấy chuyến bay hoặc hạng vé trên chuyến.");
        QuyTacGiaoDich.KiemTraCapHoatDong(cap);
        QuyTacGiaoDich.KiemTraChuaKhoiHanh(cap.ChuyenBay, dongHo.BayGio);

        var chuyen = cap.ChuyenBay;
        var hang = cap.HangVe;
        return new ChuyenHangGiaoDichDto(chuyen.MaChuyenBay, chuyen.MaSanBayDi, chuyen.MaSanBayDen,
            chuyen.NgayGioKhoiHanh, hang.MaHangVe, hang.TenHangVe, QuyTacGiaoDich.TinhGiaHienTai(chuyen, hang),
            cap.SoGhe, cap.SoGheTrong);
    }

    public Task<IReadOnlyList<HangVeConGheDto>> GoiYHangConGheAsync(
        string maChuyenBay, string maHangVe, CancellationToken ct = default)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        QuyTacGiaoDich.KiemTraMaCap(maChuyenBay, maHangVe);
        return sucChua.DocHangConGheAsync(maChuyenBay, maHangVe, ct);
    }

    public Task<VeDto> BanTrucTiepAsync(YeuCauGiaoDichDto yeuCau, CancellationToken ct = default)
    {
        var maNguoiDung = QuyTacGiaoDich.YeuCauQuyen(auth);
        ArgumentNullException.ThrowIfNull(yeuCau);
        QuyTacGiaoDich.KiemTraMaCap(yeuCau.MaChuyenBay, yeuCau.MaHangVe);
        var hanhKhach = QuyTacHanhKhach.KiemTraVaChuanHoa(yeuCau);

        return session.ExecuteInTransactionAsync(async token =>
        {
            var cap = await KhoaGiaoDich.KhoaCapAsync(sucChua, yeuCau.MaChuyenBay, yeuCau.MaHangVe, token);
            QuyTacGiaoDich.KiemTraCapHoatDong(cap);
            var thoiDiem = dongHo.BayGio;
            QuyTacGiaoDich.KiemTraChuaKhoiHanh(cap.ChuyenBay, thoiDiem);
            if (cap.SoGheTrong <= 0)
            {
                var goiY = await sucChua.DocHangConGheAsync(cap.ChuyenBay.MaChuyenBay, cap.HangVe.MaHangVe, token);
                throw new XungDotException(QuyTacGiaoDich.TaoThongBaoHetGhe(goiY), "BR-2.4");
            }

            var gia = QuyTacGiaoDich.TinhGiaHienTai(cap.ChuyenBay, cap.HangVe);
            var duLieu = new DuLieuChungTu(cap.ChuyenBay.MaChuyenBay, cap.HangVe.MaHangVe, hanhKhach, gia, maNguoiDung);
            var ve = await veRepository.ThemAsync(duLieu, null, thoiDiem, token);
            await nhatKy.GhiAsync(HanhDong.BanVe, $"VE {ve.MaVe}",
                giaTriMoi: NhatKyHoTro.Json(new { ve.MaChuyenBay, ve.MaHangVe, ve.GiaTien }), cancellationToken: token);

            // Việc cấp mã hoặc ghi audit có thể phải chờ khóa sau lần kiểm tra đầu tiên.
            QuyTacGiaoDich.KiemTraChuaKhoiHanh(cap.ChuyenBay, dongHo.BayGio);
            return ve;
        }, cancellationToken: ct);
    }

    public async Task<VeDto> XuatTuPhieuAsync(string maPhieuDat, CancellationToken ct = default)
    {
        var maNguoiDung = QuyTacGiaoDich.YeuCauQuyen(auth);
        QuyTacGiaoDich.KiemTraMaChungTu(maPhieuDat, HangSoChung.TienToMa.PhieuDatCho, nameof(maPhieuDat));
        var dinhVi = await phieuRepository.LayAsync(maPhieuDat, ct)
            ?? throw new KhongTimThayException("Không tìm thấy phiếu đặt chỗ.");

        return await session.ExecuteInTransactionAsync(async token =>
        {
            var (cap, phieu) = await KhoaGiaoDich.KhoaCapVaPhieuAsync(sucChua, phieuRepository, dinhVi, maPhieuDat, token);

            if (phieu.TrangThai != TrangThaiPhieuDat.DangCho)
            {
                throw new XungDotException("Phiếu đặt chỗ không còn ở trạng thái chờ xuất vé.");
            }

            QuyTacGiaoDich.KiemTraCapHoatDong(cap);
            var soNgayHuy = await thamSo.KhoaGiaTriAsync(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh, token);
            var thoiDiem = dongHo.BayGio;
            QuyTacGiaoDich.KiemTraChuaKhoiHanh(cap.ChuyenBay, thoiDiem);
            QuyTacGiaoDich.KiemTraHanXuat(cap.ChuyenBay, soNgayHuy, thoiDiem);

            // Phiếu đang chờ đã giữ một ghế. Xuất vé thay phần giữ chỗ bằng chính vé đó.
            var hanhKhach = new HanhKhachDto(phieu.HoTenHanhKhach, phieu.CMND, phieu.DienThoai);
            var duLieu = new DuLieuChungTu(phieu.MaChuyenBay, phieu.MaHangVe, hanhKhach, phieu.GiaTien, maNguoiDung);
            var ve = await veRepository.ThemAsync(duLieu, phieu.MaPhieuDat, thoiDiem, token);
            if (!await phieuRepository.ChuyenTuDangChoAsync(phieu.MaPhieuDat, TrangThaiPhieuDat.DaXuatVe, token))
            {
                throw new XungDotException("Trạng thái phiếu đã thay đổi. Vui lòng tải lại phiếu.");
            }

            await nhatKy.GhiAsync(HanhDong.XuatVeTuPhieu, $"VE {ve.MaVe}",
                giaTriCu: NhatKyHoTro.Json(new { phieu.MaPhieuDat, phieu.TrangThai }),
                giaTriMoi: NhatKyHoTro.Json(new { ve.MaPhieuDat, ve.GiaTien, TrangThai = TrangThaiPhieuDat.DaXuatVe }),
                cancellationToken: token);

            var truocCommit = dongHo.BayGio;
            QuyTacGiaoDich.KiemTraChuaKhoiHanh(cap.ChuyenBay, truocCommit);
            QuyTacGiaoDich.KiemTraHanXuat(cap.ChuyenBay, soNgayHuy, truocCommit);
            return ve;
        }, cancellationToken: ct);
    }

    public async Task<VeDto> LayVeAsync(string maVe, CancellationToken ct = default)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        QuyTacGiaoDich.KiemTraMaChungTu(maVe, HangSoChung.TienToMa.Ve, nameof(maVe));
        return await veRepository.LayAsync(maVe, ct) ?? throw new KhongTimThayException("Không tìm thấy vé.");
    }
}
