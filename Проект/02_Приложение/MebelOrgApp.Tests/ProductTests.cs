using MebelOrgApp.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MebelOrgApp.Tests
{
    // Юнит-тесты не входят в требования задания (проверено по тексту В5_БУ.pdf и Прил_1) —
    // добавлены дополнительно, по отдельной просьбе. Цель — вычисляемые свойства Product:
    // они "чистые" (без обращения к БД/UI), что делает их единственным разумным объектом
    // юнит-тестирования в этом проекте.
    [TestClass]
    public class ProductTests
    {
        [TestMethod]
        public void PriceWithDiscount_NoDiscount_EqualsPrice()
        {
            var product = new Product { Price = 1000m, Discount = 0m };

            Assert.AreEqual(1000m, product.PriceWithDiscount);
        }

        [TestMethod]
        public void PriceWithDiscount_WithDiscount_CalculatesCorrectly()
        {
            // 2000 руб. при скидке 15% -> 1700 руб.
            var product = new Product { Price = 2000m, Discount = 15m };

            Assert.AreEqual(1700m, product.PriceWithDiscount);
        }

        [TestMethod]
        public void HasDiscount_ReturnsTrue_WhenDiscountIsPositive()
        {
            var product = new Product { Discount = 5m };

            Assert.IsTrue(product.HasDiscount);
        }

        [TestMethod]
        public void IsHighDiscount_ReturnsFalse_WhenDiscountIsExactlyThreshold()
        {
            // По заданию подсветка фона #008080 — при скидке СВЫШЕ 15%, не включая 15% (Discount > 15m).
            var product = new Product { Discount = 15m };

            Assert.IsFalse(product.IsHighDiscount);
        }

        [TestMethod]
        public void IsOutOfStock_ReturnsTrue_WhenStockQuantityIsZeroOrLess()
        {
            var product = new Product { StockQuantity = 0 };

            Assert.IsTrue(product.IsOutOfStock);
        }
    }
}
