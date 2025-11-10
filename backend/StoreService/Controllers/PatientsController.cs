// Controllers/PatientsController.cs
using System.Text.RegularExpressions;
using hechuyengia.Data;
using hechuyengia.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace hechuyengia.Controllers
{
    [Authorize(Roles = "DOCTOR,ADMIN")]
    [ApiController]
    [Route("api/[controller]")]
    public class PatientsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public PatientsController(AppDbContext db) => _db = db;

        private static bool IsCitizenIdValid(string? id)
            => !string.IsNullOrWhiteSpace(id) && Regex.IsMatch(id, @"^\d{12}$");

        // GET /api/Patients?search=&sort=name|name_desc|dob|dob_desc|citizenId|citizenId_desc
        [HttpGet]
        public async Task<IActionResult> Get(string? search, string sort = "name")
        {
            var q = _db.Patients.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();
                q = q.Where(p =>
                    p.FullName.Contains(search) ||
                    (p.CitizenId != null && p.CitizenId.Contains(search))
                );
            }

            q = sort switch
            {
                "dob" => q.OrderBy(p => p.Dob),
                "dob_desc" => q.OrderByDescending(p => p.Dob),
                "name_desc" => q.OrderByDescending(p => p.FullName),
                "citizenId" => q.OrderBy(p => p.CitizenId),
                "citizenId_desc" => q.OrderByDescending(p => p.CitizenId),
                _ => q.OrderBy(p => p.FullName)
            };

            return Ok(await q.AsNoTracking().ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var p = await _db.Patients.FindAsync(id);
            return p == null ? NotFound() : Ok(p);
        }

        [HttpGet("{id}/details")]
        public async Task<IActionResult> GetDetails(int id)
        {
            var p = await _db.Patients
                .Include(x => x.Diagnoses)
                    .ThenInclude(d => d.Doctor)
                .FirstOrDefaultAsync(x => x.PatientId == id);

            return p == null ? NotFound() : Ok(p);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Patient p)
        {
            // Validate CCCD
            if (!IsCitizenIdValid(p.CitizenId))
                return BadRequest(new { message = "CCCD phải gồm đúng 12 chữ số." });

            // Check trùng CCCD
            var existed = await _db.Patients.AnyAsync(x => x.CitizenId == p.CitizenId);
            if (existed)
                return Conflict(new { message = "Số CCCD đã tồn tại." });

            p.FullName = p.FullName?.Trim() ?? "";
            p.Gender = p.Gender?.Trim() ?? "Nam";

            _db.Patients.Add(p);
            await _db.SaveChangesAsync();
            return Ok(p); // giữ kiểu trả về cũ để FE không phải đổi
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] Patient body)
        {
            var p = await _db.Patients.FindAsync(id);
            if (p == null) return NotFound();

            // Validate CCCD
            if (!IsCitizenIdValid(body.CitizenId))
                return BadRequest(new { message = "CCCD phải gồm đúng 12 chữ số." });

            // Check trùng CCCD với người khác
            var dup = await _db.Patients.AnyAsync(x => x.CitizenId == body.CitizenId && x.PatientId != id);
            if (dup)
                return Conflict(new { message = "Số CCCD đã tồn tại." });

            // Cập nhật trường cho phép sửa
            p.FullName = body.FullName?.Trim() ?? p.FullName;
            p.Dob = body.Dob;
            p.Gender = body.Gender?.Trim() ?? p.Gender;
            p.CitizenId = body.CitizenId;

            await _db.SaveChangesAsync();
            return Ok(p);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _db.Patients.FindAsync(id);
            if (p == null) return NotFound();
            _db.Patients.Remove(p);
            await _db.SaveChangesAsync();
            return Ok();
        }
    }
}
