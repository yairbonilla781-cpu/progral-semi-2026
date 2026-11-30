using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webapp.Models;
using WebApp.Models;

[Route("api/[controller]")]
[ApiController]
public class MatriculasController : ControllerBase
{
    private readonly MyDbContext _context;
    public MatriculasController(MyDbContext context)
    {
        _context = context;
    }

    // GET: api/Matricula
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Matricula>>> GetMatricula()
    {
        return await _context.Matriculas.ToListAsync();
    }

    // GET: api/Matricula/5
    [HttpGet("{idmatricula}")]
    public async Task<ActionResult<Matricula>> GetMatricula(int idmatricula)
    {
        var matricula = await _context.Matriculas.FindAsync(idmatricula);

        if (matricula == null)
        {
            return NotFound();
        }

        return matricula;
    }

    // PUT: api/Matricula/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{idmatricula}")]
    public async Task<IActionResult> PutMatricula(int? idmatricula, Matricula matricula)
    {
        if (idmatricula != matricula.idMatricula)
        {
            return BadRequest();
        }

        _context.Entry(matricula).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!MatriculaExists(idmatricula))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }

        return NoContent();
    }

    // POST: api/Matricula
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<Matricula>> PostMatricula(Matricula matricula)
    {
        _context.Matriculas.Add(matricula);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetMatricula", new { idmatricula = matricula.idMatricula }, matricula);
    }

    // DELETE: api/Matricula/5
    [HttpDelete("{idmatricula}")]
    public async Task<IActionResult> DeleteMatricula(int? idmatricula)
    {
        var matricula = await _context.Matriculas.FindAsync(idmatricula);
        if (matricula == null)
        {
            return NotFound();
        }

        _context.Matriculas.Remove(matricula);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool MatriculaExists(int? idmatricula)
    {
        return _context.Matriculas.Any(e => e.idMatricula == idmatricula);
    }
}
