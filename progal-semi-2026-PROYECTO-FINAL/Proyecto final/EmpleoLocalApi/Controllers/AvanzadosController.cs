using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace EmpleoLocalApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AvanzadosController : ControllerBase
{
    private readonly IConfiguration _config;
    public AvanzadosController(IConfiguration config) { _config = config; }

    private List<Dictionary<string, object?>> Consultar(string sql, int? id = null)
    {
        var lista = new List<Dictionary<string, object?>>();
        using var cn = new SqlConnection(_config.GetConnectionString("ConexionSQL"));
        using var cmd = new SqlCommand(sql, cn);
        if (id != null) cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
        cn.Open();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            var fila = new Dictionary<string, object?>();
            for (int i = 0; i < r.FieldCount; i++)
            {
                object? v = r.GetValue(i);
                if (v == DBNull.Value) v = null;
                else if (v is DateTime d) v = d.ToString("dd/MM/yyyy");
                fila[r.GetName(i)] = v;
            }
            lista.Add(fila);
        }
        return lista;
    }

    // ---------- Listas para los desplegables ----------
    [HttpGet("ofertas-lista")]
    public IActionResult OfertasLista()
    {
        try { return Ok(Consultar("SELECT id_oferta AS id, titulo AS nombre FROM ofertas ORDER BY titulo")); }
        catch (Exception ex) { return StatusCode(500, "Error: " + ex.Message); }
    }

    [HttpGet("candidatos-lista")]
    public IActionResult CandidatosLista()
    {
        try { return Ok(Consultar("SELECT id_candidato AS id, nombre + ' ' + apellido AS nombre FROM candidatos ORDER BY nombre")); }
        catch (Exception ex) { return StatusCode(500, "Error: " + ex.Message); }
    }

    [HttpGet("empresas-lista")]
    public IActionResult EmpresasLista()
    {
        try { return Ok(Consultar("SELECT id_empresa AS id, nombre FROM empresas ORDER BY nombre")); }
        catch (Exception ex) { return StatusCode(500, "Error: " + ex.Message); }
    }

    // ---------- FORMULARIO 1: oferta + empresa + categoria + ciudad + postulaciones + candidatos ----------
    [HttpGet("oferta/{id}")]
    public IActionResult Oferta(int id)
    {
        var p = Consultar(@"
            SELECT o.id_oferta AS id, o.titulo, o.descripcion, o.salario, o.jornada, o.estado,
                   e.nombre AS empresa, ca.nombre AS categoria, c.nombre AS ciudad
            FROM ofertas o
            JOIN empresas e    ON o.id_empresa = e.id_empresa
            JOIN categorias ca ON o.id_categoria = ca.id_categoria
            JOIN ciudades c    ON o.id_ciudad = c.id_ciudad
            WHERE o.id_oferta = @id", id);
        if (p.Count == 0) return NotFound();

        var d = Consultar(@"
            SELECT p.id_postulacion AS id, ca.nombre + ' ' + ca.apellido AS nombre,
                   ca.correo, ca.profesion, p.fecha_postulacion AS fecha, p.estado
            FROM postulaciones p
            JOIN candidatos ca ON p.id_candidato = ca.id_candidato
            WHERE p.id_oferta = @id
            ORDER BY p.fecha_postulacion DESC", id);

        return Ok(new { principal = p[0], detalle = d });
    }

    // ---------- FORMULARIO 2: candidato + ciudad + postulaciones + ofertas + empresas ----------
    [HttpGet("candidato/{id}")]
    public IActionResult Candidato(int id)
    {
        var p = Consultar(@"
            SELECT c.id_candidato AS id, c.nombre + ' ' + c.apellido AS nombre, c.cedula,
                   c.telefono, c.correo, c.profesion, c.fecha_registro AS registro, ci.nombre AS ciudad
            FROM candidatos c
            JOIN ciudades ci ON c.id_ciudad = ci.id_ciudad
            WHERE c.id_candidato = @id", id);
        if (p.Count == 0) return NotFound();

        var d = Consultar(@"
            SELECT p.id_postulacion AS id, o.titulo, e.nombre AS empresa, o.salario,
                   p.fecha_postulacion AS fecha, p.estado
            FROM postulaciones p
            JOIN ofertas o  ON p.id_oferta = o.id_oferta
            JOIN empresas e ON o.id_empresa = e.id_empresa
            WHERE p.id_candidato = @id
            ORDER BY p.fecha_postulacion DESC", id);

        return Ok(new { principal = p[0], detalle = d });
    }

    // ---------- FORMULARIO 3: empresa -> ofertas -> postulantes -> otras postulaciones (4 niveles) ----------
    [HttpGet("empresa/{id}")]
    public IActionResult Empresa(int id)
    {
        var p = Consultar(@"
            SELECT e.id_empresa AS id, e.nombre, e.ruc, e.telefono, e.correo, e.direccion,
                   ci.nombre AS ciudad
            FROM empresas e
            JOIN ciudades ci ON e.id_ciudad = ci.id_ciudad
            WHERE e.id_empresa = @id", id);
        if (p.Count == 0) return NotFound();

        var ofertas = Consultar(@"
            SELECT o.id_oferta AS id, o.titulo, ca.nombre AS categoria, o.salario, o.estado
            FROM ofertas o
            JOIN categorias ca ON o.id_categoria = ca.id_categoria
            WHERE o.id_empresa = @id
            ORDER BY o.fecha_publicacion DESC", id);

        var postulantes = Consultar(@"
            SELECT p.id_oferta AS oferta, c.id_candidato AS candidato,
                   c.nombre + ' ' + c.apellido AS nombre,
                   c.correo, c.profesion,
                   p.fecha_postulacion AS fecha, p.estado
            FROM postulaciones p
            JOIN candidatos c ON p.id_candidato = c.id_candidato
            JOIN ofertas o    ON p.id_oferta = o.id_oferta
            WHERE o.id_empresa = @id
            ORDER BY p.fecha_postulacion DESC", id);

        var otras = Consultar(@"
            SELECT p2.id_candidato AS candidato, o2.titulo, e2.nombre AS empresa,
                   p2.fecha_postulacion AS fecha, p2.estado
            FROM postulaciones p2
            JOIN ofertas o2  ON p2.id_oferta = o2.id_oferta
            JOIN empresas e2 ON o2.id_empresa = e2.id_empresa
            WHERE p2.id_candidato IN (
                SELECT p.id_candidato
                FROM postulaciones p
                JOIN ofertas o ON p.id_oferta = o.id_oferta
                WHERE o.id_empresa = @id)
            ORDER BY p2.fecha_postulacion DESC", id);

        return Ok(new { principal = p[0], detalle = ofertas, subdetalle = postulantes, nivel4 = otras });
    }

    // ---------- Crear datos de ejemplo (usar una sola vez) ----------
    [HttpGet("sembrar")]
    public IActionResult Sembrar()
    {
        try
        {
            using var cn = new SqlConnection(_config.GetConnectionString("ConexionSQL"));
            cn.Open();

            var chk = new SqlCommand("SELECT COUNT(*) FROM ofertas", cn);
            if ((int)chk.ExecuteScalar()! > 0)
                return Ok("Ya hay ofertas en la base. No se agregó nada.");

            var sql = @"
                DECLARE @ci1 INT, @ci2 INT, @ca1 INT, @ca2 INT, @e1 INT, @e2 INT,
                        @k1 INT, @k2 INT, @k3 INT, @o1 INT, @o2 INT, @o3 INT;

                INSERT INTO ciudades (nombre, provincia) VALUES ('Usulután','Usulután'); SET @ci1 = SCOPE_IDENTITY();
                INSERT INTO ciudades (nombre, provincia) VALUES ('San Salvador','San Salvador'); SET @ci2 = SCOPE_IDENTITY();

                INSERT INTO categorias (nombre) VALUES ('Ventas'); SET @ca1 = SCOPE_IDENTITY();
                INSERT INTO categorias (nombre) VALUES ('Tecnología'); SET @ca2 = SCOPE_IDENTITY();

                INSERT INTO empresas (nombre, ruc, telefono, correo, direccion, id_ciudad)
                    VALUES ('Super Selectos Sur','0614-010190-101-1','2662-1000','rrhh@selectos.com','Av. Principal #10',@ci1);
                SET @e1 = SCOPE_IDENTITY();
                INSERT INTO empresas (nombre, ruc, telefono, correo, direccion, id_ciudad)
                    VALUES ('TecnoSoluciones','0614-050295-102-2','2222-3000','empleo@tecnosol.com','Col. Escalón #25',@ci2);
                SET @e2 = SCOPE_IDENTITY();

                INSERT INTO candidatos (nombre, apellido, cedula, telefono, correo, profesion, id_ciudad)
                    VALUES ('Juan','Pérez','01234567-8','7000-1111','juan.perez@mail.com','Cajero',@ci1);
                SET @k1 = SCOPE_IDENTITY();
                INSERT INTO candidatos (nombre, apellido, cedula, telefono, correo, profesion, id_ciudad)
                    VALUES ('María','Gómez','02345678-9','7000-2222','maria.gomez@mail.com','Programadora',@ci2);
                SET @k2 = SCOPE_IDENTITY();
                INSERT INTO candidatos (nombre, apellido, cedula, telefono, correo, profesion, id_ciudad)
                    VALUES ('Ana','Martínez','04567890-1','7000-4444','ana.martinez@mail.com','Administradora',@ci1);
                SET @k3 = SCOPE_IDENTITY();

                INSERT INTO ofertas (titulo, descripcion, salario, jornada, id_empresa, id_categoria, id_ciudad)
                    VALUES ('Cajero','Atención al cliente y manejo de caja.',365,'Tiempo completo',@e1,@ca1,@ci1);
                SET @o1 = SCOPE_IDENTITY();
                INSERT INTO ofertas (titulo, descripcion, salario, jornada, id_empresa, id_categoria, id_ciudad)
                    VALUES ('Bodeguero','Control de inventario.',350,'Medio tiempo',@e1,@ca1,@ci1);
                SET @o2 = SCOPE_IDENTITY();
                INSERT INTO ofertas (titulo, descripcion, salario, jornada, id_empresa, id_categoria, id_ciudad)
                    VALUES ('Desarrollador Web','Desarrollo con C# y SQL Server.',800,'Tiempo completo',@e2,@ca2,@ci2);
                SET @o3 = SCOPE_IDENTITY();

                INSERT INTO postulaciones (id_oferta, id_candidato, estado) VALUES
                    (@o1,@k1,'Pendiente'), (@o1,@k3,'En revisión'),
                    (@o2,@k1,'Pendiente'), (@o3,@k2,'Aceptada');";

            new SqlCommand(sql, cn).ExecuteNonQuery();
            return Ok("Datos de ejemplo creados. Ya puedes usar la página.");
        }
        catch (Exception ex)
        {
            return StatusCode(500, "Error: " + ex.Message);
        }
    }

    // ---------- Cambiar estado de una postulacion ----------
    [HttpPut("postulacion/{id}")]
    public IActionResult CambiarEstado(int id, [FromBody] CambioEstado datos)
    {
        using var cn = new SqlConnection(_config.GetConnectionString("ConexionSQL"));
        using var cmd = new SqlCommand("UPDATE postulaciones SET estado = @e WHERE id_postulacion = @id", cn);
        cmd.Parameters.Add("@e", SqlDbType.NVarChar, 15).Value = datos.Estado;
        cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
        cn.Open();
        return cmd.ExecuteNonQuery() == 0 ? NotFound() : Ok();
    }
}

public class CambioEstado
{
    public string Estado { get; set; } = "";
}