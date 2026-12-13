using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Host.Financials.Import.Iccima;
using Sahamtahlil.Host.Financials.Services;

namespace Sahamtahlil.Tests;

public class ShamekhTests
{
    // ——— عنوان گزارش ———

    [Theory]
    [InlineData("طرح شاخص مدیران خرید - مهر 1405 - دوره 97", 1405, 7, 97)]
    [InlineData("شامخ دی ماه 1404 دوره 88", 1404, 10, 88)]
    [InlineData("طرح شامخ آذرماه 1404 (دوره 87)", 1404, 9, 87)]
    public void ParseTitle_ReadsMonthYearAndPeriod(string title, int year, int month, int period)
    {
        var result = ShamekhPdfParser.ParseTitle(title);

        Assert.Equal(year, result.PeriodYear);
        Assert.Equal(month, result.PeriodMonth);
        Assert.Equal(period, result.PeriodNo);
    }

    [Fact]
    public void ParseTitle_DoesNotTreatDeyInsideModiranAsMonth()
    {
        var result = ShamekhPdfParser.ParseTitle("طرح شاخص مدیران خرید");

        Assert.Null(result.PeriodMonth);
        Assert.Null(result.PeriodYear);
    }

    // ——— متن PDF: برچسب‌های برعکس و معمولی ———

    [Fact]
    public void ParseText_ReadsReversedPdfLabels()
    {
        const string text = """
            تعنص شخب خماش
            45/7 :هدش یلصف لیدعت 49/5 :هدشن یلصف لیدعت
            داصتقا لک خماش
            46/6 :هدش یلصف لیدعت 50/0 :هدشن یلصف لیدعت
            """;

        var values = ShamekhPdfParser.ParseText(text);

        Assert.Equal(45.7m, values.IndustryAdjusted);
        Assert.Equal(49.5m, values.IndustryUnadjusted);
        Assert.Equal(46.6m, values.HeadlineAdjusted);
        Assert.Equal(50.0m, values.HeadlineUnadjusted);
    }

    [Fact]
    public void ParseText_ReadsLogicalPersianLabels()
    {
        const string text = """
            شامخ بخش صنعت
            45.7 :تعدیل فصلی شده 49.5 :تعدیل فصلی نشده
            شامخ کل اقتصاد
            46.6 :تعدیل فصلی شده 50.0 :تعدیل فصلی نشده
            """;

        var values = ShamekhPdfParser.ParseText(text);

        Assert.Equal(45.7m, values.IndustryAdjusted);
        Assert.Equal(49.5m, values.IndustryUnadjusted);
        Assert.Equal(46.6m, values.HeadlineAdjusted);
        Assert.Equal(50.0m, values.HeadlineUnadjusted);
    }

    [Fact]
    public void ParseText_IgnoresCalendarYears()
    {
        const string text = """
            داصتقا لک خماش 1405
            46/6 :هدش یلصف لیدعت 50/0 :هدشن یلصف لیدعت
            """;

        var values = ShamekhPdfParser.ParseText(text);

        Assert.Equal(46.6m, values.HeadlineAdjusted);
        Assert.Equal(50.0m, values.HeadlineUnadjusted);
    }

    [Fact]
    public void Normalize_ConvertsPersianDigitsAndDecimalSeparator()
    {
        var normalized = ShamekhPdfParser.Normalize("۴۶٫۶");

        Assert.Equal("46.6", normalized);
    }

    // ——— تفسیر سطح ———

    [Theory]
    [InlineData(49.99, ShamekhStatus.Worse)]
    [InlineData(50, ShamekhStatus.Unchanged)]
    [InlineData(50.01, ShamekhStatus.Better)]
    public void Classify_UsesFiftyAsNeutralLine(double value, ShamekhStatus expected)
    {
        Assert.Equal(expected, ShamekhStatusInfo.Classify((decimal)value));
    }

    // ——— تحلیل روند ———

    [Fact]
    public void Build_ComputesDeltaOnlyAgainstTheImmediatelyPreviousMonth()
    {
        var overview = ShamekhAnalyzer.Build(
        [
            Report(1405, 7, 46.6m),
            Report(1405, 6, 45.7m),
            Report(1405, 5, 47.0m),
            Report(1405, 3, 51.0m)
        ], window: 12);

        Assert.Equal(0.9m, overview.LastDelta);
        Assert.Equal("شهریور ۱۴۰۵", overview.ComparedToLabel);
        Assert.Null(overview.Rows[3].Delta); // فروردین/اردیبهشت ثبت نشده؛ تغییر محاسبه نمی‌شود
    }

    [Fact]
    public void Build_StreakStopsAtMissingMonth()
    {
        var overview = ShamekhAnalyzer.Build(
        [
            Report(1405, 7, 46.6m),
            Report(1405, 6, 45.7m),
            Report(1405, 5, 47.0m),
            Report(1405, 3, 51.0m)
        ], window: 12);

        Assert.Equal(3, overview.StreakCount);
        Assert.Equal(ShamekhStatus.Worse, overview.StreakStatus);
    }

    [Fact]
    public void Build_StreakIsUndefinedWhenLatestIsExactlyFifty()
    {
        var overview = ShamekhAnalyzer.Build(
        [
            Report(1405, 7, 50m),
            Report(1405, 6, 50.4m)
        ], window: 12);

        Assert.Equal(0, overview.StreakCount);
        Assert.Null(overview.StreakStatus);
    }

    [Fact]
    public void Build_WindowLimitsChartPointsAndCounts()
    {
        var overview = ShamekhAnalyzer.Build(
        [
            Report(1405, 7, 46.6m),
            Report(1405, 6, 55.7m),
            Report(1405, 5, 47.0m),
            Report(1405, 3, 51.0m)
        ], window: 2);

        Assert.Equal(2, overview.Points.Count);
        Assert.Equal(1, overview.WorseCount);
        Assert.Equal(1, overview.BetterCount);
        Assert.Equal(0, overview.UnchangedCount);
        Assert.Equal(4, overview.TotalMonths);
    }

    // ——— نمایش عدد ———

    [Theory]
    [InlineData(0.9, "+۰٫۹")]
    [InlineData(-0.5, "-۰٫۵")]
    [InlineData(0, "۰")]
    [InlineData(46.6, "+۴۶٫۶")]
    public void Format_DeltaUsesPersianDigitsAndSign(double value, string expected)
    {
        Assert.Equal(expected, ShamekhFormat.Delta((decimal)value));
    }

    private static ShamekhReport Report(int year, int month, decimal headline) => new()
    {
        PeriodYear = year,
        PeriodMonth = month,
        HeadlineAdjusted = headline
    };
}
