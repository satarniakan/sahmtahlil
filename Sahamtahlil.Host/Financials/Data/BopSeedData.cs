using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Data;

/// <summary>
/// داده‌های اولیهٔ تراز پرداخت کشور (سال‌های ۱۳۸۰ تا ۱۴۰۳) از فایل «حساب-جاری-تجارت-سرمایه».
/// migration درج اولیه و تست‌های صحت، هر دو از همین یک جا می‌خوانند.
/// </summary>
public static class BopSeedData
{
    public static readonly IReadOnlyList<BopYear> Rows =
    [
        new() { Id = 1, Year = 1380, GoodsExports = 23988.46m, GoodsImports = 18969.09m, ServicesExports = 4224.910652m, ServicesImports = 7884.566533m, OilGasExports = 19338.64m, NonOilExports = 4649.82m, NetCapitalInflow = -1240.6m },
        new() { Id = 2, Year = 1381, GoodsExports = 28109.6m, GoodsImports = 22576.35m, ServicesExports = 4791.138311m, ServicesImports = 8856.206815m, OilGasExports = 22965.6m, NonOilExports = 5144m, NetCapitalInflow = -1984m },
        new() { Id = 3, Year = 1382, GoodsExports = 33991.66m, GoodsImports = 30141.36m, ServicesExports = 5276.013841m, ServicesImports = 10546.4028m, OilGasExports = 27355.02m, NonOilExports = 6636.65m, NetCapitalInflow = 1634.1m },
        new() { Id = 4, Year = 1383, GoodsExports = 43834.6m, GoodsImports = 38761.83m, ServicesExports = 5692.446521m, ServicesImports = 11698.38001m, OilGasExports = 36314.74m, NonOilExports = 7519.86m, NetCapitalInflow = 4790.7m },
        new() { Id = 5, Year = 1384, GoodsExports = 64524.79m, GoodsImports = 43381.49m, ServicesExports = 6332.169313m, ServicesImports = 12580.006m, OilGasExports = 53819.7m, NonOilExports = 10705.09m, NetCapitalInflow = -2039.1m },
        new() { Id = 6, Year = 1385, GoodsExports = 76190.24m, GoodsImports = 49986.57m, ServicesExports = 7778.356345m, ServicesImports = 13878.8185m, OilGasExports = 62011.49m, NonOilExports = 14178.76m, NetCapitalInflow = -6308m },
        new() { Id = 7, Year = 1386, GoodsExports = 97667.24m, GoodsImports = 58240.08m, ServicesExports = 10092.89745m, ServicesImports = 17567.9544m, OilGasExports = 81566.66m, NonOilExports = 16100.57m, NetCapitalInflow = -11281.6m },
        new() { Id = 8, Year = 1387, GoodsExports = 101288.82m, GoodsImports = 70174.95m, ServicesExports = 11044.9461m, ServicesImports = 19683.53027m, OilGasExports = 82402.52m, NonOilExports = 18886.3m, NetCapitalInflow = -7291m },
        new() { Id = 9, Year = 1388, GoodsExports = 88326.08m, GoodsImports = 69246.57m, ServicesExports = 9865.296236m, ServicesImports = 19569.12228m, OilGasExports = 66189.64m, NonOilExports = 22136.44m, NetCapitalInflow = -12221.8m },
        new() { Id = 10, Year = 1389, GoodsExports = 112787.7m, GoodsImports = 75457.61m, ServicesExports = 10804.62875m, ServicesImports = 20773.85244m, OilGasExports = 86192.87m, NonOilExports = 26594.82m, NetCapitalInflow = -23080.4m },
        new() { Id = 11, Year = 1390, GoodsExports = 145805.55m, GoodsImports = 78026.81m, ServicesExports = 10574.06635m, ServicesImports = 20284.48327m, OilGasExports = 112622.5m, NonOilExports = 33183.05m, NetCapitalInflow = -10076.5m },
        new() { Id = 12, Year = 1391, GoodsExports = 97296.83m, GoodsImports = 68734.1m, ServicesExports = 11595.16894m, ServicesImports = 17548.55592m, OilGasExports = 63014.67m, NonOilExports = 34282.16m, NetCapitalInflow = -4861.2m },
        new() { Id = 13, Year = 1392, GoodsExports = 92909.99m, GoodsImports = 63583.65m, ServicesExports = 12583.48398m, ServicesImports = 17608.42947m, OilGasExports = 58832.03m, NonOilExports = 34077.96m, NetCapitalInflow = -12448.8m },
        new() { Id = 14, Year = 1393, GoodsExports = 88975.79m, GoodsImports = 70915.28m, ServicesExports = 14050.17488m, ServicesImports = 18857.79206m, OilGasExports = 48773.8m, NonOilExports = 40201.99m, NetCapitalInflow = -617.3m },
        new() { Id = 15, Year = 1394, GoodsExports = 62995.47m, GoodsImports = 57641.19m, ServicesExports = 13031.09733m, ServicesImports = 17575.21254m, OilGasExports = 26948.76m, NonOilExports = 36046.71m, NetCapitalInflow = 1248.3m },
        new() { Id = 16, Year = 1395, GoodsExports = 81943.03m, GoodsImports = 63445.59m, ServicesExports = 12822.17244m, ServicesImports = 18639.47785m, OilGasExports = 50239.74m, NonOilExports = 31703.29m, NetCapitalInflow = -15472.6m },
        new() { Id = 17, Year = 1396, GoodsExports = 96033.64m, GoodsImports = 73840.48m, ServicesExports = 12553.73407m, ServicesImports = 20542.67678m, OilGasExports = 59673.1m, NonOilExports = 36360.54m, NetCapitalInflow = -20135.8m },
        new() { Id = 18, Year = 1397, GoodsExports = 92650.99m, GoodsImports = 61847.32m, ServicesExports = 14756.89673m, ServicesImports = 20160.17513m, OilGasExports = 54139.1m, NonOilExports = 38511.89m, NetCapitalInflow = -12076.2m },
        new() { Id = 19, Year = 1398, GoodsExports = 59975.18m, GoodsImports = 58090.21m, ServicesExports = 13632.11308m, ServicesImports = 18121.55408m, OilGasExports = 22364.58m, NonOilExports = 37610.6m, NetCapitalInflow = -1478.2m },
        new() { Id = 20, Year = 1399, GoodsExports = 51600.91m, GoodsImports = 52191.43m, ServicesExports = 5108.159755m, ServicesImports = 9166.892691m, OilGasExports = 19850.9m, NonOilExports = 31750.01m, NetCapitalInflow = -7819.8m },
        new() { Id = 21, Year = 1400, GoodsExports = 79470.13m, GoodsImports = 63625.95m, ServicesExports = 7793.792164m, ServicesImports = 13647.83581m, OilGasExports = 33973.11m, NonOilExports = 45497.02m, NetCapitalInflow = -8148.7m },
        new() { Id = 22, Year = 1401, GoodsExports = 97656.22m, GoodsImports = 75409.48m, ServicesExports = 11316.01012m, ServicesImports = 19060.41547m, OilGasExports = 45764.89m, NonOilExports = 51891.33m, NetCapitalInflow = -15026.3m },
        new() { Id = 23, Year = 1402, GoodsExports = 87493.6m, GoodsImports = 66000m, ServicesExports = 11316.01012m, ServicesImports = 19060.41547m, OilGasExports = 36752.25m, NonOilExports = 50741.35m, NetCapitalInflow = -13749m },
        new() { Id = 24, Year = 1403, GoodsExports = 82752.25m, GoodsImports = 66000m, ServicesExports = 11316.01012m, ServicesImports = 19060.41547m, OilGasExports = 36752.25m, NonOilExports = 46000m, NetCapitalInflow = -9000m }
    ];
}
