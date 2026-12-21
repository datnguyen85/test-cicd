using Microsoft.Extensions.DependencyInjection;
using MiniOrderManagement.Application.Payments;

namespace MiniOrderManagement.Infrastructure.Phase3;

public static class DependencyInjection
{
    public static IServiceCollection AddPhase3Infrastructure(this IServiceCollection services)
    {
        services.AddScoped<IOrderService, Phase3OrderService>();
        services.AddScoped<IPaymentService, Phase3PaymentService>();
        return services;
    }
}
