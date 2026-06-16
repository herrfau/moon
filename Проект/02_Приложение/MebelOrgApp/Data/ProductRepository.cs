using System.Collections.Generic;
using System.Data;
using MebelOrgApp.Models;

namespace MebelOrgApp.Data
{
    public static class ProductRepository
    {
        private const string SelectAllSql = @"
            SELECT p.ProductId, p.Article, p.ProductName, p.UnitId, u.UnitName,
                   p.Price, p.StockQuantity, p.Discount, p.Description, p.PhotoPath,
                   p.CategoryId, c.CategoryName,
                   p.ManufacturerId, m.ManufacturerName,
                   p.SupplierId, s.SupplierName
            FROM Products p
            JOIN Units u ON u.UnitId = p.UnitId
            JOIN Categories c ON c.CategoryId = p.CategoryId
            JOIN Manufacturers m ON m.ManufacturerId = p.ManufacturerId
            JOIN Suppliers s ON s.SupplierId = p.SupplierId";

        public static List<Product> GetAll()
        {
            DataTable table = DbHelper.ExecuteQuery(SelectAllSql);
            var result = new List<Product>(table.Rows.Count);
            foreach (DataRow row in table.Rows)
            {
                result.Add(MapRow(row));
            }
            return result;
        }

        private static Product MapRow(DataRow row)
        {
            return new Product
            {
                ProductId = (int)row["ProductId"],
                Article = (string)row["Article"],
                ProductName = (string)row["ProductName"],
                UnitId = (int)row["UnitId"],
                UnitName = (string)row["UnitName"],
                Price = (decimal)row["Price"],
                StockQuantity = (int)row["StockQuantity"],
                Discount = (decimal)row["Discount"],
                Description = row["Description"] == System.DBNull.Value ? null : (string)row["Description"],
                PhotoPath = row["PhotoPath"] == System.DBNull.Value ? null : (string)row["PhotoPath"],
                CategoryId = (int)row["CategoryId"],
                CategoryName = (string)row["CategoryName"],
                ManufacturerId = (int)row["ManufacturerId"],
                ManufacturerName = (string)row["ManufacturerName"],
                SupplierId = (int)row["SupplierId"],
                SupplierName = (string)row["SupplierName"]
            };
        }

        /// <summary>Есть ли хотя бы одна позиция заказа, ссылающаяся на товар — запрет удаления по заданию.</summary>
        public static bool IsReferencedInOrders(int productId)
        {
            const string sql = "SELECT COUNT(*) FROM OrderItems WHERE ProductId = @productId";
            var parameters = new Dictionary<string, object> { { "@productId", productId } };
            object result = DbHelper.ExecuteScalar(sql, parameters);
            return (int)result > 0;
        }

        public static int GetNextArticleHint()
        {
            // Не используется для PK (PK — IDENTITY), оставлено как пример для подсказки следующего номера в UI при необходимости.
            const string sql = "SELECT ISNULL(MAX(ProductId), 0) + 1 FROM Products";
            object result = DbHelper.ExecuteScalar(sql);
            return (int)result;
        }

        public static void Insert(Product p)
        {
            const string sql = @"
                INSERT INTO Products (Article, ProductName, UnitId, Price, StockQuantity, Discount, Description, PhotoPath, CategoryId, ManufacturerId, SupplierId)
                VALUES (@Article, @ProductName, @UnitId, @Price, @StockQuantity, @Discount, @Description, @PhotoPath, @CategoryId, @ManufacturerId, @SupplierId)";
            DbHelper.ExecuteNonQuery(sql, ToParameters(p));
        }

        public static void Update(Product p)
        {
            const string sql = @"
                UPDATE Products SET
                    Article = @Article, ProductName = @ProductName, UnitId = @UnitId,
                    Price = @Price, StockQuantity = @StockQuantity, Discount = @Discount,
                    Description = @Description, PhotoPath = @PhotoPath,
                    CategoryId = @CategoryId, ManufacturerId = @ManufacturerId, SupplierId = @SupplierId
                WHERE ProductId = @ProductId";
            var parameters = ToParameters(p);
            parameters["@ProductId"] = p.ProductId;
            DbHelper.ExecuteNonQuery(sql, parameters);
        }

        public static void Delete(int productId)
        {
            const string sql = "DELETE FROM Products WHERE ProductId = @ProductId";
            DbHelper.ExecuteNonQuery(sql, new Dictionary<string, object> { { "@ProductId", productId } });
        }

        private static Dictionary<string, object> ToParameters(Product p)
        {
            return new Dictionary<string, object>
            {
                { "@Article", p.Article },
                { "@ProductName", p.ProductName },
                { "@UnitId", p.UnitId },
                { "@Price", p.Price },
                { "@StockQuantity", p.StockQuantity },
                { "@Discount", p.Discount },
                { "@Description", p.Description },
                { "@PhotoPath", p.PhotoPath },
                { "@CategoryId", p.CategoryId },
                { "@ManufacturerId", p.ManufacturerId },
                { "@SupplierId", p.SupplierId }
            };
        }
    }
}
