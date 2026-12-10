using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EmpleoLocalApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmpleosController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public EmpleosController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet]
    public IActionResult Get(string? texto, string? departamento)
    {
        string? conexion = _configuration.GetConnectionString("ConexionSQL");

        if (string.IsNullOrEmpty(conexion))
            return StatusCode(500, "No se encontró la conexión a SQL Server.");

        var empleos = new List<object>();

        using (SqlConnection cn = new SqlConnection(conexion))
        {
            string consulta = @"
                SELECT
                    o.id_oferta AS Id,
                    o.titulo AS Titulo,
                    c.nombre AS Lugar,
                    c.provincia AS Departamento
                FROM ofertas o
                INNER JOIN empresas e
                    ON o.id_empresa = e.id_empresa
                INNER JOIN categorias ca
                    ON o.id_categoria = ca.id_categoria
                INNER JOIN ciudades c
                    ON o.id_ciudad = c.id_ciudad
                WHERE o.estado = 'Abierta'
                  AND (@texto IS NULL OR o.titulo LIKE '%' + @texto + '%')
                  AND (@departamento IS NULL OR c.provincia = @departamento)
                ORDER BY o.fecha_publicacion DESC;";

            using (SqlCommand cmd = new SqlCommand(consulta, cn))
            {
                cmd.Parameters.Add("@texto", SqlDbType.NVarChar, 120)
                    .Value = string.IsNullOrWhiteSpace(texto)
                    ? DBNull.Value : texto.Trim();

                cmd.Parameters.Add("@departamento", SqlDbType.NVarChar, 80)
                    .Value = string.IsNullOrWhiteSpace(departamento)
                    ? DBNull.Value : departamento.Trim();

                cn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        empleos.Add(new
                        {
                            Id = reader["Id"],
                            Titulo = reader["Titulo"].ToString(),
                            Lugar = reader["Lugar"].ToString(),
                            Departamento = reader["Departamento"].ToString()
                        });
                    }
                }
            }
        }

        return Ok(empleos);
    }
}