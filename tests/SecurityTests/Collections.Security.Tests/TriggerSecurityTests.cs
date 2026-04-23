using FluentAssertions;
using Microsoft.Azure.Functions.Worker;
using Xunit;

namespace AOOSpykherTech.Finance.OpenBankingNG.Tests.Collections.Security;

public sealed class TriggerSecurityTests
{
    [Fact]
    public void Collections_Ingress_Should_Not_Use_Anonymous_Auth()
    {
        var triggerMethods = typeof(AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Functions.CollectionIngressFunctions)
            .GetMethods()
            .Select(m => new
            {
                Method = m,
                Trigger = m.GetParameters()
                    .SelectMany(p => p.GetCustomAttributes(typeof(HttpTriggerAttribute), false).Cast<HttpTriggerAttribute>())
                    .FirstOrDefault()
            })
            .Where(x => x.Trigger is not null)
            .ToList();

        triggerMethods.Should().NotBeEmpty();
        triggerMethods.Should().OnlyContain(x => x.Trigger!.AuthLevel != AuthorizationLevel.Anonymous);
    }
}
