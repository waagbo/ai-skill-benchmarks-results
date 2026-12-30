using System.Globalization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.FluentUI.AspNetCore.Components;

namespace TaskBoard.Client.Services;

public static class ClientServices
{
    /// <summary>Dates are typed and shown day first, as in the reference design, whatever the browser is set to.</summary>
    public static void UseDayFirstDates()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
        culture.DateTimeFormat.FirstDayOfWeek = DayOfWeek.Monday;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    public static IServiceCollection AddTaskBoardClient(
        this IServiceCollection services, Uri baseAddress, Func<HttpMessageHandler>? handler = null)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped(_ => new HttpClient(handler?.Invoke() ?? new HttpClientHandler()) { BaseAddress = baseAddress });
        services.AddScoped<Api>();
        services.AddScoped<Session>();
        services.AddFluentUIComponents();
        return services;
    }
}
