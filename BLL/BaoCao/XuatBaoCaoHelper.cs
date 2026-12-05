using AirlineBooking.Common.TienIch;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AirlineBooking.BLL.BaoCao;

internal static class XuatBaoCaoHelper
{
    static XuatBaoCaoHelper()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] XuatThangExcel(KetQuaBaoCaoThang baoCao) =>
        TaoExcel(
            $"BaoCao_Thang_{baoCao.Thang:00}_{baoCao.Nam}",
            $"BÁO CÁO DOANH THU BÁN VÉ THÁNG {baoCao.Thang:00}/{baoCao.Nam}",
            ["STT", "Mã chuyến bay", "Số vé", "Doanh thu (VNĐ)", "Tỉ lệ (%)"],
            baoCao.DanhSach.Select((x, idx) => new object[]
            {
                idx + 1,
                x.MaChuyenBay,
                x.SoVe,
                x.DoanhThu,
                x.TiLePhanTram,
            }),
            ["Tổng cộng", "", baoCao.TongSoVe, baoCao.TongDoanhThu, baoCao.TongTiLe]);

    public static byte[] XuatNamExcel(KetQuaBaoCaoNam baoCao) =>
        TaoExcel(
            $"BaoCao_Nam_{baoCao.Nam}",
            $"BÁO CÁO DOANH THU NĂM {baoCao.Nam}",
            ["STT", "Tháng", "Số chuyến bay", "Doanh thu (VNĐ)", "Tỉ lệ (%)"],
            baoCao.DanhSach.Select((x, idx) => new object[]
            {
                idx + 1,
                $"Tháng {x.Thang}",
                x.SoChuyenBay,
                x.DoanhThu,
                x.TiLePhanTram,
            }),
            ["Tổng cộng", "", baoCao.TongSoChuyenBay, baoCao.TongDoanhThu, baoCao.TongTiLe]);

    public static byte[] XuatThangPdf(KetQuaBaoCaoThang baoCao) =>
        TaoPdf(
            $"BÁO CÁO DOANH THU BÁN VÉ THÁNG {baoCao.Thang:00}/{baoCao.Nam}",
            ["STT", "Mã chuyến bay", "Số vé", "Doanh thu", "Tỉ lệ"],
            baoCao.DanhSach.Select((x, idx) => new[]
            {
                (idx + 1).ToString(),
                x.MaChuyenBay,
                x.SoVe.ToString(),
                DinhDangHelper.TienVnd(x.DoanhThu),
                DinhDangHelper.PhanTram(x.TiLePhanTram),
            }).ToList(),
            ["Tổng cộng", "", baoCao.TongSoVe.ToString(), DinhDangHelper.TienVnd(baoCao.TongDoanhThu), DinhDangHelper.PhanTram(baoCao.TongTiLe)]);

    public static byte[] XuatNamPdf(KetQuaBaoCaoNam baoCao) =>
        TaoPdf(
            $"BÁO CÁO DOANH THU NĂM {baoCao.Nam}",
            ["STT", "Tháng", "Số chuyến bay", "Doanh thu", "Tỉ lệ"],
            baoCao.DanhSach.Select((x, idx) => new[]
            {
                (idx + 1).ToString(),
                $"Tháng {x.Thang}",
                x.SoChuyenBay.ToString(),
                DinhDangHelper.TienVnd(x.DoanhThu),
                DinhDangHelper.PhanTram(x.TiLePhanTram),
            }).ToList(),
            ["Tổng cộng", "", baoCao.TongSoChuyenBay.ToString(), DinhDangHelper.TienVnd(baoCao.TongDoanhThu), DinhDangHelper.PhanTram(baoCao.TongTiLe)]);

    private static byte[] TaoExcel(
        string tenSheet,
        string tieuDe,
        string[] cotTieuDe,
        IEnumerable<object[]> cacDong,
        object[] dongTong)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(tenSheet);

        ws.Cell(1, 1).Value = tieuDe;
        ws.Range(1, 1, 1, cotTieuDe.Length).Merge().Style
            .Font.SetBold()
            .Font.SetFontSize(14)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        for (var c = 0; c < cotTieuDe.Length; c++)
        {
            var cell = ws.Cell(3, c + 1);
            cell.Value = cotTieuDe[c];
            cell.Style.Font.SetBold();
            cell.Style.Fill.SetBackgroundColor(XLColor.LightGray);
            cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        var rowIdx = 4;
        foreach (var dong in cacDong)
        {
            for (var c = 0; c < dong.Length; c++)
            {
                var cell = ws.Cell(rowIdx, c + 1);
                cell.Value = XLCellValue.FromObject(dong[c]);
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                if (c == 3)
                {
                    cell.Style.NumberFormat.Format = "#,##0";
                }
                else if (c == 4)
                {
                    cell.Style.NumberFormat.Format = "0.00";
                }
            }

            rowIdx++;
        }

        for (var c = 0; c < dongTong.Length; c++)
        {
            var cell = ws.Cell(rowIdx, c + 1);
            cell.Value = XLCellValue.FromObject(dongTong[c]);
            cell.Style.Font.SetBold();
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            if (c == 3)
            {
                cell.Style.NumberFormat.Format = "#,##0";
            }
            else if (c == 4)
            {
                cell.Style.NumberFormat.Format = "0.00";
            }
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static byte[] TaoPdf(
        string tieuDe,
        string[] cotTieuDe,
        IReadOnlyList<string[]> cacDong,
        string[] dongTong)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().PaddingBottom(12).Text(tieuDe).Bold().FontSize(15).AlignCenter();

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.ConstantColumn(40);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(1);
                        columns.RelativeColumn(2);
                        columns.RelativeColumn(1);
                    });

                    table.Header(header =>
                    {
                        foreach (var cot in cotTieuDe)
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Border(1).Padding(5)
                                .Text(cot).Bold().AlignCenter();
                        }
                    });

                    foreach (var dong in cacDong)
                    {
                        for (var c = 0; c < dong.Length; c++)
                        {
                            var o = table.Cell().Border(1).Padding(5);
                            if (c >= 2)
                            {
                                o.AlignRight().Text(dong[c]);
                            }
                            else
                            {
                                o.Text(dong[c]);
                            }
                        }
                    }

                    for (var c = 0; c < dongTong.Length; c++)
                    {
                        var o = table.Cell().Background(Colors.Grey.Lighten4).Border(1).Padding(5);
                        if (c >= 2)
                        {
                            o.AlignRight().Text(dongTong[c]).Bold();
                        }
                        else
                        {
                            o.Text(dongTong[c]).Bold();
                        }
                    }
                });

                page.Footer().AlignRight().Text(x =>
                {
                    x.Span("Trang ");
                    x.CurrentPageNumber();
                    x.Span(" / ");
                    x.TotalPages();
                });
            });
        }).GeneratePdf();
    }
}
