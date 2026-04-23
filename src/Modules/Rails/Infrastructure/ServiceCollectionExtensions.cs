using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.OpenBankingNg;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Moniepoint;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Opay;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Paystack;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRailsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPlatformInfrastructure(configuration);

        services.AddOptions<OpayApiOptions>()
            .Bind(configuration.GetSection(OpayApiOptions.SectionName))
            .Validate(options => string.IsNullOrWhiteSpace(options.BaseUrl) || Uri.IsWellFormedUriString(options.BaseUrl, UriKind.Absolute),
                "Rails:Opay:BaseUrl must be empty or an absolute URL.")
            .Validate(options => options.TimeoutSeconds is > 0 and <= 120,
                "Rails:Opay:TimeoutSeconds must be between 1 and 120.");

        services.AddOptions<OpenBankingNgApiOptions>()
            .Bind(configuration.GetSection(OpenBankingNgApiOptions.SectionName))
            .Validate(options => string.IsNullOrWhiteSpace(options.BaseUrl) || Uri.IsWellFormedUriString(options.BaseUrl, UriKind.Absolute),
                "Rails:OpenBankingNg:BaseUrl must be empty or an absolute URL.")
            .Validate(options => options.TimeoutSeconds is > 0 and <= 120,
                "Rails:OpenBankingNg:TimeoutSeconds must be between 1 and 120.");

        services.AddOptions<MoniepointApiOptions>()
            .Bind(configuration.GetSection(MoniepointApiOptions.SectionName))
            .Validate(options => string.IsNullOrWhiteSpace(options.BaseUrl) || Uri.IsWellFormedUriString(options.BaseUrl, UriKind.Absolute),
                "Rails:Moniepoint:BaseUrl must be empty or an absolute URL.")
            .Validate(options => options.TimeoutSeconds is > 0 and <= 120,
                "Rails:Moniepoint:TimeoutSeconds must be between 1 and 120.");

        services.AddOptions<PaystackApiOptions>()
            .Bind(configuration.GetSection(PaystackApiOptions.SectionName))
            .Validate(options => string.IsNullOrWhiteSpace(options.BaseUrl) || Uri.IsWellFormedUriString(options.BaseUrl, UriKind.Absolute),
                "Rails:Paystack:BaseUrl must be empty or an absolute URL.")
            .Validate(options => options.TimeoutSeconds is > 0 and <= 120,
                "Rails:Paystack:TimeoutSeconds must be between 1 and 120.");

        services.AddHttpClient<IOpayApiClient, OpayApiClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<OpayApiOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
            }

            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        });

        services.AddHttpClient<IOpenBankingNgApiClient, OpenBankingNgApiClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<OpenBankingNgApiOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
            }

            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        });

        services.AddHttpClient<IMoniepointApiClient, MoniepointApiClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<MoniepointApiOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
            }

            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        });

        services.AddHttpClient<IPaystackApiClient, PaystackApiClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<PaystackApiOptions>>().Value;
            if (!string.IsNullOrWhiteSpace(options.BaseUrl))
            {
                client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
            }

            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        });

        services.AddSingleton<IRoutingPolicyEngine, DefaultRoutingPolicyEngine>();
        services.AddSingleton<IRoutingDecisionStore, InMemoryRoutingDecisionStore>();
        services.AddSingleton<IRoutingDecisionCache, RedisRoutingDecisionCache>();

        services.AddSingleton<NpsIso20022RailAdapter>();
        services.AddSingleton<LegacyNipSoapRailAdapter>();
        services.AddSingleton<OpayRailAdapter>();
        services.AddSingleton<MoniepointRailAdapter>();
        services.AddSingleton<PaystackRailAdapter>();
        services.AddSingleton<OpenBankingNgRailAdapter>();

        services.AddSingleton<ICanonicalRailMapper<OpayPaymentRequest, OpayPaymentResponse>, OpayCanonicalAdapter>();
        services.AddSingleton<ICanonicalRailMapper<OpenBankingNgPaymentRequest, OpenBankingNgPaymentResponse>, OpenBankingNgCanonicalAdapter>();
        services.AddSingleton<ICanonicalRailMapper<MoniepointPaymentRequest, MoniepointPaymentResponse>, MoniepointCanonicalAdapter>();
        services.AddSingleton<ICanonicalRailMapper<PaystackTransferRequest, PaystackTransferResponse>, PaystackCanonicalAdapter>();

        services.AddSingleton<IRailAdapter>(sp => sp.GetRequiredService<NpsIso20022RailAdapter>());
        services.AddSingleton<IRailAdapter>(sp => sp.GetRequiredService<LegacyNipSoapRailAdapter>());
        services.AddSingleton<IRailAdapter>(sp => sp.GetRequiredService<OpayRailAdapter>());
        services.AddSingleton<IRailAdapter>(sp => sp.GetRequiredService<MoniepointRailAdapter>());
        services.AddSingleton<IRailAdapter>(sp => sp.GetRequiredService<PaystackRailAdapter>());
        services.AddSingleton<IRailAdapter>(sp => sp.GetRequiredService<OpenBankingNgRailAdapter>());

        services.AddSingleton<IRailDispatchStrategy, OPayRailDispatchStrategy>();
        services.AddSingleton<IRailDispatchStrategy, MoniepointRailDispatchStrategy>();
        services.AddSingleton<IRailDispatchStrategy, PaystackRailDispatchStrategy>();
        services.AddSingleton<IRailDispatchStrategy, OpenBankingNgRailDispatchStrategy>();
        services.AddSingleton<IRailDispatchStrategy, NpsRailDispatchStrategy>();
        services.AddSingleton<IRailDispatchStrategy, NipRailDispatchStrategy>();
        services.AddSingleton<IRailStrategySelector, DefaultRailStrategySelector>();

        return services;
    }
}
