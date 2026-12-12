using System.ComponentModel.DataAnnotations;
using Sahamtahlil.Application.DTOs;
using Sahamtahlil.Domain.Exceptions;
using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Services;

public sealed class CompanyListRow
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Symbol { get; init; } = "";
    public string? Industry { get; init; }
    public CompanyProfile Profile { get; init; }
    public string ProfileTitle => Profile.Title();
    public int ReportCount { get; init; }
    public string? LastPeriod { get; init; }
}

public sealed class CompanyOption
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string Symbol { get; init; } = "";
    public string Display => $"{Name} ({Symbol})";
}

public sealed class CompanyFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "نام شرکت الزامی است.")]
    [StringLength(200, ErrorMessage = "نام حداکثر ۲۰۰ نویسه است.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "نماد شرکت الزامی است.")]
    [StringLength(100, ErrorMessage = "نماد حداکثر ۱۰۰ نویسه است.")]
    public string Symbol { get; set; } = "";

    [StringLength(150, ErrorMessage = "صنعت حداکثر ۱۵۰ نویسه است.")]
    public string? Industry { get; set; }

    public CompanyProfile Profile { get; set; } = CompanyProfile.Production;
}

public sealed class CompanyService
{
    private readonly IFinancialsUnitOfWork _uow;

    public CompanyService(IFinancialsUnitOfWork uow) => _uow = uow;

    public async Task<PagedResult<CompanyListRow>> GetPagedAsync(string? search, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var (items, total) = await _uow.Companies.GetPagedAsync(search, page, pageSize);

        return new PagedResult<CompanyListRow>
        {
            Items = items.Select(c =>
            {
                var last = c.Reports
                    .OrderByDescending(r => r.PeriodYear)
                    .ThenByDescending(r => r.PeriodMonth)
                    .ThenByDescending(r => (int)r.PeriodType)
                    .FirstOrDefault();
                return new CompanyListRow
                {
                    Id = c.Id,
                    Name = c.Name,
                    Symbol = c.Symbol,
                    Industry = c.Industry,
                    Profile = c.Profile,
                    ReportCount = c.Reports.Count,
                    LastPeriod = last is null ? null : FaDigits.PeriodLabel(last.PeriodType, last.PeriodYear, last.PeriodMonth)
                };
            }).ToList(),
            TotalCount = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<CompanyFormModel?> GetAsync(int id)
    {
        var company = await _uow.Companies.GetByIdAsync(id);
        return company is null
            ? null
            : new CompanyFormModel
            {
                Id = company.Id,
                Name = company.Name,
                Symbol = company.Symbol,
                Industry = company.Industry,
                Profile = company.Profile
            };
    }

    public async Task<List<CompanyOption>> ListAsync()
    {
        // صفحه‌بندی بزرگ تا فهرست نمادها در ویزارد کامل بیاید
        var (items, _) = await _uow.Companies.GetPagedAsync(null, 1, 1000);
        return items.Select(c => new CompanyOption { Id = c.Id, Name = c.Name, Symbol = c.Symbol }).ToList();
    }

    public async Task UpdateProfileAsync(int id, CompanyProfile profile)
    {
        var company = await _uow.Companies.GetByIdAsync(id)
            ?? throw new BusinessRuleException("شرکت موردنظر پیدا نشد.");
        company.Profile = profile;
        await _uow.CompleteAsync();
    }

    public async Task<int> SaveAsync(CompanyFormModel model)
    {
        var name = model.Name.Trim();
        var symbol = model.Symbol.Trim();
        if (name.Length == 0 || symbol.Length == 0)
            throw new BusinessRuleException("نام و نماد شرکت نمی‌توانند خالی باشند.");

        var duplicate = await _uow.Companies.FindBySymbolAsync(symbol, model.Id == 0 ? null : model.Id);
        if (duplicate is not null)
            throw new BusinessRuleException($"شرکتی با نماد «{symbol}» قبلاً ثبت شده است.");

        int id;
        if (model.Id == 0)
        {
            var company = new Company
            {
                Name = name,
                Symbol = symbol,
                Industry = string.IsNullOrWhiteSpace(model.Industry) ? null : model.Industry.Trim(),
                Profile = model.Profile
            };
            await _uow.Companies.AddAsync(company);
            await _uow.CompleteAsync();
            id = company.Id;
        }
        else
        {
            var company = await _uow.Companies.GetByIdAsync(model.Id)
                ?? throw new BusinessRuleException("شرکت موردنظر پیدا نشد.");
            company.Name = name;
            company.Symbol = symbol;
            company.Industry = string.IsNullOrWhiteSpace(model.Industry) ? null : model.Industry.Trim();
            company.Profile = model.Profile;
            await _uow.CompleteAsync();
            id = company.Id;
        }

        return id;
    }

    public async Task DeleteAsync(int id)
    {
        var company = await _uow.Companies.GetByIdAsync(id)
            ?? throw new BusinessRuleException("شرکت موردنظر پیدا نشد.");

        if (await _uow.Companies.HasReportsAsync(id))
            throw new BusinessRuleException("این شرکت گزارش ثبت‌شده دارد؛ ابتدا گزارش‌هایش را حذف کنید.");

        await _uow.Companies.DeleteAsync(company);
        await _uow.CompleteAsync();
    }
}
