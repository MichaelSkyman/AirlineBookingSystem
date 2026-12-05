using AirlineBooking.Common.DTOs;
using AirlineBooking.Common.Loi;

namespace AirlineBooking.BLL.GiaoDich;

public static class QuyTacHanhKhach
{
    public static HanhKhachDto KiemTraVaChuanHoa(YeuCauGiaoDichDto yeuCau)
    {
        var hoTen = yeuCau.HoTenHanhKhach?.Trim();
        if (hoTen is null || hoTen.Length is 0 or > 100)
        {
            throw new DuLieuKhongHopLeException("Họ tên hành khách phải có từ 1 đến 100 ký tự.",
                tenTruong: nameof(yeuCau.HoTenHanhKhach));
        }

        var cmnd = yeuCau.CMND;
        if (cmnd is null || cmnd.Length is not (9 or 12) || !cmnd.All(char.IsAsciiDigit))
        {
            throw new DuLieuKhongHopLeException("CMND/CCCD phải gồm 9 hoặc 12 chữ số.",
                tenTruong: nameof(yeuCau.CMND));
        }

        var dienThoai = yeuCau.DienThoai;
        if (dienThoai is null || dienThoai.Length != 10 || dienThoai[0] != '0' || !dienThoai.All(char.IsAsciiDigit))
        {
            throw new DuLieuKhongHopLeException("Điện thoại phải gồm 10 chữ số, bắt đầu bằng 0.",
                tenTruong: nameof(yeuCau.DienThoai));
        }

        return new HanhKhachDto(hoTen, cmnd, dienThoai);
    }
}
