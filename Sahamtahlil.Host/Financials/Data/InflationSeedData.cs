using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Data;

/// <summary>
/// داده‌های اولیهٔ مدل پولی از فایل Session 9: نقدینگی سال‌های ۱۳۵۲ تا ۱۴۰۳ (۱۴۰۳ برآوردی
/// از دادهٔ ۱۰ ماهه)، تفکیک پول و شبه‌پول همان سال‌ها و تولید ناخالص واقعی ۱۳۷۱ تا ۱۴۰۲
/// (دو سال پایه، به‌همراه رشد صریح ۱۳۹۰ و ۱۴۰۳). migration درج اولیه از همین یک جا می‌خواند.
/// </summary>
public static class InflationSeedData
{
    public static readonly IReadOnlyList<InflationYear> Rows =
    [
        new() { Id = 1, Year = 1352, Liquidity = 0.5180m, Money = 0.2027m, QuasiMoney = 0.3153m },
        new() { Id = 2, Year = 1353, Liquidity = 0.8101m, Money = 0.3272m, QuasiMoney = 0.4829m },
        new() { Id = 3, Year = 1354, Liquidity = 1.1455m, Money = 0.4465m, QuasiMoney = 0.699m },
        new() { Id = 4, Year = 1355, Liquidity = 1.5935m, Money = 0.6112m, QuasiMoney = 0.9823m },
        new() { Id = 5, Year = 1356, Liquidity = 2.0970m, Money = 0.7905m, QuasiMoney = 1.3065m },
        new() { Id = 6, Year = 1357, Liquidity = 2.5786m, Money = 1.2365m, QuasiMoney = 1.3421m },
        new() { Id = 7, Year = 1358, Liquidity = 3.5500m, Money = 1.6658m, QuasiMoney = 1.8842m },
        new() { Id = 8, Year = 1359, Liquidity = 4.5081m, Money = 2.2033m, QuasiMoney = 2.3048m },
        new() { Id = 9, Year = 1360, Liquidity = 5.2361m, Money = 2.7075m, QuasiMoney = 2.5286m },
        new() { Id = 10, Year = 1361, Liquidity = 6.4307m, Money = 3.4839m, QuasiMoney = 2.9468m },
        new() { Id = 11, Year = 1362, Liquidity = 7.5144m, Money = 3.8696m, QuasiMoney = 3.6448m },
        new() { Id = 12, Year = 1363, Liquidity = 7.9669m, Money = 4.5576m, QuasiMoney = 3.4093m },
        new() { Id = 13, Year = 1364, Liquidity = 9.0021m, Money = 4.9236m, QuasiMoney = 4.0785m },
        new() { Id = 14, Year = 1365, Liquidity = 10.7226m, Money = 5.811m, QuasiMoney = 4.9116m },
        new() { Id = 15, Year = 1366, Liquidity = 12.6682m, Money = 6.7768m, QuasiMoney = 5.8914m },
        new() { Id = 16, Year = 1367, Liquidity = 15.6876m, Money = 7.7581m, QuasiMoney = 7.9295m },
        new() { Id = 17, Year = 1368, Liquidity = 18.7533m, Money = 8.9872m, QuasiMoney = 9.7661m },
        new() { Id = 18, Year = 1369, Liquidity = 22.9695m, Money = 11.1952m, QuasiMoney = 11.7743m },
        new() { Id = 19, Year = 1370, Liquidity = 28.6284m, Money = 13.6408m, QuasiMoney = 14.9876m },
        new() { Id = 20, Year = 1371, Liquidity = 35.8660m, Money = 16.3686m, QuasiMoney = 19.4974m, RealGdp = 1041570m },
        new() { Id = 21, Year = 1372, Liquidity = 48.1350m, Money = 22.4127m, QuasiMoney = 25.7223m, RealGdp = 1055690m },
        new() { Id = 22, Year = 1373, Liquidity = 61.8440m, Money = 30.4318m, QuasiMoney = 31.4122m, RealGdp = 1045963m },
        new() { Id = 23, Year = 1374, Liquidity = 85.0722m, Money = 40.9673m, QuasiMoney = 44.1049m, RealGdp = 1074044m },
        new() { Id = 24, Year = 1375, Liquidity = 116.5526m, Money = 56.2719m, QuasiMoney = 60.2807m, RealGdp = 1131946m },
        new() { Id = 25, Year = 1376, Liquidity = 134.2863m, Money = 63.3037m, QuasiMoney = 70.9826m, RealGdp = 1141305m },
        new() { Id = 26, Year = 1377, Liquidity = 160.4015m, Money = 74.7844m, QuasiMoney = 85.6171m, RealGdp = 1166376m },
        new() { Id = 27, Year = 1378, Liquidity = 192.6892m, Money = 86.751m, QuasiMoney = 105.9382m, RealGdp = 1186177m },
        new() { Id = 28, Year = 1379, Liquidity = 249.1107m, Money = 114.4205m, QuasiMoney = 134.6902m, RealGdp = 1253472m },
        new() { Id = 29, Year = 1380, Liquidity = 320.9573m, Money = 142.9567m, QuasiMoney = 178.0006m, RealGdp = 1279193m },
        new() { Id = 30, Year = 1381, Liquidity = 417.5240m, Money = 182.6527m, QuasiMoney = 234.8713m, RealGdp = 1383116m },
        new() { Id = 31, Year = 1382, Liquidity = 526.5964m, Money = 217.3568m, QuasiMoney = 309.2396m, RealGdp = 1499528m },
        new() { Id = 32, Year = 1383, Liquidity = 685.8672m, Money = 252.8151m, QuasiMoney = 433.0521m, RealGdp = 1569066m },
        new() { Id = 33, Year = 1384, Liquidity = 921.0194m, Money = 317.9194m, QuasiMoney = 603.1m, RealGdp = 1668186.12m },
        new() { Id = 34, Year = 1385, Liquidity = 1284.1994m, Money = 414.5449m, QuasiMoney = 869.6545m, RealGdp = 1769425.96m },
        new() { Id = 35, Year = 1386, Liquidity = 1640.2930m, Money = 535.7073m, QuasiMoney = 1104.5857m, RealGdp = 1906446.69m },
        new() { Id = 36, Year = 1387, Liquidity = 1901.3660m, Money = 525.4825m, QuasiMoney = 1375.8835m, RealGdp = 1918680.95m },
        new() { Id = 37, Year = 1388, Liquidity = 2355.8891m, Money = 601.697m, QuasiMoney = 1754.1921m, RealGdp = 1942989.54m },
        new() { Id = 38, Year = 1389, Liquidity = 2948.8742m, Money = 758.7166m, QuasiMoney = 2190.1576m, RealGdp = 2068911.85m },
        // ۱۳۹۰: سطح تولید با سال پایهٔ ۱۳۹۵ ذخیره می‌شود؛ رشد ۴٫۳٪ همان سال (سال پایهٔ ۱۳۸۳)
        // به‌صورت صریح می‌آید چون سطح دو سال پایه با هم قابل‌تفریق نیستند
        new() { Id = 39, Year = 1390, Liquidity = 3542.5519m, Money = 897.5725m, QuasiMoney = 2644.9794m, RealGdp = 13398328.34m, RealGdpGrowth = 0.043028550m },
        new() { Id = 40, Year = 1391, Liquidity = 4606.9359m, Money = 1136.7177m, QuasiMoney = 3470.2182m, RealGdp = 12822311.73m },
        new() { Id = 41, Year = 1392, Liquidity = 6395.5048m, Money = 1196.0282m, QuasiMoney = 5199.4766m, RealGdp = 12611064.04m },
        new() { Id = 42, Year = 1393, Liquidity = 7823.8479m, Money = 1207.5592m, QuasiMoney = 6616.2887m, RealGdp = 13047443.21m },
        new() { Id = 43, Year = 1394, Liquidity = 10172.8000m, Money = 1367m, QuasiMoney = 8805.8m, RealGdp = 12812552.81m },
        new() { Id = 44, Year = 1395, Liquidity = 12533.9000m, Money = 1630.3m, QuasiMoney = 10903.6m, RealGdp = 13929695.32m },
        new() { Id = 45, Year = 1396, Liquidity = 15299.8000m, Money = 1946.7m, QuasiMoney = 13353.1m, RealGdp = 14247125.03m },
        new() { Id = 46, Year = 1397, Liquidity = 18828.9000m, Money = 2852.3m, QuasiMoney = 15976.6m, RealGdp = 13822376.54m },
        new() { Id = 47, Year = 1398, Liquidity = 24721.5000m, Money = 4273m, QuasiMoney = 20448.5m, RealGdp = 13414748.56m },
        new() { Id = 48, Year = 1399, Liquidity = 34761.7000m, Money = 6909.6m, QuasiMoney = 27852.1m, RealGdp = 13961228.64m },
        new() { Id = 49, Year = 1400, Liquidity = 48324.4000m, Money = 9865.8m, QuasiMoney = 38458.6m, RealGdp = 14571359.17m },
        new() { Id = 50, Year = 1401, Liquidity = 63376.8000m, Money = 16296.9m, QuasiMoney = 47079.9m, RealGdp = 15153996.65m },
        new() { Id = 51, Year = 1402, Liquidity = 78774.5000m, Money = 19146.4m, QuasiMoney = 59628.1m, RealGdp = 15838427.64m },
        // ۱۴۰۳: نقدینگی از دادهٔ ۱۰ ماهه برآورد شده و رشد اقتصادی فقط نرخ برآوردی دارد؛
        // پول و شبه‌پول با همان نسبتِ پایان دی روی برآورد پایان سال تقسیم شده‌اند
        new() { Id = 52, Year = 1403, Liquidity = 100925.0600m, Money = 24706.4424m, QuasiMoney = 76218.6176m, RealGdpGrowth = 0.032m, IsEstimate = true }
    ];
}
