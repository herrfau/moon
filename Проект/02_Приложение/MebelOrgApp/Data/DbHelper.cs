using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace MebelOrgApp.Data
{
    /// <summary>
    /// Единая точка доступа к БД через чистый ADO.NET (без EF).
    /// Соединение открывается и закрывается на каждый вызов (using) — без долгоживущего
    /// общего подключения на всё приложение.
    /// </summary>
    public static class DbHelper
    {
        // =====================================================================
        // НА ЭКЗАМЕНЕ ПРАВИТЬ ТОЛЬКО ЭТИ 4 СТРОКИ. Больше ничего в проекте трогать не нужно.
        //   Server   — имя/адрес сервера (то же, что вводится в SSMS в поле "Server name").
        //   Database — имя базы данных на экзаменационном сервере.
        //   UserId   — логин SQL Server Authentication.
        //   Password — пароль SQL Server Authentication.
        // После правки: Ctrl+Shift+B (пересобрать) -> F5 (запустить).
        // =====================================================================
        private const string Server = @"TIM\SQLEXPRESS";
        private const string Database = "mebelKing";
        private const string UserId = "test";
        private const string Password = "test";

        private static string ConnectionString =>
            $@"Server={Server};Database={Database};User Id={UserId};Password={Password};TrustServerCertificate=True;";

        private static SqlConnection CreateOpenConnection()
        {
            var connection = new SqlConnection(ConnectionString);
            connection.Open();
            return connection;
        }

        /// <summary>
        /// Открытое соединение для случаев, когда несколько команд должны выполниться
        /// в одной транзакции (например, шапка заказа + позиции заказа). Вызывающий код
        /// сам отвечает за Dispose (using) и за транзакцию.
        /// </summary>
        public static SqlConnection CreateOpenConnectionForTransaction() => CreateOpenConnection();

        private static void AddParameters(SqlCommand command, IDictionary<string, object> parameters)
        {
            if (parameters == null) return;
            foreach (var pair in parameters)
            {
                command.Parameters.AddWithValue(pair.Key, pair.Value ?? DBNull.Value);
            }
        }

        /// <summary>SELECT, возвращающий набор строк.</summary>
        public static DataTable ExecuteQuery(string sql, IDictionary<string, object> parameters = null)
        {
            using (var connection = CreateOpenConnection())
            using (var command = new SqlCommand(sql, connection))
            {
                AddParameters(command, parameters);
                using (var adapter = new SqlDataAdapter(command))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
        }

        /// <summary>INSERT/UPDATE/DELETE. Возвращает количество затронутых строк.</summary>
        public static int ExecuteNonQuery(string sql, IDictionary<string, object> parameters = null)
        {
            using (var connection = CreateOpenConnection())
            using (var command = new SqlCommand(sql, connection))
            {
                AddParameters(command, parameters);
                return command.ExecuteNonQuery();
            }
        }

        /// <summary>Запрос, возвращающий одно значение (например SCOPE_IDENTITY(), COUNT(*) и т.п.).</summary>
        public static object ExecuteScalar(string sql, IDictionary<string, object> parameters = null)
        {
            using (var connection = CreateOpenConnection())
            using (var command = new SqlCommand(sql, connection))
            {
                AddParameters(command, parameters);
                return command.ExecuteScalar();
            }
        }

        /// <summary>Быстрая проверка, что сервер/БД доступны (используется на старте и в обработке ошибок).</summary>
        public static bool CanConnect(out string errorMessage)
        {
            try
            {
                using (CreateOpenConnection()) { }
                errorMessage = null;
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }
}
