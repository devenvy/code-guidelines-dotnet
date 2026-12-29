// <copyright file="Order.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Collections.Generic;

namespace Corpus.Library.Orders
{
    /// <summary>
    /// A customer order.
    /// </summary>
    /// <param name="Id">Order number.</param>
    /// <param name="Customer">Customer name.</param>
    /// <param name="Lines">Ordered items.</param>
    public sealed record Order(int Id, string Customer, IReadOnlyList<OrderLine> Lines)
    {
        /// <summary>
        /// Gets the order total.
        /// </summary>
        public decimal Total
        {
            get
            {
                var total = 0m;
                foreach (var line in this.Lines)
                {
                    total += line.Price * line.Quantity;
                }

                return total;
            }
        }

        /// <summary>
        /// Gets when the order was placed.
        /// </summary>
        public DateTimeOffset PlacedAt { get; init; }
    }
}
