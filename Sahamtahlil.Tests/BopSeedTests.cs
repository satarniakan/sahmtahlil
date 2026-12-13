using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Tests;

public class BopSeedTests
{
    // مقادیر منتشرشدهٔ فایل «حساب-جاری-تجارت-سرمایه» (ستون‌های تراز تجاری و تراز حساب جاری)
    // تا مشتقاتِ محاسبه‌شده از اقلام پایه دقیقاً با خروجی فایل یکی درآید
    private static readonly Dictionary<int, (decimal TradeBalance, decimal CurrentAccountBalance)> Published = new()
    {
        [1380] = (5019.37m, 1359.71m),
        [1381] = (5533.25m, 1468.18m),
        [1382] = (3850.30m, -1420.09m),
        [1383] = (5072.77m, -933.16m),
        [1384] = (21143.30m, 14895.46m),
        [1385] = (26203.67m, 20103.21m),
        [1386] = (39427.16m, 31952.10m),
        [1387] = (31113.87m, 22475.29m),
        [1388] = (19079.51m, 9375.68m),
        [1389] = (37330.09m, 27360.87m),
        [1390] = (67778.74m, 58068.32m),
        [1391] = (28562.73m, 22609.34m),
        [1392] = (29326.34m, 24301.39m),
        [1393] = (18060.51m, 13252.89m),
        [1394] = (5354.28m, 810.16m),
        [1395] = (18497.44m, 12680.13m),
        [1396] = (22193.16m, 14204.22m),
        [1397] = (30803.67m, 25400.39m),
        [1398] = (1884.97m, -2604.47m),
        [1399] = (-590.52m, -4649.25m),
        [1400] = (15844.18m, 9990.14m),
        [1401] = (22246.74m, 14502.33m),
        [1402] = (21493.60m, 13749.19m),
        [1403] = (16752.25m, 9007.84m)
    };

    // سید باید دقیقاً سال‌های ۱۳۸۰ تا ۱۴۰۳ را پوشش دهد
    [Fact]
    public void Seed_Covers1380To1403()
    {
        Assert.Equal(24, BopSeedData.Rows.Count);
        Assert.Equal(Enumerable.Range(1380, 24), BopSeedData.Rows.Select(r => r.Year));
    }

    [Fact]
    public void DerivedBalances_MatchPublishedFileValues()
    {
        foreach (var row in BopSeedData.Rows)
        {
            var view = new BopYearView(row);
            var expected = Published[row.Year];
            Assert.Equal(expected.TradeBalance, Math.Round(view.TradeBalance, 2, MidpointRounding.AwayFromZero));
            Assert.Equal(expected.CurrentAccountBalance, Math.Round(view.CurrentAccountBalance, 2, MidpointRounding.AwayFromZero));
        }
    }

    // نفت و گاز + غیرنفتی باید با صادرات کالا برابر باشد (اختلاف رُند تا ۰٫۰۲ مجاز است)
    [Fact]
    public void OilPlusNonOil_MatchesGoodsExportsWithinRounding()
    {
        foreach (var row in BopSeedData.Rows)
        {
            var diff = Math.Abs(row.OilGasExports + row.NonOilExports - row.GoodsExports);
            Assert.True(diff <= 0.02m, $"سال {row.Year}: اختلاف {diff}");
        }
    }
}
