using System.Text.Json.Serialization;
using BudgetLedger.Application.Accounts;
using BudgetLedger.Application.BankImports;
using BudgetLedger.Application.Bills;
using BudgetLedger.Application.Budgets;
using BudgetLedger.Application.Entries;
using BudgetLedger.Application.Envelopes;
using BudgetLedger.Application.Examples;
using BudgetLedger.Application.LookingBack;
using BudgetLedger.Application.PutAway;
using BudgetLedger.Application.Reports;
using BudgetLedger.Infrastructure;
using BudgetLedger.Infrastructure.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace BudgetLedger.Api;

public static class ApiServices
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddCommandsAndQueries();
        services.AddProblemDetails();
        services.AddExceptionHandler<RefusalHandler>();

        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new MoneyJsonConverter());
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            // A missing or null field is a bad request, not a null that fails later.
            options.SerializerOptions.RespectNullableAnnotations = true;
            options.SerializerOptions.RespectRequiredConstructorParameters = true;
        });

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddCookie(IdentityConstants.ApplicationScheme, options =>
        {
            options.Cookie.Name = "budget-ledger";
            // Other sites can't make a signed-in user's browser send requests here.
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromDays(30);
            options.Events.OnValidatePrincipal = async context =>
            {
                var signIn = context.HttpContext.RequestServices.GetRequiredService<SignInManager<User>>();

                // Checked on every request, so that changing the password signs out other devices at once.
                if (await signIn.ValidateSecurityStampAsync(context.Principal) is null)
                {
                    context.RejectPrincipal();
                }
            };
            options.Events.OnRedirectToLogin = context => Answer(context.Response, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => Answer(context.Response, StatusCodes.Status403Forbidden);
        });

        // Every endpoint needs a signed-in user unless it says otherwise.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }

    private static void AddCommandsAndQueries(this IServiceCollection services) =>
        services
            .AddSingleton(TimeProvider.System)
            .AddSingleton<AccountCommands>()
            .AddSingleton<ListAccounts>()
            .AddSingleton<EnvelopeCommands>()
            .AddSingleton<EntryCommands>()
            .AddSingleton<ListEntries>()
            .AddSingleton<ExportEntries>()
            .AddSingleton<BillCalendar>()
            .AddSingleton<FindEntries>()
            .AddSingleton<BudgetCommands>()
            .AddSingleton<GetMonthBudget>()
            .AddSingleton<PreviewImport>()
            .AddSingleton<ImportCommand>()
            .AddSingleton<LookBack>()
            .AddSingleton<ListChanges>()
            .AddSingleton<ExampleCommands>()
            .AddSingleton<GetSpendingReport>()
            .AddSingleton<BillCommands>()
            .AddSingleton<ListBills>()
            .AddSingleton<LookAhead>()
            .AddSingleton<FindRegularPayments>()
            .AddSingleton<ListPutAway>();

    private static Task Answer(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
