namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>
/// اقلام استاندارد استخراج‌شده از صورت‌های مالی. مقادیر به میلیون ریال ذخیره می‌شوند.
/// صدگانِ اول گروه (صورت سود و زیان = ۱، ترازنامه = ۲، جریان نقد = ۳).
/// </summary>
public enum FinancialItem
{
    // صورت سود و زیان
    Revenue = 1,
    CostOfSales = 2,
    GrossProfit = 3,
    SgaExpenses = 4,
    OperatingProfit = 5,
    FinanceCosts = 6,
    PreTaxProfit = 7,
    NetProfit = 8,
    EpsBasic = 9,
    OtherOperatingIncome = 10,

    // ترازنامه
    TotalAssets = 21,
    CurrentAssets = 22,
    NonCurrentAssets = 23,
    Cash = 24,
    TotalLiabilities = 25,
    CurrentLiabilities = 26,
    TotalEquity = 27,
    ShareCapital = 28,
    Inventory = 29,
    AccountsReceivable = 30,

    // جریان‌های نقدی
    OperatingCashFlow = 41,
    InvestingCashFlow = 42,
    FinancingCashFlow = 43,
    NetCashChange = 44
}

public sealed record FinancialItemInfo(FinancialItem Item, string Title, string Section);

public static class FinancialItems
{
    public const string IncomeSection = "صورت سود و زیان";
    public const string BalanceSection = "ترازنامه";
    public const string CashFlowSection = "جریان‌های نقدی";

    public static readonly IReadOnlyList<FinancialItemInfo> All =
    [
        new(FinancialItem.Revenue, "درآمدهای عملیاتی", IncomeSection),
        new(FinancialItem.CostOfSales, "بهای تمام شده درآمدهای عملیاتی", IncomeSection),
        new(FinancialItem.GrossProfit, "سود (زیان) ناخالص", IncomeSection),
        new(FinancialItem.SgaExpenses, "هزینه‌های فروش، اداری و عمومی", IncomeSection),
        new(FinancialItem.OtherOperatingIncome, "سایر درآمدهای عملیاتی", IncomeSection),
        new(FinancialItem.OperatingProfit, "سود (زیان) عملیاتی", IncomeSection),
        new(FinancialItem.FinanceCosts, "هزینه‌های مالی", IncomeSection),
        new(FinancialItem.PreTaxProfit, "سود (زیان) قبل از مالیات", IncomeSection),
        new(FinancialItem.NetProfit, "سود (زیان) خالص", IncomeSection),
        new(FinancialItem.EpsBasic, "سود پایه هر سهم (ریال)", IncomeSection),

        new(FinancialItem.TotalAssets, "جمع دارایی‌ها", BalanceSection),
        new(FinancialItem.CurrentAssets, "جمع دارایی‌های جاری", BalanceSection),
        new(FinancialItem.NonCurrentAssets, "جمع دارایی‌های غیرجاری", BalanceSection),
        new(FinancialItem.Cash, "موجودی نقد", BalanceSection),
        new(FinancialItem.Inventory, "موجودی مواد و کالا", BalanceSection),
        new(FinancialItem.AccountsReceivable, "حساب‌های دریافتنی تجاری", BalanceSection),
        new(FinancialItem.TotalLiabilities, "جمع بدهی‌ها", BalanceSection),
        new(FinancialItem.CurrentLiabilities, "جمع بدهی‌های جاری", BalanceSection),
        new(FinancialItem.TotalEquity, "جمع حقوق مالکانه", BalanceSection),
        new(FinancialItem.ShareCapital, "سرمایه", BalanceSection),

        new(FinancialItem.OperatingCashFlow, "جریان نقد عملیاتی", CashFlowSection),
        new(FinancialItem.InvestingCashFlow, "جریان نقد سرمایه‌گذاری", CashFlowSection),
        new(FinancialItem.FinancingCashFlow, "جریان نقد تأمین مالی", CashFlowSection),
        new(FinancialItem.NetCashChange, "خالص افزایش (کاهش) موجودی نقد", CashFlowSection)
    ];

    public static string Title(this FinancialItem item) =>
        All.FirstOrDefault(x => x.Item == item)?.Title ?? item.ToString();

    public static string SectionOf(this FinancialItem item) =>
        All.FirstOrDefault(x => x.Item == item)?.Section ?? "";

    /// <summary>آیا این قلم برای پروفایل شرکت معنادار است؟ (برای راهنمای فرم، نه ممنوعیت ورود)</summary>
    public static bool AppliesTo(this FinancialItem item, CompanyProfile profile) =>
        profile != CompanyProfile.Investment ||
        item is not (FinancialItem.CostOfSales or FinancialItem.GrossProfit);
}
