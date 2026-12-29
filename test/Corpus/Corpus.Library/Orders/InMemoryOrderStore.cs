// <copyright file="InMemoryOrderStore.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace Corpus.Library.Orders
{
    /// <summary>
    /// Keeps orders in memory.
    /// </summary>
    internal sealed class InMemoryOrderStore : IOrderStore
    {
        private readonly ConcurrentDictionary<int, Order> orders = new();

        /// <inheritdoc/>
        public Task SaveAsync(Order order, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(order);
            cancellationToken.ThrowIfCancellationRequested();

            this.orders[order.Id] = order;
            return Task.CompletedTask;
        }

        /// <inheritdoc/>
        public Task<Order?> FindAsync(int id, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(this.orders.TryGetValue(id, out var order) ? order : null);
        }
    }
}
