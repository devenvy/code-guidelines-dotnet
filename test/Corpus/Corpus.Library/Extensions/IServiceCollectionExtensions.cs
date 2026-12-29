// <copyright file="IServiceCollectionExtensions.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using Corpus.Library.Orders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Corpus.Library.Extensions
{
    /// <summary>
    /// Registers the library's services.
    /// </summary>
    public static class IServiceCollectionExtensions
    {
        /// <summary>
        /// Adds order handling with an in-memory store.
        /// </summary>
        /// <param name="services">The service collection.</param>
        /// <param name="configure">Changes the order limits.</param>
        /// <returns>The same service collection.</returns>
        public static IServiceCollection AddOrders(this IServiceCollection services, Action<OrderOptions>? configure = null)
        {
            ArgumentNullException.ThrowIfNull(services);

            var options = services.AddOptions<OrderOptions>();
            if (configure is not null)
            {
                options.Configure(configure);
            }

            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<IOrderStore, InMemoryOrderStore>();
            services.TryAddSingleton<OrderService>();
            return services;
        }
    }
}
