using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomainEvents;

public static class OrderingRegistration
{
    // The caller owns the connection: an in-memory SQLite database lives only while it stays open.
    public static IServiceCollection AddOrdering(this IServiceCollection services, DbConnection connection) =>
        services
            .AddDbContext<OrderingDbContext>(options => options.UseSqlite(connection))
            .AddScoped<DomainEventDispatcher>()
            .AddScoped<IDomainEventHandler<OrderPlaced>, ReserveStockOnOrderPlaced>();
}
