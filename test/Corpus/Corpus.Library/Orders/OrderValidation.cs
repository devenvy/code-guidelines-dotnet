// <copyright file="OrderValidation.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

namespace Corpus.Library.Orders
{
    /// <summary>
    /// Why an order was rejected.
    /// </summary>
    public enum OrderValidation
    {
        /// <summary>
        /// The order is valid.
        /// </summary>
        Valid,

        /// <summary>
        /// The order has no lines.
        /// </summary>
        Empty,

        /// <summary>
        /// The order has more lines than allowed.
        /// </summary>
        TooManyLines,

        /// <summary>
        /// The order total is above the limit.
        /// </summary>
        TotalTooHigh,

        /// <summary>
        /// A line has a quantity below one.
        /// </summary>
        InvalidQuantity,
    }
}
