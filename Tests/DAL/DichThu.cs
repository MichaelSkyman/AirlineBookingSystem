using Microsoft.Data.SqlClient;

namespace AirlineBooking.Tests.DAL;

// Chuỗi đầu vào chỉ là yêu cầu cấp DB mới. Không mở trực tiếp catalog do người gọi truyền.
internal static class DichThu
{
    public static SqlConnectionStringBuilder KiemTra(string input, string? run, string? server)
    {
        var cs = new SqlConnectionStringBuilder(input);
        if (!Guid.TryParseExact(run, "N", out _) || cs.InitialCatalog != "TV4Run_" + run
            || !string.IsNullOrEmpty(cs.AttachDBFilename) || !string.IsNullOrEmpty(cs.FailoverPartner)
            || string.IsNullOrWhiteSpace(server) || cs.DataSource != server
            || server is not (@"lpc:.\SQLEXPRESS" or "localhost,1433"))
            throw new InvalidOperationException("Chỉ chạy với cấu hình cấp database kiểm thử riêng.");
        cs.Pooling = false;
        cs.ConnectRetryCount = 0;
        cs.InitialCatalog = "master";
        return cs;
    }
}

public class DichThuTests
{
    [Theory]
    [InlineData("")]
    [InlineData("master")]
    [InlineData("model")]
    [InlineData("msdb")]
    [InlineData("tempdb")]
    [InlineData("AirlineBooking")]
    [InlineData("TV4Run_00000000000000000000000000000000")]
    public void ChanTruocKhiMo(string db)
    {
        var run = Guid.NewGuid().ToString("N");
        const string local = "localhost,1433";
        Assert.Throws<InvalidOperationException>(() => DichThu.KiemTra($"Server={local};Database={db}",run,local));
        Assert.Throws<InvalidOperationException>(() => DichThu.KiemTra($"Server=other;Database=TV4Run_{run}",run,local));
        Assert.Equal("master", DichThu.KiemTra($"Server={local};Database=TV4Run_{run}",run,local).InitialCatalog);
    }
}
