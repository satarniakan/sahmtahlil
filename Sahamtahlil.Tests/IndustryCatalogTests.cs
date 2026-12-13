using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Tests;

public class IndustryCatalogTests
{
    // هر عنوان نگاشت باید دقیقاً در فهرست صنعت‌ها پیدا شود؛ نیم‌فاصلهٔ پنهان یا املای متفاوت اینجا لو می‌رود
    [Fact]
    public void TsetmcGroupTitles_AllResolveToCatalogOptions()
    {
        foreach (var (code, title) in IndustryCatalog.TsetmcGroupTitles)
        {
            var option = IndustryCatalog.FromTsetmcGroup(code);
            Assert.True(option is not null, $"کد {code} با عنوان «{title}» در فهرست صنعت‌ها پیدا نشد.");
        }
    }

    [Fact]
    public void FromTsetmcGroup_MapsKnownGroups()
    {
        Assert.Equal("فلزات اساسی", IndustryCatalog.FromTsetmcGroup(27)!.Title);
        Assert.Equal(CompanyProfile.Production, IndustryCatalog.FromTsetmcGroup(27)!.SuggestedProfile);

        Assert.Equal("صنایع غذایی (به‌جز قند و شکر)", IndustryCatalog.FromTsetmcGroup(42)!.Title);
        Assert.Equal("تجارت و بازرگانی", IndustryCatalog.FromTsetmcGroup(47)!.Title);
        Assert.Equal(CompanyProfile.Trading, IndustryCatalog.FromTsetmcGroup(47)!.SuggestedProfile);

        Assert.Equal("شرکت‌های چند رشته‌ای صنعتی (هلدینگ)", IndustryCatalog.FromTsetmcGroup(39)!.Title);
        Assert.Equal(CompanyProfile.Investment, IndustryCatalog.FromTsetmcGroup(39)!.SuggestedProfile);

        Assert.Equal("بیمه و صندوق‌های بازنشستگی", IndustryCatalog.FromTsetmcGroup(66)!.Title);
        Assert.Equal("بانک‌ها و مؤسسات اعتباری", IndustryCatalog.FromTsetmcGroup(57)!.Title);
    }

    [Fact]
    public void FromTsetmcGroup_IgnoresBondsFundsAndUnknown()
    {
        Assert.Null(IndustryCatalog.FromTsetmcGroup(68)); // صندوق قابل معامله
        Assert.Null(IndustryCatalog.FromTsetmcGroup(59)); // اوراق حق تقدم تسهیلات مسکن
        Assert.Null(IndustryCatalog.FromTsetmcGroup(999));
        Assert.Null(IndustryCatalog.FromTsetmcGroup(null));
    }
}
