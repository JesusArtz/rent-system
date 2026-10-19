using System;
using System.Configuration;
using System.Data;
using Microsoft.Data.SqlClient;

namespace MachineryRentalSystem.Data
{
    /// <summary>
    /// Factoría centralizada de conexiones y ejecución parametrizada ADO.NET hacia MachineryRentalDB.
    /// </summary>
    public static class DatabaseConnectionFactory
    {
        private const string DefaultConnectionString =
            "Server=localhost;Database=MachineryRentalDB;Integrated Security=True;TrustServerCertificate=True;Application Name=MachineryRentalSystem;";

        public static string GetConnectionString()
        {
            try
            {
                var settings = ConfigurationManager.ConnectionStrings["MachineryRentalDB"];
                if (settings != null && !string.IsNullOrWhiteSpace(settings.ConnectionString))
                {
                    return settings.ConnectionString;
                }
            }
            catch
            {
                // Fallback seguro a la cadena local por defecto
            }
            return DefaultConnectionString;
        }

        public static SqlConnection CreateConnection()
        {
            return new SqlConnection(GetConnectionString());
        }

        public static DataTable ExecuteDataTable(string sqlOrSp, CommandType commandType = CommandType.Text, params SqlParameter[] parameters)
        {
            using var connection = CreateConnection();
            using var command = new SqlCommand(sqlOrSp, connection)
            {
                CommandType = commandType,
                CommandTimeout = 60
            };

            if (parameters != null && parameters.Length > 0)
            {
                command.Parameters.AddRange(parameters);
            }

            connection.Open();
            using var reader = command.ExecuteReader();
            var table = new DataTable();
            table.Load(reader);
            return table;
        }

        public static object? ExecuteScalar(string sqlOrSp, CommandType commandType = CommandType.Text, params SqlParameter[] parameters)
        {
            using var connection = CreateConnection();
            using var command = new SqlCommand(sqlOrSp, connection)
            {
                CommandType = commandType,
                CommandTimeout = 60
            };

            if (parameters != null && parameters.Length > 0)
            {
                command.Parameters.AddRange(parameters);
            }

            connection.Open();
            var result = command.ExecuteScalar();
            return result == DBNull.Value ? null : result;
        }

        public static int ExecuteNonQuery(string sqlOrSp, CommandType commandType = CommandType.Text, params SqlParameter[] parameters)
        {
            using var connection = CreateConnection();
            using var command = new SqlCommand(sqlOrSp, connection)
            {
                CommandType = commandType,
                CommandTimeout = 60
            };

            if (parameters != null && parameters.Length > 0)
            {
                command.Parameters.AddRange(parameters);
            }

            connection.Open();
            return command.ExecuteNonQuery();
        }

        public static SqlParameter CreateParam(string name, SqlDbType dbType, object? value)
        {
            return new SqlParameter(name, dbType)
            {
                Value = value ?? DBNull.Value
            };
        }
    }
}
