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

public sealed class DatVeService(
    IDbSession session,
    ISucChuaRepository sucChua,
    IPhieuDatChoRepository phieuRepository,
    IThamSoRepository thamSo,
    IAuthContext auth,
    IDongHo dongHo,
    INhatKyService nhatKy) : IDatVeService
{
    public async Task<PhieuDatChoDto> TaoPhieuAsync(YeuCauGiaoDichDto yeuCau, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(yeuCau);
        return (await GhiAsync([yeuCau], yeuCau.MaChuyenBay, yeuCau.MaHangVe, null, null, ct))[0];
    }

    public Task<IReadOnlyList<PhieuDatChoDto>> DatNhomAsync(NhomTaiQuay nhom, CancellationToken ct = default)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        if (nhom.ThanhToan != null) throw new DuLieuKhongHopLeException("Đặt trước không thu tiền.");
        return GhiAsync(nhom.Khach, nhom.BaoGia.MaChuyenBay, nhom.BaoGia.MaHangVe, nhom.BaoGia, nhom.HanXuat, ct);
    }

    private Task<IReadOnlyList<PhieuDatChoDto>> GhiAsync(IReadOnlyList<YeuCauGiaoDichDto> ds, string chuyen, string hang,
        ChuyenHangGiaoDichDto? daXem, DateTime? hanXuat, CancellationToken ct)
    {
        var maNguoiDung = QuyTacGiaoDich.YeuCauQuyen(auth);
        var khach = NhomTaiQuay.KiemTra(ds, chuyen, hang);

        return session.ExecuteInTransactionAsync<IReadOnlyList<PhieuDatChoDto>>(async token =>
        {
            var cap = await KhoaGiaoDich.KhoaCapAsync(sucChua, chuyen, hang, token);
            QuyTacGiaoDich.KiemTraCapHoatDong(cap);
            // Giữ cả hai tham số tới commit để lần kiểm tra cuối dùng cùng cấu hình.
            var soNgayDat = await thamSo.KhoaGiaTriAsync(TenThamSo.SoNgayDatVeTruocToiThieu, token);
            var soNgayHuy = await thamSo.KhoaGiaTriAsync(TenThamSo.SoNgayHuyPhieuTruocKhoiHanh, token);
            var thoiDiem = dongHo.BayGio;
            QuyTacGiaoDich.KiemTraChuaKhoiHanh(cap.ChuyenBay, thoiDiem);
            QuyTacGiaoDich.KiemTraHanDat(cap.ChuyenBay, soNgayDat, soNgayHuy, thoiDiem);
            QuyTacGiaoDich.KiemTraConGhe(cap, "BR-3.2");

            var gia = QuyTacGiaoDich.TinhGiaHienTai(cap.ChuyenBay, cap.HangVe);
            NhomTaiQuay.DoiChieu(cap, khach.Length, gia, daXem);
            if (hanXuat.HasValue && hanXuat != cap.ChuyenBay.NgayGioKhoiHanh.Date.AddDays(-soNgayHuy!.Value))
                throw new XungDotException("Hạn giữ chỗ đã thay đổi. Vui lòng chọn lại chuyến.");
            var ketQua = new List<PhieuDatChoDto>(khach.Length);
            foreach (var hanhKhach in khach)
            {
                var duLieu = new DuLieuChungTu(cap.ChuyenBay.MaChuyenBay, cap.HangVe.MaHangVe, hanhKhach, gia, maNguoiDung);
                var phieu = await phieuRepository.ThemAsync(duLieu, thoiDiem, token);
                await nhatKy.GhiAsync(HanhDong.DatVe, $"PHIEUDATCHO {phieu.MaPhieuDat}",
                    giaTriMoi: NhatKyHoTro.Json(new { phieu.MaChuyenBay, phieu.MaHangVe, phieu.GiaTien, phieu.TrangThai }),
                    cancellationToken: token);
                ketQua.Add(phieu);
            }

            var truocCommit = dongHo.BayGio;
            QuyTacGiaoDich.KiemTraChuaKhoiHanh(cap.ChuyenBay, truocCommit);
            QuyTacGiaoDich.KiemTraHanDat(cap.ChuyenBay, soNgayDat, soNgayHuy, truocCommit);
            return ketQua;
        }, cancellationToken: ct);
    }

    public async Task HuyPhieuAsync(string maPhieuDat, CancellationToken ct = default)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        var dinhVi = await DocPhieuAsync(maPhieuDat, ct);

        await session.ExecuteInTransactionAsync(async token =>
        {
            var (_, phieu) = await KhoaGiaoDich.KhoaCapVaPhieuAsync(sucChua, phieuRepository, dinhVi, maPhieuDat, token);
            if (phieu.TrangThai != TrangThaiPhieuDat.DangCho
                || !await phieuRepository.ChuyenTuDangChoAsync(phieu.MaPhieuDat, TrangThaiPhieuDat.DaHuy, token))
            {
                throw new XungDotException("Phiếu không còn ở trạng thái chờ. Vui lòng tải lại phiếu.");
            }

            await nhatKy.GhiAsync(HanhDong.HuyPhieu, $"PHIEUDATCHO {phieu.MaPhieuDat}",
                giaTriCu: NhatKyHoTro.Json(new { phieu.TrangThai }),
                giaTriMoi: NhatKyHoTro.Json(new { TrangThai = TrangThaiPhieuDat.DaHuy }), cancellationToken: token);
        }, cancellationToken: ct);
    }

    public Task<PhieuDatChoDto> LayPhieuAsync(string maPhieuDat, CancellationToken ct = default)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        return DocPhieuAsync(maPhieuDat, ct);
    }

    public Task<IReadOnlyList<PhieuDatChoDto>> TimTheoHanhKhachAsync(
        string? cmnd, string? dienThoai, CancellationToken ct = default)
    {
        QuyTacGiaoDich.YeuCauQuyen(auth);
        cmnd = string.IsNullOrWhiteSpace(cmnd) ? null : cmnd.Trim();
        dienThoai = string.IsNullOrWhiteSpace(dienThoai) ? null : dienThoai.Trim();
        if (cmnd is null && dienThoai is null)
        {
            throw new DuLieuKhongHopLeException("Nhập CMND/CCCD hoặc số điện thoại.");
        }
        if (cmnd is not null && !QuyTacHanhKhach.CmndHopLe(cmnd))
        {
            throw new DuLieuKhongHopLeException("CMND/CCCD phải gồm 9 hoặc 12 chữ số.", tenTruong: nameof(cmnd));
        }
        if (dienThoai is not null && !QuyTacHanhKhach.DienThoaiHopLe(dienThoai))
        {
            throw new DuLieuKhongHopLeException("Điện thoại phải gồm 10 chữ số, bắt đầu bằng 0.", tenTruong: nameof(dienThoai));
        }
        return phieuRepository.TimTheoHanhKhachAsync(cmnd, dienThoai, ct);
    }

    private async Task<PhieuDatChoDto> DocPhieuAsync(string maPhieuDat, CancellationToken ct)
    {
        QuyTacGiaoDich.KiemTraMaChungTu(maPhieuDat, HangSoChung.TienToMa.PhieuDatCho, nameof(maPhieuDat));
        return await phieuRepository.LayAsync(maPhieuDat, ct) ?? throw new KhongTimThayException("Không tìm thấy phiếu đặt chỗ.");
    }
}
