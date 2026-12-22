using System.Reflection;
using Discord.Interactions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProjectSYNCS;
using ProjectSYNCS.Services;
using static Check;

// 91. What the bot is made of (Registrations): without this, a service somebody forgot to register only shows
// when someone uses the command that asks for it.
public static class RegistrationChecks
{
    public static void Run()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddSyncs(builder.Configuration, new ActivityCounter());
        // The container looks at its own services: what each asks for, no two asking for each other, and nothing
        // that lives as long as the bot holding the database (its options are scoped, so it refuses).
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        IHost host;
        try
        {
            host = builder.Build();
        }
        catch (AggregateException ex)
        {
            foreach (var refused in ex.InnerExceptions) Fail("registrations: " + refused.Message);
            return;
        }

        // The commands, buttons, forms and suggestions aren't among them: Discord.Net builds those, asking the
        // container for each piece as they come up.
        using (host)
        {
            var known = host.Services.GetRequiredService<IServiceProviderIsService>();
            var built = typeof(Registrations).Assembly.GetTypes().Where(t => !t.IsAbstract
                && (t.IsAssignableTo(typeof(IInteractionModuleBase)) || t.IsAssignableTo(typeof(IAutocompleteHandler)))).ToList();
            if (built.Count < 60) Fail($"registrations: only {built.Count} commands and handlers found");
            foreach (var type in built)
            foreach (var missing in type.GetConstructors(BindingFlags.Public | BindingFlags.Instance).SelectMany(c => c.GetParameters())
                         .Select(p => p.ParameterType).Where(t => !known.IsService(t)))
                Fail($"registrations: {type.Name} asks for {missing.Name}, which nothing registers");
        }
    }
}
