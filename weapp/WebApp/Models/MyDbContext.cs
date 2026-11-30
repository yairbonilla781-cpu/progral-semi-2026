using Microsoft.EntityFrameworkCore;
using webapp.Models;
using WebApp.Models;

namespace WebApp.Models
{
    public class MyDbContext : DbContext
    {
        public MyDbContext() { }

        public MyDbContext(DbContextOptions<MyDbContext> options) : base(options) { }

        public DbSet<Alumno> Alumnos { get; set; }
        public DbSet<Materia> Materias { get; set; }
        public DbSet<Docente> Docentes { get; set; }
        public DbSet<Periodo> Periodos { get; set; }
        public DbSet<Matricula> Matriculas { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Alumno>().ToTable("alumnos").HasKey(a => a.idAlumno);
            modelBuilder.Entity<Materia>().ToTable("materias").HasKey(m => m.idMateria);
            modelBuilder.Entity<Docente>().ToTable("docentes").HasKey(d => d.idDocente);
            modelBuilder.Entity<Periodo>().ToTable("periodos").HasKey(p => p.idPeriodo);
            modelBuilder.Entity<Matricula>().ToTable("matricula").HasKey(m => m.idMatricula);

            modelBuilder.Entity<Matricula>()
                .HasOne(m => m.Alumno)
                .WithMany(a => a.Matriculas)
                .HasForeignKey(m => m.idAlumno)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Matricula>()
                .HasOne(m => m.Periodo)
                .WithMany(p => p.Matriculas)
                .HasForeignKey(m => m.idPeriodo)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}