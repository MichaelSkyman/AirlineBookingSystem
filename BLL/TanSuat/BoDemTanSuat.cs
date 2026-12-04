namespace AirlineBooking.BLL.TanSuat;

/// <summary>Cửa sổ trượt 60 giây trong bộ nhớ (một tiến trình). Lượt bị từ chối không cộng vào cửa sổ.</summary>
public sealed class BoDemTanSuat(TimeProvider thoiGian)
{
    public static readonly TimeSpan CuaSo = TimeSpan.FromSeconds(60);
    private const int NguongDonDep = 5_000;

    private readonly Dictionary<string, Queue<DateTimeOffset>> _bang = new(StringComparer.Ordinal);
    private readonly object _khoa = new();

    public bool ThuGhi(string khoa, int nguong)
    {
        lock (_khoa)
        {
            var bayGio = thoiGian.GetUtcNow();
            var moc = bayGio - CuaSo;
            if (_bang.Count >= NguongDonDep)
            {
                foreach (var (k, q) in _bang)
                {
                    BoCu(q, moc);
                    if (q.Count == 0)
                    {
                        _bang.Remove(k);
                    }
                }
            }

            if (!_bang.TryGetValue(khoa, out var hangDoi))
            {
                _bang[khoa] = hangDoi = new Queue<DateTimeOffset>();
            }

            BoCu(hangDoi, moc);
            if (hangDoi.Count >= nguong)
            {
                return false;
            }

            hangDoi.Enqueue(bayGio);
            return true;
        }
    }

    private static void BoCu(Queue<DateTimeOffset> hangDoi, DateTimeOffset moc)
    {
        while (hangDoi.TryPeek(out var dau) && dau <= moc)
        {
            hangDoi.Dequeue();
        }
    }
}
