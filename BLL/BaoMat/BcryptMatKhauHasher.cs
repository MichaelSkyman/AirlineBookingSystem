namespace AirlineBooking.BLL.BaoMat;

public sealed class BcryptMatKhauHasher : IMatKhauHasher
{
    /// <summary>Số vòng thống nhất cho cả seed dữ liệu lẫn ứng dụng.</summary>
    public const int WorkFactor = 11;

    public string Bam(string matKhau)
    {
        ArgumentException.ThrowIfNullOrEmpty(matKhau);
        return BCrypt.Net.BCrypt.HashPassword(matKhau, WorkFactor);
    }

    public bool KiemTra(string matKhau, string matKhauBam)
    {
        if (string.IsNullOrEmpty(matKhau) || string.IsNullOrEmpty(matKhauBam))
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(matKhau, matKhauBam);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }
}
