using Microsoft.Data.SqlClient;

namespace Proyecto_final
{
    public static class Conexion
    {
        private static readonly string cadena =
            @"Server=(localdb)\MSSQLLocalDB;Database=empleo_local;Trusted_Connection=True;TrustServerCertificate=True;";

        public static SqlConnection Obtener()
        {
            return new SqlConnection(cadena);
        }
    }
}