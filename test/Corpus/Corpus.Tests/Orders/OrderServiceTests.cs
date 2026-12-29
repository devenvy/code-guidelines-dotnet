using System;
using System.Threading.Tasks;
using Corpus.Library.Orders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Corpus.Tests.Orders
{
    [TestClass]
    public sealed class OrderServiceTests
    {
        private static readonly DateTimeOffset Now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

        public TestContext TestContext { get; set; } = null!;

        [TestMethod]
        public void Validate_NoLines_IsEmpty()
        {
            var service = CreateService(new InMemoryOrderStore());

            Assert.AreEqual(OrderValidation.Empty, service.Validate(new Order(1, "Ada", [])));
        }

        [TestMethod]
        [DataRow(0, OrderValidation.InvalidQuantity)]
        [DataRow(1, OrderValidation.Valid)]
        [DataRow(1_000, OrderValidation.TotalTooHigh)]
        public void Validate_Quantity_DecidesResult(int quantity, OrderValidation expected)
        {
            var service = CreateService(new InMemoryOrderStore());

            Assert.AreEqual(expected, service.Validate(new Order(1, "Ada", [new OrderLine("SKU-1", quantity, 20m)])));
        }

        [TestMethod]
        public async Task PlaceAsync_ValidOrder_IsSavedWithPlacementTime()
        {
            var store = new InMemoryOrderStore();
            var service = CreateService(store);

            var result = await service.PlaceAsync(new Order(7, "Ada", [new OrderLine("SKU-1", 2, 5m)]), this.TestContext.CancellationToken);

            Assert.AreEqual(OrderValidation.Valid, result);
            var saved = await store.FindAsync(7, this.TestContext.CancellationToken);
            Assert.IsNotNull(saved);
            Assert.AreEqual(Now, saved.PlacedAt);
            Assert.AreEqual(10m, saved.Total);
        }

        private static OrderService CreateService(IOrderStore store)
            => new(store, new FixedTimeProvider(Now), Options.Create(new OrderOptions()), NullLogger<OrderService>.Instance);

        private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => now;
        }
    }
}
