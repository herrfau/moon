namespace MebelOrgApp.Models
{
    public class Product
    {
        public int ProductId { get; set; }
        public string Article { get; set; }
        public string ProductName { get; set; }
        public int UnitId { get; set; }
        public string UnitName { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public decimal Discount { get; set; }
        public string Description { get; set; }
        public string PhotoPath { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public int ManufacturerId { get; set; }
        public string ManufacturerName { get; set; }
        public int SupplierId { get; set; }
        public string SupplierName { get; set; }

        /// <summary>Цена с учётом скидки — то, что показывается как "новая цена".</summary>
        public decimal PriceWithDiscount => System.Math.Round(Price * (1 - Discount / 100m), 2);

        public bool HasDiscount => Discount > 0;
        public bool IsHighDiscount => Discount > 15m;   // фон #008080 по заданию
        public bool IsOutOfStock => StockQuantity <= 0; // серая строка по заданию
    }
}
