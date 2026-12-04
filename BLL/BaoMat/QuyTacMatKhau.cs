using System.Text;
using AirlineBooking.Common.Loi;

namespace AirlineBooking.BLL.BaoMat;

public static class QuyTacMatKhau
{
    public const int DoDaiToiThieu = 8;

    /// <summary>bcrypt bỏ qua mọi byte sau byte thứ 72.</summary>
    public const int SoByteToiDa = 72;

    public static bool QuaDai(string matKhau) => Encoding.UTF8.GetByteCount(matKhau) > SoByteToiDa;

    /// <summary>SE-1: tối thiểu 8 ký tự, có chữ hoa, chữ thường và chữ số.</summary>
    public static void KiemTra(string? matKhau, string tenTruong = "MatKhau")
    {
        if (matKhau is null || matKhau.Length < DoDaiToiThieu
            || !matKhau.Any(char.IsUpper) || !matKhau.Any(char.IsLower) || !matKhau.Any(char.IsDigit))
        {
            throw new DuLieuKhongHopLeException(
                "Mật khẩu tối thiểu 8 ký tự, gồm chữ hoa, chữ thường và chữ số.", "SE-1", tenTruong);
        }

        if (QuaDai(matKhau))
        {
            throw new DuLieuKhongHopLeException("Mật khẩu quá dài (tối đa 72 byte).", "SE-1", tenTruong);
        }
    }
}
