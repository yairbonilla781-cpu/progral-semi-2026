using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace EmpleoLocalApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReportesController : ControllerBase
    {
        private readonly string _cn;

        public ReportesController(IConfiguration config)
        {
            _cn = config.GetConnectionString("ConexionSQL")!;
        }

        private List<Dictionary<string, object>> EjecutarConsulta(string sql, params SqlParameter[] parametros)
        {
            var resultado = new List<Dictionary<string, object>>();
            using SqlConnection cn = new(_cn);
            using SqlCommand cmd = new(sql, cn);
            if (parametros != null) cmd.Parameters.AddRange(parametros);
            cn.Open();
            using SqlDataReader dr = cmd.ExecuteReader();
            while (dr.Read())
            {
                var fila = new Dictionary<string, object>();
                for (int i = 0; i < dr.FieldCount; i++)
                {
                    fila[dr.GetName(i)] = dr.IsDBNull(i) ? "" : dr.GetValue(i);
                }
                resultado.Add(fila);
            }
            return resultado;
        }

        // 4 REPORTES BÁSICOS

        // 1. Catálogo de Ciudades y Departamentos
        [HttpGet("1-ciudades")]
        public IActionResult Rep1() =>
            Ok(EjecutarConsulta("SELECT id_ciudad AS ID, nombre AS Ciudad, provincia AS Departamento FROM ciudades ORDER BY provincia, nombre"));

        // 2. Listado General de Usuarios
        [HttpGet("2-usuarios")]
        public IActionResult Rep2() =>
            Ok(EjecutarConsulta("SELECT id_usuario AS ID, nombre AS Nombre, correo AS Correo, rol AS Rol FROM usuarios"));

        // 3. Listado de Empresas Registradas
        [HttpGet("3-empresas")]
        public IActionResult Rep3() =>
            Ok(EjecutarConsulta("SELECT id_empresa AS ID, nombre AS Empresa, telefono AS Telefono, correo AS Correo FROM empresas"));

        // 4. Ofertas de Empleo por Estado
        [HttpGet("4-ofertas-estado")]
        public IActionResult Rep4(string estado = "Abierta") =>
            Ok(EjecutarConsulta(
                "SELECT id_oferta AS ID, titulo AS Puesto, salario AS Salario, estado AS Estado, fecha_publicacion AS Fecha FROM ofertas WHERE estado = @estado",
                new SqlParameter("@estado", estado)));

        //  6 REPORTES AVANZADOS 

        // 5. Ofertas Detalladas (INNER JOIN de 3 tablas: Ofertas + Empresas + Ciudades)
        [HttpGet("5-ofertas-detalladas")]
        public IActionResult Rep5() =>
            Ok(EjecutarConsulta(@"
                SELECT o.id_oferta AS ID, o.titulo AS Puesto, e.nombre AS Empresa,
                       c.nombre AS Ciudad, c.provincia AS Departamento, o.salario AS Salario
                FROM ofertas o
                INNER JOIN empresas e ON o.id_empresa = e.id_empresa
                INNER JOIN ciudades c ON o.id_ciudad = c.id_ciudad"));

        // 6. Ofertas Publicadas por Rango de Fechas (BETWEEN + JOIN)
        [HttpGet("6-ofertas-fechas")]
        public IActionResult Rep6(DateTime? inicio, DateTime? fin)
        {
            var fInicio = inicio ?? DateTime.Now.AddMonths(-6);
            var fFin = fin ?? DateTime.Now.AddDays(1);
            return Ok(EjecutarConsulta(@"
                SELECT o.titulo AS Puesto, e.nombre AS Empresa, c.provincia AS Departamento,
                       CONVERT(varchar, o.fecha_publicacion, 23) AS Fecha
                FROM ofertas o
                INNER JOIN empresas e ON o.id_empresa = e.id_empresa
                INNER JOIN ciudades c ON o.id_ciudad = c.id_ciudad
                WHERE o.fecha_publicacion BETWEEN @inicio AND @fin
                ORDER BY o.fecha_publicacion DESC",
                new SqlParameter("@inicio", fInicio),
                new SqlParameter("@fin", fFin)));
        }

        // 7. Historial Completo de Postulaciones (INNER JOIN de 4 tablas)
        [HttpGet("7-postulaciones")]
        public IActionResult Rep7() =>
            Ok(EjecutarConsulta(@"
                SELECT p.id_postulacion AS ID, u.nombre AS Candidato, o.titulo AS Oferta,
                       e.nombre AS Empresa, p.estado AS Estado,
                       CONVERT(varchar, p.fecha_postulacion, 23) AS Fecha
                FROM postulaciones p
                INNER JOIN usuarios u ON p.id_usuario = u.id_usuario
                INNER JOIN ofertas o ON p.id_oferta = o.id_oferta
                INNER JOIN empresas e ON o.id_empresa = e.id_empresa"));

        // 8. Cantidad de Postulantes por Oferta (GROUP BY + COUNT)
        [HttpGet("8-conteo-postulantes")]
        public IActionResult Rep8() =>
            Ok(EjecutarConsulta(@"
                SELECT o.titulo AS Oferta, e.nombre AS Empresa, COUNT(p.id_postulacion) AS Total_Postulantes
                FROM ofertas o
                INNER JOIN empresas e ON o.id_empresa = e.id_empresa
                LEFT JOIN postulaciones p ON o.id_oferta = p.id_oferta
                GROUP BY o.titulo, e.nombre
                ORDER BY Total_Postulantes DESC"));

        // 9. Ranking de Empresas con Más Ofertas Publicadas (GROUP BY + COUNT)
        [HttpGet("9-ranking-empresas")]
        public IActionResult Rep9() =>
            Ok(EjecutarConsulta(@"
                SELECT e.nombre AS Empresa, COUNT(o.id_oferta) AS Ofertas_Publicadas,
                       ISNULL(AVG(o.salario), 0) AS Salario_Promedio
                FROM empresas e
                LEFT JOIN ofertas o ON e.id_empresa = o.id_empresa
                GROUP BY e.nombre
                ORDER BY Ofertas_Publicadas DESC"));

        // 10. Ofertas y Postulaciones Filtradas por Departamento (4 tablas + filtro)
        [HttpGet("10-por-departamento")]
        public IActionResult Rep10(string departamento = "San Salvador") =>
            Ok(EjecutarConsulta(@"
                SELECT c.provincia AS Departamento, c.nombre AS Ciudad, o.titulo AS Oferta,
                       e.nombre AS Empresa, COUNT(p.id_postulacion) AS Postulantes
                FROM ofertas o
                INNER JOIN ciudades c ON o.id_ciudad = c.id_ciudad
                INNER JOIN empresas e ON o.id_empresa = e.id_empresa
                LEFT JOIN postulaciones p ON o.id_oferta = p.id_oferta
                WHERE c.provincia = @dep
                GROUP BY c.provincia, c.nombre, o.titulo, e.nombre",
                new SqlParameter("@dep", departamento)));
    }
}