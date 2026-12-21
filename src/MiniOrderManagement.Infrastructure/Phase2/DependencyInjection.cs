using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniOrderManagement.Application;
using MiniOrderManagement.Application.Messaging;
using MiniOrderManagement.Application.Payments;
using MiniOrderManagement.Infrastructure.Messaging;
using MiniOrderManagement.Infrastructure.Payments;

namespace MiniOrderManagement.Infrastructure.Phase2;

public static class DependencyInjection
{
    public static IServiceCollection AddPhase2Infrastructure(this IServiceCollection services)
    {
        services.AddScoped<IOrderService, Phase2OrderService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();
        services.AddSingleton<IOrderCodeGenerator, OrderCodeGenerator>();

        services.AddSingleton<IPaymentStrategy>(provider => new LoggingPaymentStrategy(
            new CashOnDeliveryStrategy(),
            provider.GetRequiredService<ILogger<LoggingPaymentStrategy>>()
        ));
        services.AddSingleton<IPaymentStrategy>(provider => new LoggingPaymentStrategy(
            new BankTransferStrategy(),
            provider.GetRequiredService<ILogger<LoggingPaymentStrategy>>()
        ));
        services.AddSingleton<IPaymentStrategy>(provider => new LoggingPaymentStrategy(
            new EWalletStrategy(),
            provider.GetRequiredService<ILogger<LoggingPaymentStrategy>>()
        ));
        services.AddSingleton<IPaymentStrategyFactory, PaymentStrategyFactory>();
        return services;
    }
}
