using AirlineBooking.BLL.HeThong;
using AirlineBooking.Common.BaoMat;
using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.HeThong;
using AirlineBooking.Common.Loi;
using AirlineBooking.DAL.HeThong;

namespace AirlineBooking.BLL.KhaiThacBay;

internal static class QuyTacChuyenBay
{
    private const decimal GiaTriToiDaDecimal18 = 999_999_999_999_999_999m;

    internal static void YeuCauQuyen(IAuthContext auth)
    {
        if (!auth.DaDangNhap || auth.MaNguoiDung is null || !PhanQuyen.DuocPhep(auth.VaiTro, PhanQuyen.NhanLichBay))
        {
            throw new KhongDuQuyenException(maQuyDinh: "SE-3");
        }
    }

    internal static string ChuanMa(string? ma) => (ma ?? "").Trim().ToUpperInvariant();

    internal static string KiemTraMaChuyenBay(string? maChuyenBay)
    {
        var ma = ChuanMa(maChuyenBay);
        if (!LaMaHopLe(ma, 3, 10))
        {
            throw new DuLieuKhongHopLeException(
                "Mã chuyến bay phải gồm 3–10 ký tự chữ in hoa hoặc số (A–Z, 0–9).",
                "BR-1.1",
                nameof(YeuCauLuuChuyenBayDto.MaChuyenBay));
        }

        return ma;
    }

    internal static bool LaMaHopLe(string ma, int toiThieu, int toiDa) =>
        ma.Length >= toiThieu && ma.Length <= toiDa && ma.All(char.IsAsciiLetterOrDigit)
        && ma.All(c => char.IsAsciiDigit(c) || char.IsAsciiLetterUpper(c));

    internal static async Task<QuyDinhKhaiThacBayDto> DocQuyDinhAsync(
        IThamSoRepository thamSo, bool khoaDoc, CancellationToken ct)
    {
        Task<int?> Doc(string ten) => khoaDoc ? thamSo.KhoaGiaTriAsync(ten, ct) : thamSo.LayGiaTriAsync(ten, ct);

        var soSanBayToiDa = await Doc(TenThamSo.SoSanBayToiDa);
        var thoiGianBayToiThieu = await Doc(TenThamSo.ThoiGianBayToiThieu);
        var soTrungGianToiDa = await Doc(TenThamSo.SoSanBayTrungGianToiDa);
        var thoiGianDungToiThieu = await Doc(TenThamSo.ThoiGianDungToiThieu);
        var thoiGianDungToiDa = await Doc(TenThamSo.ThoiGianDungToiDa);

        if (soSanBayToiDa is not >= 2
            || thoiGianBayToiThieu is not >= 1
            || soTrungGianToiDa is not >= 0
            || thoiGianDungToiThieu is not >= 1
            || thoiGianDungToiDa is null
            || thoiGianDungToiDa.Value < thoiGianDungToiThieu.Value)
        {
            throw new InvalidOperationException("Tham số QĐ1 trong bảng THAMSO bị thiếu hoặc không hợp lệ.");
        }

        return new QuyDinhKhaiThacBayDto(
            soSanBayToiDa.Value,
            thoiGianBayToiThieu.Value,
            soTrungGianToiDa.Value,
            thoiGianDungToiThieu.Value,
            thoiGianDungToiDa.Value);
    }

    internal static (
        ChuyenBayDto ChuyenBay,
        IReadOnlyList<ChiTietHangVeChuyenBayDto> HangVe,
        IReadOnlyList<ChiTietSanBayTrungGianDto> TrungGian)
        KiemTraVaChuanHoa(
            string maChuyenBay,
            YeuCauLuuChuyenBayDto yeuCau,
            IReadOnlyList<SanBayDto> sanBayHoatDong,
            IReadOnlyList<HangVeDto> hangVeHoatDong,
            QuyDinhKhaiThacBayDto quyDinh,
            DateTime bayGioUtc7)
    {
        if (sanBayHoatDong.Count < 2)
        {
            throw new DuLieuKhongHopLeException(
                "Cần ít nhất 2 sân bay đang hoạt động để lập lịch chuyến bay.", "BR-1.2");
        }

        if (sanBayHoatDong.Count > quyDinh.SoSanBayToiDa)
        {
            throw new DuLieuKhongHopLeException(
                $"Số sân bay đang hoạt động ({sanBayHoatDong.Count}) vượt quá quy định tối đa ({quyDinh.SoSanBayToiDa}).",
                "BR-1.2");
        }

        if (hangVeHoatDong.Count < 1)
        {
            throw new DuLieuKhongHopLeException(
                "Cần ít nhất 1 hạng vé đang hoạt động để lập lịch chuyến bay.", "BR-1.2");
        }

        var tapSanBay = sanBayHoatDong.Select(s => s.MaSanBay).ToHashSet(StringComparer.Ordinal);
        var tapHangVe = hangVeHoatDong.Select(h => h.MaHangVe).ToHashSet(StringComparer.Ordinal);

        var maDi = ChuanMa(yeuCau.MaSanBayDi);
        if (!tapSanBay.Contains(maDi))
        {
            throw new DuLieuKhongHopLeException(
                "Sân bay đi không tồn tại hoặc đã ngừng hoạt động.", "BR-1.2", nameof(YeuCauLuuChuyenBayDto.MaSanBayDi));
        }

        var maDen = ChuanMa(yeuCau.MaSanBayDen);
        if (!tapSanBay.Contains(maDen))
        {
            throw new DuLieuKhongHopLeException(
                "Sân bay đến không tồn tại hoặc đã ngừng hoạt động.", "BR-1.2", nameof(YeuCauLuuChuyenBayDto.MaSanBayDen));
        }

        if (maDi == maDen)
        {
            throw new DuLieuKhongHopLeException(
                "Sân bay đi và sân bay đến phải khác nhau.", "BR-1.3", nameof(YeuCauLuuChuyenBayDto.MaSanBayDen));
        }

        // Chuẩn hóa về giây (khớp DATETIME2(0)) trước khi kiểm tra tương lai.
        var ngayKhoiHanh = new DateTime(
            yeuCau.NgayGioKhoiHanh.Year,
            yeuCau.NgayGioKhoiHanh.Month,
            yeuCau.NgayGioKhoiHanh.Day,
            yeuCau.NgayGioKhoiHanh.Hour,
            yeuCau.NgayGioKhoiHanh.Minute,
            yeuCau.NgayGioKhoiHanh.Second,
            DateTimeKind.Unspecified);

        if (ngayKhoiHanh <= bayGioUtc7)
        {
            throw new DuLieuKhongHopLeException(
                "Ngày giờ khởi hành phải sau thời điểm hiện tại.", "BR-1.6", nameof(YeuCauLuuChuyenBayDto.NgayGioKhoiHanh));
        }

        if (yeuCau.ThoiGianBay < quyDinh.ThoiGianBayToiThieu)
        {
            throw new DuLieuKhongHopLeException(
                $"Thời gian bay phải tối thiểu {quyDinh.ThoiGianBayToiThieu} phút.",
                "BR-1.4",
                nameof(YeuCauLuuChuyenBayDto.ThoiGianBay));
        }

        if (yeuCau.DonGia <= 0 || decimal.Truncate(yeuCau.DonGia) != yeuCau.DonGia || yeuCau.DonGia > GiaTriToiDaDecimal18)
        {
            throw new DuLieuKhongHopLeException(
                "Giá vé (đơn giá) phải là số nguyên dương.", "BR-1.6", nameof(YeuCauLuuChuyenBayDto.DonGia));
        }

        var dsHangVe = new List<ChiTietHangVeChuyenBayDto>();
        var hangVeDaNhap = new HashSet<string>(StringComparer.Ordinal);
        long tongSoGhe = 0;

        foreach (var muc in yeuCau.HangVe ?? [])
        {
            var maHv = ChuanMa(muc.MaHangVe);
            if (!tapHangVe.Contains(maHv))
            {
                throw new DuLieuKhongHopLeException(
                    $"Hạng vé '{maHv}' không tồn tại hoặc đã ngừng hoạt động.",
                    "BR-1.2",
                    nameof(YeuCauLuuChuyenBayDto.HangVe));
            }

            if (!hangVeDaNhap.Add(maHv))
            {
                throw new DuLieuKhongHopLeException(
                    $"Hạng vé '{maHv}' bị trùng trong biểu mẫu.", "BR-1.6", nameof(YeuCauLuuChuyenBayDto.HangVe));
            }

            if (muc.SoGhe < 0)
            {
                throw new DuLieuKhongHopLeException(
                    "Số ghế mỗi hạng phải lớn hơn hoặc bằng 0.", "BR-1.6", nameof(YeuCauLuuChuyenBayDto.HangVe));
            }

            tongSoGhe += muc.SoGhe;
            if (muc.SoGhe > 0)
            {
                dsHangVe.Add(new ChiTietHangVeChuyenBayDto(maChuyenBay, maHv, muc.SoGhe));
            }
        }

        if (tongSoGhe <= 0 || dsHangVe.Count == 0)
        {
            throw new DuLieuKhongHopLeException(
                "Tổng số ghế của chuyến bay phải lớn hơn 0.", "BR-1.6", nameof(YeuCauLuuChuyenBayDto.HangVe));
        }

        var trungGianYeuCau = yeuCau.SanBayTrungGian ?? [];
        if (trungGianYeuCau.Count > quyDinh.SoSanBayTrungGianToiDa)
        {
            throw new DuLieuKhongHopLeException(
                $"Số sân bay trung gian tối đa là {quyDinh.SoSanBayTrungGianToiDa}.",
                "BR-1.5",
                nameof(YeuCauLuuChuyenBayDto.SanBayTrungGian));
        }

        var dsTrungGian = new List<ChiTietSanBayTrungGianDto>(trungGianYeuCau.Count);
        var trungGianDaChon = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < trungGianYeuCau.Count; i++)
        {
            var tg = trungGianYeuCau[i];
            var maSb = ChuanMa(tg.MaSanBay);
            if (!tapSanBay.Contains(maSb))
            {
                throw new DuLieuKhongHopLeException(
                    $"Sân bay trung gian dòng {i + 1} không tồn tại hoặc đã ngừng hoạt động.",
                    "BR-1.2",
                    nameof(YeuCauLuuChuyenBayDto.SanBayTrungGian));
            }

            if (maSb == maDi || maSb == maDen)
            {
                throw new DuLieuKhongHopLeException(
                    "Sân bay trung gian phải khác sân bay đi và sân bay đến.",
                    "BR-1.3",
                    nameof(YeuCauLuuChuyenBayDto.SanBayTrungGian));
            }

            if (!trungGianDaChon.Add(maSb))
            {
                throw new DuLieuKhongHopLeException(
                    "Các sân bay trung gian không được trùng nhau.",
                    "BR-1.3",
                    nameof(YeuCauLuuChuyenBayDto.SanBayTrungGian));
            }

            if (tg.ThoiGianDung < quyDinh.ThoiGianDungToiThieu || tg.ThoiGianDung > quyDinh.ThoiGianDungToiDa)
            {
                throw new DuLieuKhongHopLeException(
                    $"Thời gian dừng tại mỗi sân bay trung gian phải từ {quyDinh.ThoiGianDungToiThieu} đến {quyDinh.ThoiGianDungToiDa} phút.",
                    "BR-1.5",
                    nameof(YeuCauLuuChuyenBayDto.SanBayTrungGian));
            }

            var ghiChu = string.IsNullOrWhiteSpace(tg.GhiChu) ? null : tg.GhiChu.Trim();
            if (ghiChu is { Length: > 255 })
            {
                throw new DuLieuKhongHopLeException(
                    "Ghi chú sân bay trung gian tối đa 255 ký tự.",
                    "BR-1.5",
                    nameof(YeuCauLuuChuyenBayDto.SanBayTrungGian));
            }

            dsTrungGian.Add(new ChiTietSanBayTrungGianDto(maChuyenBay, maSb, (byte)(i + 1), tg.ThoiGianDung, ghiChu));
        }

        var chuyenBay = new ChuyenBayDto(
            maChuyenBay, maDi, maDen, ngayKhoiHanh, yeuCau.ThoiGianBay, yeuCau.DonGia, DaXoa: false);
        return (chuyenBay, dsHangVe, dsTrungGian);
    }
}
