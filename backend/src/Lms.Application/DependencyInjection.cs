using FluentValidation;
using Lms.Application.Features.Audit;
using Lms.Application.Features.Auth;
using Lms.Application.Features.Books;
using Lms.Application.Features.Catalog;
using Lms.Application.Features.Loans;
using Lms.Application.Features.Recommendations;
using Lms.Application.Features.Users;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lms.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.TryAddSingleton(TimeProvider.System);
        services.AddMemoryCache();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<ILoanService, LoanService>();
        services.AddScoped<IRecommendationService, ContentBasedRecommendationService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        return services;
    }
}
