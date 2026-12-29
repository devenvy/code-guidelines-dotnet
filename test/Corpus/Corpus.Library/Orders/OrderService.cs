// <copyright file="OrderService.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Corpus.Library.Logging.Orders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Corpus.Library.Orders
{
    /// <summary>
    /// Validates and places orders.
    /// </summary>
    public sealed class OrderService
    {
        private readonly IOrderStore store;
        private readonly TimeProvider timeProvider;
        private readonly ILogger<OrderService> logger;
        private readonly OrderOptions options;

        /// <summary>
        /// Initializes a new instance of the <see cref="OrderService"/> class.
        /// </summary>
        /// <param name="store">Where orders are saved.</param>
        /// <param name="timeProvider">Supplies the placement time.</param>
        /// <param name="options">Order limits.</param>
        /// <param name="logger">Logger.</param>
        public OrderService(IOrderStore store, TimeProvider timeProvider, IOptions<OrderOptions> options, ILogger<OrderService> logger)
        {
            ArgumentNullException.ThrowIfNull(options);

            this.store = store;
            this.timeProvider = timeProvider;
            this.options = options.Value;
            this.logger = logger;
        }

        /// <summary>
        /// Checks an order against the limits.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <returns>The first problem found, or <see cref="OrderValidation.Valid"/>.</returns>
        public OrderValidation Validate(Order order)
        {
            ArgumentNullException.ThrowIfNull(order);

            return order switch
            {
                { Lines.Count: 0 } => OrderValidation.Empty,
                _ when order.Lines.Count > this.options.MaximumLines => OrderValidation.TooManyLines,
                _ when order.Lines.Any(static line => line.Quantity < 1) => OrderValidation.InvalidQuantity,
                _ when order.Total > this.options.MaximumTotal => OrderValidation.TotalTooHigh,
                _ => OrderValidation.Valid,
            };
        }

        /// <summary>
        /// Validates an order and saves it with the current time.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <param name="cancellationToken">Cancels the save.</param>
        /// <returns>The validation result; the order is saved only when it is valid.</returns>
        public async Task<OrderValidation> PlaceAsync(Order order, CancellationToken cancellationToken)
        {
            var validation = this.Validate(order);
            if (validation != OrderValidation.Valid)
            {
                this.logger.LogOrderRejected(order.Id, validation);
                return validation;
            }

            var placed = order with { PlacedAt = this.timeProvider.GetUtcNow() };
            await this.store.SaveAsync(placed, cancellationToken).ConfigureAwait(false);
            this.logger.LogOrderPlaced(placed.Id, placed.Total);
            return validation;
        }
    }
}
