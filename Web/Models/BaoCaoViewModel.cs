using AirlineBooking.BLL.BaoCao;
using AirlineBooking.Common.Enums;

namespace AirlineBooking.Web.Models;

public sealed class BaoCaoViewModel
{
    public LoaiBaoCao Loai { get; set; } = LoaiBaoCao.TheoThang;

    public int Thang { get; set; }

    public int Nam { get; set; }

    public KetQuaBaoCaoThang? BaoCaoThang { get; set; }

    public KetQuaBaoCaoNam? BaoCaoNam { get; set; }
}
