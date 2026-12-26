using JasperFx;
using JasperFx.CodeGeneration;
using JasperFx.CodeGeneration.Frames;
using Wolverine.Configuration;
using Wolverine.Runtime.Handlers;

namespace AppointMe.Api.Wolverine.Middleware;

public class CompanyPolicy : IHandlerPolicy
{
    public void Apply(IReadOnlyList<HandlerChain> chains, GenerationRules rules, IServiceContainer container)
    {
        foreach (var chain in chains)
        {
            chain.Middleware.Add(new MethodCall(typeof(CompanyBehavior),
                nameof(CompanyBehavior.Resolve)));

            if (chain.Uses<CompanyId>())
            {
                chain.Middleware.Add(new MethodCall(typeof(CompanyBehavior),
                    nameof(CompanyBehavior.Require)));
            }
        }
    }
}
