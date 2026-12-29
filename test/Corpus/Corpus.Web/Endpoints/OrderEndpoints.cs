// <copyright file="OrderEndpoints.cs" company="DevEnvy">
// Copyright (c) DevEnvy.
// </copyright>

using System;
using System.Threading;
using System.Threading.Tasks;
using Corpus.Library.Orders;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Corpus.Web.Endpoints
{
    /// <summary>
    /// HTTP endpoints for orders.
    /// </summary>
    public static class OrderEndpoints
    {
        /// <summary>
        /// Maps the order endpoints under <c language="http">/orders</c>.
        /// </summary>
        /// <param name="endpoints">The route builder.</param>
        /// <returns>The same route builder.</returns>
        public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
        {
            ArgumentNullException.ThrowIfNull(endpoints);

            var group = endpoints.MapGroup("/orders");
            group.MapGet("/{id:int}", GetAsync);
            group.MapPost("/", PlaceAsync);
            return endpoints;
        }

        private static async Task<Results<Ok<Order>, NotFound>> GetAsync(int id, IOrderStore store, CancellationToken cancellationToken)
        {
            var order = await store.FindAsync(id, cancellationToken).ConfigureAwait(false);
            return order is null ? TypedResults.NotFound() : TypedResults.Ok(order);
        }

        private static async Task<Results<Created<Order>, BadRequest<string>>> PlaceAsync(Order order, OrderService service, CancellationToken cancellationToken)
        {
            var validation = await service.PlaceAsync(order, cancellationToken).ConfigureAwait(false);
            return validation == OrderValidation.Valid
                ? TypedResults.Created($"/orders/{order.Id}", order)
                : TypedResults.BadRequest(validation.ToString());
        }
    }
}
