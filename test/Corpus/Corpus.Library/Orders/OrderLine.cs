// <copyright file="OrderLine.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

namespace Corpus.Library.Orders
{
    /// <summary>
    /// One item of an order.
    /// </summary>
    /// <param name="Sku">Stock keeping unit.</param>
    /// <param name="Quantity">How many were ordered.</param>
    /// <param name="Price">Unit price.</param>
    public sealed record OrderLine(string Sku, int Quantity, decimal Price);
}
