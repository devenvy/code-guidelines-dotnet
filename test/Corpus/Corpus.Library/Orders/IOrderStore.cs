// <copyright file="IOrderStore.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System.Threading;
using System.Threading.Tasks;

namespace Corpus.Library.Orders
{
    /// <summary>
    /// Persists orders.
    /// </summary>
    public interface IOrderStore
    {
        /// <summary>
        /// Saves an order.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <param name="cancellationToken">Cancels the save.</param>
        /// <returns>A task that completes when the order is saved.</returns>
        Task SaveAsync(Order order, CancellationToken cancellationToken);

        /// <summary>
        /// Finds an order.
        /// </summary>
        /// <param name="id">Order number.</param>
        /// <param name="cancellationToken">Cancels the lookup.</param>
        /// <returns>The order, or null when there is none.</returns>
        Task<Order?> FindAsync(int id, CancellationToken cancellationToken);
    }
}
