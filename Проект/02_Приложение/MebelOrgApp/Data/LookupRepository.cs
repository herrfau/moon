using System.Collections.Generic;
using System.Data;
using MebelOrgApp.Models;

namespace MebelOrgApp.Data
{
    /// <summary>Справочники для выпадающих списков в форме товара.</summary>
    public static class LookupRepository
    {
        public static List<Category> GetCategories()
        {
            var result = new List<Category>();
            DataTable table = DbHelper.ExecuteQuery("SELECT CategoryId, CategoryName FROM Categories ORDER BY CategoryName");
            foreach (DataRow row in table.Rows)
                result.Add(new Category { CategoryId = (int)row["CategoryId"], CategoryName = (string)row["CategoryName"] });
            return result;
        }

        public static List<Manufacturer> GetManufacturers()
        {
            var result = new List<Manufacturer>();
            DataTable table = DbHelper.ExecuteQuery("SELECT ManufacturerId, ManufacturerName FROM Manufacturers ORDER BY ManufacturerName");
            foreach (DataRow row in table.Rows)
                result.Add(new Manufacturer { ManufacturerId = (int)row["ManufacturerId"], ManufacturerName = (string)row["ManufacturerName"] });
            return result;
        }

        public static List<Supplier> GetSuppliers()
        {
            var result = new List<Supplier>();
            DataTable table = DbHelper.ExecuteQuery("SELECT SupplierId, SupplierName FROM Suppliers ORDER BY SupplierName");
            foreach (DataRow row in table.Rows)
                result.Add(new Supplier { SupplierId = (int)row["SupplierId"], SupplierName = (string)row["SupplierName"] });
            return result;
        }

        public static List<Unit> GetUnits()
        {
            var result = new List<Unit>();
            DataTable table = DbHelper.ExecuteQuery("SELECT UnitId, UnitName FROM Units ORDER BY UnitName");
            foreach (DataRow row in table.Rows)
                result.Add(new Unit { UnitId = (int)row["UnitId"], UnitName = (string)row["UnitName"] });
            return result;
        }

        /// <summary>Справочники для формы заказа.</summary>
        public static List<OrderStatus> GetOrderStatuses()
        {
            var result = new List<OrderStatus>();
            DataTable table = DbHelper.ExecuteQuery("SELECT OrderStatusId, StatusName FROM OrderStatuses ORDER BY OrderStatusId");
            foreach (DataRow row in table.Rows)
                result.Add(new OrderStatus { OrderStatusId = (int)row["OrderStatusId"], StatusName = (string)row["StatusName"] });
            return result;
        }

        public static List<PickupPoint> GetPickupPoints()
        {
            var result = new List<PickupPoint>();
            DataTable table = DbHelper.ExecuteQuery("SELECT PickupPointId, Address FROM PickupPoints ORDER BY Address");
            foreach (DataRow row in table.Rows)
                result.Add(new PickupPoint { PickupPointId = (int)row["PickupPointId"], Address = (string)row["Address"] });
            return result;
        }

        /// <summary>Только пользователи с ролью "Авторизированный клиент" — клиент в заказе всегда клиент, не сотрудник.</summary>
        public static List<User> GetClients()
        {
            var result = new List<User>();
            const string sql = @"
                SELECT u.UserId, u.FullName
                FROM Users u
                JOIN Roles r ON r.RoleId = u.RoleId
                WHERE r.RoleName = @RoleName
                ORDER BY u.FullName";
            var parameters = new Dictionary<string, object> { { "@RoleName", Role.AuthorizedClient } };
            DataTable table = DbHelper.ExecuteQuery(sql, parameters);
            foreach (DataRow row in table.Rows)
                result.Add(new User { UserId = (int)row["UserId"], FullName = (string)row["FullName"] });
            return result;
        }
    }
}
