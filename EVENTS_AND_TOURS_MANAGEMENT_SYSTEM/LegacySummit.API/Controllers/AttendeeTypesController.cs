using LegacySummit.API.Data;
using LegacySummit.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

[Route("api/[controller]")]
[ApiController]
public class AttendeeTypesController : ControllerBase
{
    private readonly AppDbContext _context;

    public AttendeeTypesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AttendeeType>>> GetAll()
    {
        var types = await _context.AttendeeTypes
            .OrderBy(t => t.TypeId)
            .ToListAsync();
        return Ok(types);
    }
}