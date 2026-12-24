using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Ledgers;
using BudgetLedger.Infrastructure.Ledgers;
using BudgetLedger.Infrastructure.Users;
using JasperFx.Events.Projections;
using Marten;
using Marten.Schema;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BudgetLedger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton(NpgsqlDataSource.Create(connectionString));
        services.AddHealthChecks().AddCheck<PostgresHealthCheck>("postgres");

        services
            .AddMarten(options =>
            {
                options.UseSystemTextJsonForSerialization(configure: json => json.Converters.Add(new MoneyJsonConverter()));
                options.Events.MetadataConfig.UserNameEnabled = true;
                options.Projections.Add(new EntryProjection(), ProjectionLifecycle.Inline);
                options.Schema.For<Entry>().Index(entry => entry.HouseholdId);
                options.Schema.For<User>().UniqueIndex(UniqueIndexType.Computed, user => user.NormalizedUserName!);
            })
            .UseNpgsqlDataSource();
        services.AddHttpContextAccessor();
        services.AddSingleton<ILedgerStore, MartenLedgerStore>();
        services.AddSingleton<IEntryReader, MartenEntryReader>();

        services
            .AddIdentityCore<User>(options =>
            {
                // Any character is fine, because sign-up already checks that it is an email address.
                options.User.AllowedUserNameCharacters = "";
                // Long passwords beat complicated ones (NIST SP 800-63B).
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddErrorDescriber<EmailErrorDescriber>()
            .AddUserStore<MartenUserStore>()
            .AddClaimsPrincipalFactory<HouseholdClaims>()
            .AddSignInManager();

        services.AddDataProtection().SetApplicationName("budget-ledger");
        services.AddSingleton<IXmlRepository, PostgresKeyRepository>();
        services.AddSingleton<Invites>();
        services.AddOptions<KeyManagementOptions>().Configure<IXmlRepository>((options, keys) => options.XmlRepository = keys);

        return services;
    }
}
