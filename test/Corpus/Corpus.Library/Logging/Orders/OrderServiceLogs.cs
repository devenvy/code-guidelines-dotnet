// <copyright file="OrderServiceLogs.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using Corpus.Library.Orders;
using Microsoft.Extensions.Logging;

namespace Corpus.Library.Logging.Orders
{
    /// <summary>
    /// Log messages of <see cref="OrderService"/>.
    /// </summary>
    internal static partial class OrderServiceLogs
    {
        /// <summary>
        /// An order was saved.
        /// </summary>
        /// <param name="logger"><see cref="ILogger"/>.</param>
        /// <param name="orderId">Order number.</param>
        /// <param name="total">Order total.</param>
        [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} placed, total {Total}")]
        internal static partial void LogOrderPlaced(this ILogger logger, int orderId, decimal total);

        /// <summary>
        /// An order failed validation.
        /// </summary>
        /// <param name="logger"><see cref="ILogger"/>.</param>
        /// <param name="orderId">Order number.</param>
        /// <param name="reason">Why it was rejected.</param>
        [LoggerMessage(Level = LogLevel.Warning, Message = "Order {OrderId} rejected: {Reason}")]
        internal static partial void LogOrderRejected(this ILogger logger, int orderId, OrderValidation reason);
    }
}
