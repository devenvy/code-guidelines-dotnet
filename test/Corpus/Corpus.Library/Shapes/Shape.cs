// <copyright file="Shape.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;

namespace Corpus.Library.Shapes
{
    /// <summary>
    /// A flat shape.
    /// </summary>
    public abstract record Shape
    {
        /// <summary>
        /// Calculates the area of a shape.
        /// </summary>
        /// <param name="shape">The shape.</param>
        /// <returns>The area.</returns>
        public static double Area(Shape shape)
            => shape switch
            {
                Circle circle => Math.PI * circle.Radius * circle.Radius,
                Rectangle { Width: var width, Height: var height } => width * height,
                null => throw new ArgumentNullException(nameof(shape)),
                _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, "Unknown shape."),
            };
    }
}
