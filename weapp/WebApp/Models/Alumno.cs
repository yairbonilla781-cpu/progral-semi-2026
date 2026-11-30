using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using webapp.Models;

namespace WebApp.Models
{
    [Table("alumnos")]
    public class Alumno
    {
        [Key]
        [Column("id_alumnos")]
        public int idAlumno { get; set; }

        public string codigo { get; set; } = string.Empty;
        public string nombre { get; set; } = string.Empty;
        public string? direccion { get; set; }
        public string? telefono { get; set; }
        public string? email { get; set; }

        public ICollection<Matricula> Matriculas { get; set; }
    }
}