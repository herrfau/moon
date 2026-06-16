using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using MebelOrgApp.Models;

namespace MebelOrgApp.Data
{
    /// <summary>
    /// Доступ к заказам через чистый ADO.NET. Шапка заказа (Orders) и позиции (OrderItems)
    /// сохраняются/удаляются одной транзакцией, чтобы не оставить заказ без позиций
    /// при сбое посередине операции.
    /// </summary>
    public static class OrderRepository
    {
        private const string SelectAllSql = @"
            SELECT o.OrderId, o.OrderDate, o.DeliveryDate, o.PickupCode, o.OrderStatusId, os.StatusName,
                   o.ClientId, u.FullName AS ClientFullName, o.PickupPointId, pp.Address AS PickupAddress
            FROM Orders o
            JOIN OrderStatuses os ON os.OrderStatusId = o.OrderStatusId
            JOIN Users u          ON u.UserId         = o.ClientId
            JOIN PickupPoints pp  ON pp.PickupPointId = o.PickupPointId
            ORDER BY o.OrderId DESC";

        public static List<Order> GetAll()
        {
            DataTable table = DbHelper.ExecuteQuery(SelectAllSql);
            var result = new List<Order>(table.Rows.Count);
            foreach (DataRow row in table.Rows)
                result.Add(MapRow(row));
            return result;
        }

        private static Order MapRow(DataRow row)
        {
            return new Order
            {
                OrderId = (int)row["OrderId"],
                OrderDate = (System.DateTime)row["OrderDate"],
                DeliveryDate = (System.DateTime)row["DeliveryDate"],
                PickupCode = (int)row["PickupCode"],
                OrderStatusId = (int)row["OrderStatusId"],
                StatusName = (string)row["StatusName"],
                ClientId = (int)row["ClientId"],
                ClientFullName = (string)row["ClientFullName"],
                PickupPointId = (int)row["PickupPointId"],
                PickupAddress = (string)row["PickupAddress"]
            };
        }

        /// <summary>Позиции конкретного заказа (товар + количество).</summary>
        public static List<OrderItem> GetItems(int orderId)
        {
            const string sql = @"
                SELECT oi.OrderItemId, oi.OrderId, oi.ProductId, p.ProductName, p.Article, oi.Quantity
                FROM OrderItems oi
                JOIN Products p ON p.ProductId = oi.ProductId
                WHERE oi.OrderId = @OrderId
                ORDER BY oi.OrderItemId";
            var parameters = new Dictionary<string, object> { { "@OrderId", orderId } };
            DataTable table = DbHelper.ExecuteQuery(sql, parameters);

            var result = new List<OrderItem>(table.Rows.Count);
            foreach (DataRow row in table.Rows)
            {
                result.Add(new OrderItem
                {
                    OrderItemId = (int)row["OrderItemId"],
                    OrderId = (int)row["OrderId"],
                    ProductId = (int)row["ProductId"],
                    ProductName = (string)row["ProductName"],
                    Article = (string)row["Article"],
                    Quantity = (int)row["Quantity"]
                });
            }
            return result;
        }

        public static void Insert(Order order, List<OrderItem> items)
        {
            using (var connection = DbHelper.CreateOpenConnectionForTransaction())
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    int orderId = InsertHeader(connection, transaction, order);
                    InsertItems(connection, transaction, orderId, items);
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public static void Update(Order order, List<OrderItem> items)
        {
            using (var connection = DbHelper.CreateOpenConnectionForTransaction())
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    UpdateHeader(connection, transaction, order);
                    DeleteItemsByOrder(connection, transaction, order.OrderId);
                    InsertItems(connection, transaction, order.OrderId, items);
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public static void Delete(int orderId)
        {
            using (var connection = DbHelper.CreateOpenConnectionForTransaction())
            using (var transaction = connection.BeginTransaction())
            {
                try
                {
                    DeleteItemsByOrder(connection, transaction, orderId);
                    using (var command = new SqlCommand("DELETE FROM Orders WHERE OrderId = @OrderId", connection, transaction))
                    {
                        command.Parameters.AddWithValue("@OrderId", orderId);
                        command.ExecuteNonQuery();
                    }
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        private static int InsertHeader(SqlConnection connection, SqlTransaction transaction, Order order)
        {
            const string sql = @"
                INSERT INTO Orders (OrderDate, DeliveryDate, PickupCode, OrderStatusId, ClientId, PickupPointId)
                VALUES (@OrderDate, @DeliveryDate, @PickupCode, @OrderStatusId, @ClientId, @PickupPointId);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                AddHeaderParameters(command, order);
                return (int)command.ExecuteScalar();
            }
        }

        private static void UpdateHeader(SqlConnection connection, SqlTransaction transaction, Order order)
        {
            const string sql = @"
                UPDATE Orders SET
                    OrderDate = @OrderDate, DeliveryDate = @DeliveryDate, PickupCode = @PickupCode,
                    OrderStatusId = @OrderStatusId, ClientId = @ClientId, PickupPointId = @PickupPointId
                WHERE OrderId = @OrderId";
            using (var command = new SqlCommand(sql, connection, transaction))
            {
                AddHeaderParameters(command, order);
                command.Parameters.AddWithValue("@OrderId", order.OrderId);
                command.ExecuteNonQuery();
            }
        }

        private static void AddHeaderParameters(SqlCommand command, Order order)
        {
            command.Parameters.AddWithValue("@OrderDate", order.OrderDate);
            command.Parameters.AddWithValue("@DeliveryDate", order.DeliveryDate);
            command.Parameters.AddWithValue("@PickupCode", order.PickupCode);
            command.Parameters.AddWithValue("@OrderStatusId", order.OrderStatusId);
            command.Parameters.AddWithValue("@ClientId", order.ClientId);
            command.Parameters.AddWithValue("@PickupPointId", order.PickupPointId);
        }

        private static void DeleteItemsByOrder(SqlConnection connection, SqlTransaction transaction, int orderId)
        {
            using (var command = new SqlCommand("DELETE FROM OrderItems WHERE OrderId = @OrderId", connection, transaction))
            {
                command.Parameters.AddWithValue("@OrderId", orderId);
                command.ExecuteNonQuery();
            }
        }

        private static void InsertItems(SqlConnection connection, SqlTransaction transaction, int orderId, List<OrderItem> items)
        {
            const string sql = "INSERT INTO OrderItems (OrderId, ProductId, Quantity) VALUES (@OrderId, @ProductId, @Quantity)";
            foreach (var item in items)
            {
                using (var command = new SqlCommand(sql, connection, transaction))
                {
                    command.Parameters.AddWithValue("@OrderId", orderId);
                    command.Parameters.AddWithValue("@ProductId", item.ProductId);
                    command.Parameters.AddWithValue("@Quantity", item.Quantity);
                    command.ExecuteNonQuery();
                }
            }
        }
    }
}
