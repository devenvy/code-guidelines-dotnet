// <copyright file="Rectangle.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

namespace Corpus.Library.Shapes
{
    /// <summary>
    /// A rectangle.
    /// </summary>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    public sealed record Rectangle(double Width, double Height) : Shape;
}
