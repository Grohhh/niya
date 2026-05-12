using Npgsql;

namespace WarehouseApp
{
    // Централизованное подключение к PostgreSQL
    public class DatabaseConnection
    {
        private readonly string connectionString =
            "Server=localhost;Port=5432;Database=warehouse_db;User Id=postgres;Password=12345;";

        public NpgsqlConnection GetConnection()
        {
            return new NpgsqlConnection(connectionString);
        }
    }
}
