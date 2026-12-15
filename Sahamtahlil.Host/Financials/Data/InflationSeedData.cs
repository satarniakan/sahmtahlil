using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Data;

/// <summary>
/// داده‌های اولیهٔ مدل پولی از فایل Session 9: نقدینگی سال‌های ۱۳۵۲ تا ۱۴۰۳ (۱۴۰۳ برآوردی
/// از دادهٔ ۱۰ ماهه) و تولید ناخالص واقعی ۱۳۷۱ تا ۱۴۰۲ (دو سال پایه، به‌همراه رشد صریح
/// ۱۳۹۰ و ۱۴۰۳). migration درج اولیه از همین یک جا می‌خواند.
/// </summary>
public static class InflationSeedData
{
    public static readonly IReadOnlyList<InflationYear> Rows =
    [
        new() { Id = 1, Year = 1352, Liquidity = 0.5180m },
        new() { Id = 2, Year = 1353, Liquidity = 0.8101m },
        new() { Id = 3, Year = 1354, Liquidity = 1.1455m },
        new() { Id = 4, Year = 1355, Liquidity = 1.5935m },
        new() { Id = 5, Year = 1356, Liquidity = 2.0970m },
        new() { Id = 6, Year = 1357, Liquidity = 2.5786m },
        new() { Id = 7, Year = 1358, Liquidity = 3.5500m },
        new() { Id = 8, Year = 1359, Liquidity = 4.5081m },
        new() { Id = 9, Year = 1360, Liquidity = 5.2361m },
        new() { Id = 10, Year = 1361, Liquidity = 6.4307m },
        new() { Id = 11, Year = 1362, Liquidity = 7.5144m },
        new() { Id = 12, Year = 1363, Liquidity = 7.9669m },
        new() { Id = 13, Year = 1364, Liquidity = 9.0021m },
        new() { Id = 14, Year = 1365, Liquidity = 10.7226m },
        new() { Id = 15, Year = 1366, Liquidity = 12.6682m },
        new() { Id = 16, Year = 1367, Liquidity = 15.6876m },
        new() { Id = 17, Year = 1368, Liquidity = 18.7533m },
        new() { Id = 18, Year = 1369, Liquidity = 22.9695m },
        new() { Id = 19, Year = 1370, Liquidity = 28.6284m },
        new() { Id = 20, Year = 1371, Liquidity = 35.8660m, RealGdp = 1041570m },
        new() { Id = 21, Year = 1372, Liquidity = 48.1350m, RealGdp = 1055690m },
        new() { Id = 22, Year = 1373, Liquidity = 61.8440m, RealGdp = 1045963m },
        new() { Id = 23, Year = 1374, Liquidity = 85.0722m, RealGdp = 1074044m },
        new() { Id = 24, Year = 1375, Liquidity = 116.5526m, RealGdp = 1131946m },
        new() { Id = 25, Year = 1376, Liquidity = 134.2863m, RealGdp = 1141305m },
        new() { Id = 26, Year = 1377, Liquidity = 160.4015m, RealGdp = 1166376m },
        new() { Id = 27, Year = 1378, Liquidity = 192.6892m, RealGdp = 1186177m },
        new() { Id = 28, Year = 1379, Liquidity = 249.1107m, RealGdp = 1253472m },
        new() { Id = 29, Year = 1380, Liquidity = 320.9573m, RealGdp = 1279193m },
        new() { Id = 30, Year = 1381, Liquidity = 417.5240m, RealGdp = 1383116m },
        new() { Id = 31, Year = 1382, Liquidity = 526.5964m, RealGdp = 1499528m },
        new() { Id = 32, Year = 1383, Liquidity = 685.8672m, RealGdp = 1569066m },
        new() { Id = 33, Year = 1384, Liquidity = 921.0194m, RealGdp = 1668186.12m },
        new() { Id = 34, Year = 1385, Liquidity = 1284.1994m, RealGdp = 1769425.96m },
        new() { Id = 35, Year = 1386, Liquidity = 1640.2930m, RealGdp = 1906446.69m },
        new() { Id = 36, Year = 1387, Liquidity = 1901.3660m, RealGdp = 1918680.95m },
        new() { Id = 37, Year = 1388, Liquidity = 2355.8891m, RealGdp = 1942989.54m },
        new() { Id = 38, Year = 1389, Liquidity = 2948.8742m, RealGdp = 2068911.85m },
        // ۱۳۹۰: سطح تولید با سال پایهٔ ۱۳۹۵ ذخیره می‌شود؛ رشد ۴٫۳٪ همان سال (سال پایهٔ ۱۳۸۳)
        // به‌صورت صریح می‌آید چون سطح دو سال پایه با هم قابل‌تفریق نیستند
        new() { Id = 39, Year = 1390, Liquidity = 3542.5519m, RealGdp = 13398328.34m, RealGdpGrowth = 0.043028550m },
        new() { Id = 40, Year = 1391, Liquidity = 4606.9359m, RealGdp = 12822311.73m },
        new() { Id = 41, Year = 1392, Liquidity = 6395.5048m, RealGdp = 12611064.04m },
        new() { Id = 42, Year = 1393, Liquidity = 7823.8479m, RealGdp = 13047443.21m },
        new() { Id = 43, Year = 1394, Liquidity = 10172.8000m, RealGdp = 12812552.81m },
        new() { Id = 44, Year = 1395, Liquidity = 12533.9000m, RealGdp = 13929695.32m },
        new() { Id = 45, Year = 1396, Liquidity = 15299.8000m, RealGdp = 14247125.03m },
        new() { Id = 46, Year = 1397, Liquidity = 18828.9000m, RealGdp = 13822376.54m },
        new() { Id = 47, Year = 1398, Liquidity = 24721.5000m, RealGdp = 13414748.56m },
        new() { Id = 48, Year = 1399, Liquidity = 34761.7000m, RealGdp = 13961228.64m },
        new() { Id = 49, Year = 1400, Liquidity = 48324.4000m, RealGdp = 14571359.17m },
        new() { Id = 50, Year = 1401, Liquidity = 63376.8000m, RealGdp = 15153996.65m },
        new() { Id = 51, Year = 1402, Liquidity = 78774.5000m, RealGdp = 15838427.64m },
        // ۱۴۰۳: نقدینگی از دادهٔ ۱۰ ماهه برآورد شده و رشد اقتصادی فقط نرخ برآوردی دارد
        new() { Id = 52, Year = 1403, Liquidity = 100925.0600m, RealGdpGrowth = 0.032m, IsEstimate = true }
    ];
}
