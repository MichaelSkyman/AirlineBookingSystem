namespace AirlineBooking.Web.Models;

// Dùng riêng khi hiển thị chứng từ đã lưu; không nhận từ request.
public sealed record KetQuaTaiQuayModel(
    IReadOnlyList<string> MaChungTu,
    string DangXem,
    decimal GiaChungTu,
    bool DatTruoc,
    bool HoanTat);
