using System.Xml.Linq;

namespace AirlineBooking.Tests.KienTruc;

/// <summary>Giữ đúng Package Diagram: Web → BLL → DAL, các tầng → Common, Tests → BLL.</summary>
public class PhuThuocGoiTests
{
    private static readonly string Goc = TimGoc();

    private static string TimGoc()
    {
        var thuMuc = new DirectoryInfo(AppContext.BaseDirectory);
        while (thuMuc is not null && !File.Exists(Path.Combine(thuMuc.FullName, "AirlineBookingSystem.sln")))
        {
            thuMuc = thuMuc.Parent;
        }

        return thuMuc?.FullName ?? throw new DirectoryNotFoundException("Không tìm thấy thư mục chứa solution.");
    }

    [Theory]
    [InlineData("Common", "")]
    [InlineData("DAL", "Common")]
    [InlineData("BLL", "Common,DAL")]
    [InlineData("Web", "BLL,Common")]
    [InlineData("Tests", "BLL")]
    public void ThamChieuProject_DungSoDo(string tang, string duocPhep)
    {
        var csproj = Path.Combine(Goc, tang, $"AirlineBooking.{tang}.csproj");

        var thamChieu = XDocument.Load(csproj)
            .Descendants("ProjectReference")
            .Select(e => e.Attribute("Include")!.Value.Replace('\\', '/').Split('/')[^2])
            .Order(StringComparer.Ordinal);

        Assert.Equal(duocPhep.Split(',', StringSplitOptions.RemoveEmptyEntries).Order(StringComparer.Ordinal),
            thamChieu);
    }

    [Fact]
    public void Web_ChiProgramCsDuocDungDal()
    {
        var web = Path.Combine(Goc, "Web");
        var viPham = Directory.EnumerateFiles(web, "*.cs*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".cs") || f.EndsWith(".cshtml"))
            .Select(f => (Duong: Path.GetRelativePath(web, f).Replace('\\', '/'), File: f))
            .Where(x => !x.Duong.StartsWith("bin/") && !x.Duong.StartsWith("obj/") && x.Duong != "Program.cs")
            .Where(x => File.ReadAllText(x.File).Contains("AirlineBooking.DAL"))
            .Select(x => x.Duong)
            .ToList();

        Assert.Empty(viPham);
    }
}
