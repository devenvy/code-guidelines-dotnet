// <copyright file="Circle.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

namespace Corpus.Library.Shapes
{
    /// <summary>
    /// A circle.
    /// </summary>
    /// <param name="Radius">The radius.</param>
    public sealed record Circle(double Radius) : Shape;
}
