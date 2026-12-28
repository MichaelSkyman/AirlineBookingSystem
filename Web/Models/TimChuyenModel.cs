using AirlineBooking.BLL.GiaoDich;

namespace AirlineBooking.Web.Models;

// Chỉ bind query GET. Không dùng model này để tạo yêu cầu ghi.
public sealed class BoLocGiaoDich
{
    public string? Di { get; set; }
    public string? Den { get; set; }
    public DateOnly? Ngay { get; set; }
    public string? MaChuyenTim { get; set; }
    public int Trang { get; set; } = 1;
    public string? ThaoTac { get; set; }
    public string? MaChuyenBay { get; set; }
    public string? MaHangVe { get; set; }
}

public sealed class TimChuyenModel(BoLocGiaoDich loc)
{
    public BoLocGiaoDich Loc { get; } = loc;
    public KetQuaTimChuyen? KetQua { get; set; }
    public ChonHang? Chon { get; set; }
    public int SoKhachCan { get; set; } = 1;
    public IReadOnlyList<AirlineBooking.Common.DTOs.YeuCauGiaoDichDto> KhachPhucHoi { get; set; } = [];
    public bool DatTruoc { get; set; }
    public bool CanDoiSoatThanhToan { get; set; }
    public bool ChiDoc => Loc.ThaoTac == "tat-ca";
}
