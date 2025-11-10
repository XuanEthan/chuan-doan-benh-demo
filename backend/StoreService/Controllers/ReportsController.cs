// Controllers/ReportsController.cs
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Reflection;
using hechuyengia.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace hechuyengia.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/bao-cao")]
    [Route("api/thong-ke")]
    [Authorize(Roles = "DOCTOR,ADMIN")]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public ReportsController(AppDbContext db) => _db = db;

        // ----------------- Helper (không dùng pattern-matching nâng cao) -----------------
        private static PropertyInfo? FindProp(Type t, params string[] names)
        {
            foreach (var n in names)
            {
                var p = t.GetProperty(n, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (p != null) return p;
            }
            return null;
        }

        private static string GetStringProp(object obj, params string[] names)
        {
            var t = obj.GetType();
            foreach (var n in names)
            {
                var p = FindProp(t, n);
                if (p == null) continue;
                var v = p.GetValue(obj);
                if (v == null) continue;
                var s = v.ToString();
                if (!string.IsNullOrWhiteSpace(s))
                    return s.Trim();
            }
            return "";
        }

        private static DateTime? GetDateProp(object obj, params string[] names)
        {
            var t = obj.GetType();
            foreach (var n in names)
            {
                var p = FindProp(t, n);
                if (p == null) continue;
                var v = p.GetValue(obj);
                if (v == null) continue;

                // DateTime
                if (v is DateTime dt)
                    return DateTime.SpecifyKind(dt, DateTimeKind.Utc);

                // DateTimeOffset
                if (v is DateTimeOffset dto)
                    return dto.UtcDateTime;

                // Nullable<DateTime>
                var ndt = v as DateTime?;
                if (ndt.HasValue)
                    return DateTime.SpecifyKind(ndt.Value, DateTimeKind.Utc);
            }
            return null;
        }

        private static int? GetIntProp(object obj, params string[] names)
        {
            var t = obj.GetType();
            foreach (var n in names)
            {
                var p = FindProp(t, n);
                if (p == null) continue;
                var v = p.GetValue(obj);
                if (v == null) continue;

                if (v is int i) return i;

                var ni = v as int?;
                if (ni.HasValue) return ni.Value;

                if (v is long l) return unchecked((int)l);

                var nl = v as long?;
                if (nl.HasValue) return unchecked((int)nl.Value);
            }
            return null;
        }

        // ----------------- 1) Tổng quan số lượng -----------------
        [HttpGet("counts")]
        public async Task<IActionResult> Counts()
        {
            var patients = await _db.Patients.AsNoTracking().CountAsync();
            var doctors = await _db.Doctors.AsNoTracking().CountAsync();
            var diagnoses = await _db.DiagnoseResults.AsNoTracking().CountAsync();
            return Ok(new { patients, doctors, diagnoses });
        }

        // ----------------- 2) Theo ngày (đọc DiagnoseResults) -----------------
        // Tự dò cột ngày: DiagnoseDate / CreatedAt / Created / Date
        [HttpGet("diagnoses-by-date")]
        public async Task<IActionResult> DiagnosesByDate([FromQuery] DateTime? from, [FromQuery] DateTime? to)
        {
            var startUtc = (from.HasValue ? DateTime.SpecifyKind(from.Value, DateTimeKind.Utc) : DateTime.UtcNow.AddDays(-30)).Date;
            var endExclusiveUtc = ((to.HasValue ? DateTime.SpecifyKind(to.Value, DateTimeKind.Utc) : DateTime.UtcNow).Date).AddDays(1);

            var list = await _db.DiagnoseResults.AsNoTracking().ToListAsync();

            var data = list
                .Select(r => GetDateProp(r, "DiagnoseDate", "CreatedAt", "Created", "Date"))
                .Where(dt => dt.HasValue)
                .Select(dt => dt!.Value)
                .Where(dt => dt >= startUtc && dt < endExclusiveUtc)
                .GroupBy(dt => dt.Date)
                .Select(g => new { date = g.Key, count = g.Count() })
                .OrderBy(x => x.date)
                .ToList();

            return Ok(data);
        }

        // ----------------- 3) Top bệnh (đọc DiagnoseResults) -----------------
        // Tự dò cột tên bệnh: Result / Disease / DiseaseName / Diagnosis / Conclusion / ResultText
        [HttpGet("top-diseases")]
        public async Task<IActionResult> TopDiseases([FromQuery] int take = 5)
        {
            var list = await _db.DiagnoseResults.AsNoTracking().ToListAsync();

            var top = list
                .Select(r => GetStringProp(r, "Result", "Disease", "DiseaseName", "Diagnosis", "Conclusion", "ResultText"))
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .GroupBy(s => s)
                .Select(g => new { disease = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count)
                .Take(take)
                .ToList();

            return Ok(top);
        }

        // ----------------- 4) Khối lượng theo bác sĩ -----------------
        // Ưu tiên chuỗi DoctorName / Doctor / DoctorFullName; nếu không có, dùng DoctorId join sang Doctors
        [HttpGet("doctor-workload")]
        public async Task<IActionResult> DoctorWorkload()
        {
            var list = await _db.DiagnoseResults.AsNoTracking().ToListAsync();

            var hasName = list.Any(r => !string.IsNullOrWhiteSpace(GetStringProp(r, "DoctorName", "Doctor", "DoctorFullName")));
            if (hasName)
            {
                var byName = list
                    .Select(r => GetStringProp(r, "DoctorName", "Doctor", "DoctorFullName"))
                    .Select(s => string.IsNullOrWhiteSpace(s) ? "(Không rõ)" : s)
                    .GroupBy(s => s)
                    .Select(g => new { doctor = g.Key, count = g.Count() })
                    .OrderByDescending(x => x.count)
                    .ToList();

                return Ok(byName);
            }

            var ids = list.Select(r => GetIntProp(r, "DoctorId"))
                          .Where(id => id.HasValue)
                          .Select(id => id!.Value)
                          .ToList();

            if (ids.Count == 0) return Ok(Array.Empty<object>());

            var counts = ids.GroupBy(i => i)
                            .Select(g => new { DoctorId = g.Key, count = g.Count() })
                            .OrderByDescending(x => x.count)
                            .ToList();

            var dictNames = await _db.Doctors.AsNoTracking()
                                .Where(d => counts.Select(c => c.DoctorId).Contains(d.DoctorId))
                                .ToDictionaryAsync(d => d.DoctorId, d => d.FullName);

            var data = counts.Select(c => new
            {
                doctor = dictNames.TryGetValue(c.DoctorId, out var name) ? name : "(Không rõ)",
                count = c.count
            });

            return Ok(data);
        }

        // ----------------- 5) Overview cho Dashboard (tuỳ FE gọi) -----------------
        [HttpGet("overview")]
        public async Task<IActionResult> Overview([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int take = 5)
        {
            var totalPatients = await _db.Patients.AsNoTracking().CountAsync();
            var totalDoctors = await _db.Doctors.AsNoTracking().CountAsync();

            var nowUtc = DateTime.UtcNow;
            var monthStart = new DateTime(nowUtc.Year, nowUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var startUtc = (from.HasValue ? DateTime.SpecifyKind(from.Value, DateTimeKind.Utc).Date : monthStart);
            var endExclusiveUtc = (to.HasValue
                ? DateTime.SpecifyKind(to.Value, DateTimeKind.Utc).Date.AddDays(1)
                : monthStart.AddMonths(1));

            var list = await _db.DiagnoseResults.AsNoTracking().ToListAsync();

            var monthTotal = list
                .Select(r => GetDateProp(r, "DiagnoseDate", "CreatedAt", "Created", "Date"))
                .Where(dt => dt.HasValue)
                .Select(dt => dt!.Value)
                .Count(dt => dt >= startUtc && dt < endExclusiveUtc);

            var top = list
                .Where(r =>
                {
                    var dt = GetDateProp(r, "DiagnoseDate", "CreatedAt", "Created", "Date");
                    return dt.HasValue && dt.Value >= startUtc && dt.Value < endExclusiveUtc;
                })
                .Select(r => GetStringProp(r, "Result", "Disease", "DiseaseName", "Diagnosis", "Conclusion", "ResultText"))
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .GroupBy(s => s)
                .Select(g => new { name = g.Key, count = g.Count() })
                .OrderByDescending(x => x.count)
                .Take(take)
                .ToList();

            return Ok(new { totalPatients, totalDoctors, diagnosesThisMonth = monthTotal, topDiseases = top });
        }
    }
}
