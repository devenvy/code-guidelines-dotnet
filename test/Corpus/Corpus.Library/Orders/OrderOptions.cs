// <copyright file="OrderOptions.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

namespace Corpus.Library.Orders
{
    /// <summary>
    /// Settings for <see cref="OrderService"/>.
    /// </summary>
    public sealed class OrderOptions
    {
        /// <summary>
        /// The configuration section these options bind to.
        /// </summary>
        public const string SectionName = "Orders";

        /// <summary>
        /// Gets or sets the largest total an order may have.
        /// </summary>
        public decimal MaximumTotal { get; set; } = 10_000m;

        /// <summary>
        /// Gets or sets the largest number of lines an order may have.
        /// </summary>
        public int MaximumLines { get; set; } = 50;
    }
}
