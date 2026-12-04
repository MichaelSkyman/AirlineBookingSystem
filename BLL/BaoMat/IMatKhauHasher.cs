namespace AirlineBooking.BLL.BaoMat;

/// <summary>Băm và kiểm tra mật khẩu (SE-2).</summary>
public interface IMatKhauHasher
{
    string Bam(string matKhau);

    bool KiemTra(string matKhau, string matKhauBam);
}
