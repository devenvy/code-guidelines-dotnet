// <copyright file="Program.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using Corpus.Library.Extensions;
using Corpus.Library.Orders;
using Corpus.Web.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Corpus.Web
{
    /// <summary>
    /// Entry point of the web app.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Builds and runs the app.
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddOrders(static options => options.MaximumLines = 20);
            builder.Services.AddOptions<OrderOptions>().BindConfiguration(OrderOptions.SectionName);

            var app = builder.Build();
            app.MapOrderEndpoints();
            app.Run();
        }
    }
}
