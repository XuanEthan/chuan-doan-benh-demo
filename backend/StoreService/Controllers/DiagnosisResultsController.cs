using hechuyengia.Data;
using hechuyengia.Models.DiseaseDiagnose;
using hechuyengia.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Security.Claims;

namespace hechuyengia.Controllers
{
    [Route("api/[Controller]")]
    [ApiController]
    public class DiagnosisResultsController : ControllerBase
    {
        private static readonly object _lock = new object();
        private readonly ILogger<DiagnosisResultsController> _logger;
        private readonly PrologService _prolog;
        private readonly AppDbContext _db;

        public DiagnosisResultsController(AppDbContext db, ILogger<DiagnosisResultsController> logger, PrologService prolog)
        {
            _db = db;
            _logger = logger;
            _prolog = prolog;
        }

        //// GET danh-sach-trieu-chung
        //[HttpGet("danh-sach-trieu-chung")]
        //public async Task<ActionResult<List<string>>> GetSymptomList()
        //{
        //    lock (_lock)
        //    {
        //        var res = _prolog.LayDanhSachTrieuChungAsync().Result; // hoặc await nếu muốn async thật
        //        if (res == null) return NotFound();
        //        return Ok(res);
        //    }
        //}

        //// POST chuan-doan
        //[HttpPost("chuan-doan")]
        //public async Task<ActionResult<List<DiagnoseResult>>> GetDisease([FromBody] string[] symptoms)
        //{
        //    if (symptoms == null || symptoms.Length == 0)
        //    {
        //        return BadRequest("Danh sách triệu chứng không được để trống.");
        //    }

        //    lock (_lock)
        //    {
        //        var result = _prolog.ChuanDoanBenhAsync(new List<string>(symptoms)).Result; // hoặc await
        //        if (result == null) return NotFound();
        //        return Ok(result);
        //    }
        //}

        [HttpPost]
        public IActionResult SaveDiagnosedResult([FromBody] DiagnoseResult ds)
        {
            // ===== LẤY ĐÚNG HỌ TÊN BÁC SĨ ĐANG ĐĂNG NHẬP =====
            string? doctorFullName = null;
            string? emailFromIdentity = User.Identity?.Name; // thường là email

            // 1) Ưu tiên map theo UserId trong JWT (NameIdentifier hoặc "uid")
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                            ?? User.FindFirst("uid")?.Value;

            if (int.TryParse(userIdStr, out var userId))
            {
                // Tìm Doctor theo UserId (1-1)
                var d1 = _db.Doctors
                    .Include(d => d.User)
                    .FirstOrDefault(d => d.UserId == userId);

                doctorFullName = d1?.FullName;

                // Fallback: nếu chưa link Doctor-User, thử lấy User rồi map qua email
                if (doctorFullName == null)
                {
                    var u = _db.Users.FirstOrDefault(u => u.UserId == userId);
                    if (u != null)
                    {
                        // Ưu tiên Doctor theo email (nếu bạn có cột Doctor.Email), nếu không thì dùng User.FullName
                        var d2 = _db.Doctors.FirstOrDefault(d => d.Email == u.Email);
                        doctorFullName = d2?.FullName ?? u.FullName;
                    }
                }
            }

            // 2) Fallback: map trực tiếp theo email lấy từ Identity.Name
            if (string.IsNullOrWhiteSpace(doctorFullName) && !string.IsNullOrWhiteSpace(emailFromIdentity))
            {
                var d3 = _db.Doctors
                    .Include(d => d.User)
                    .FirstOrDefault(d =>
                        (d.User != null && d.User.Email == emailFromIdentity) // Doctor.User.Email khớp
                        || d.Email == emailFromIdentity                        // hoặc Doctor.Email khớp
                    );

                doctorFullName = d3?.FullName;

                if (doctorFullName == null)
                {
                    var u2 = _db.Users.FirstOrDefault(u => u.Email == emailFromIdentity);
                    doctorFullName = u2?.FullName; // dùng tên lưu trong Users nếu không tìm thấy Doctor
                }
            }

            // 3) Fallback cuối cùng: claim "fullName" → email → "Unknown"
            ds.DoctorName = !string.IsNullOrWhiteSpace(doctorFullName)
                ? doctorFullName
                : (User.FindFirst("fullName")?.Value ?? emailFromIdentity ?? "Unknown");

            // ===== PHẦN CÒN LẠI GIỮ NGUYÊN =====
            ds.DiagnoseDate = DateTime.Now;
            _db.DiagnoseResults.Add(ds);
            _db.SaveChanges();

            return NoContent();
        }


        // Trả lịch sử chẩn đoán theo bệnh nhân (KHÔNG lọc theo bác sĩ)
        [HttpGet("{patientId}")]
        public IActionResult GetByPatient(int patientId)
        {
            var items = _db.DiagnoseResults
                .Where(d => d.PatientId == patientId)              // ❌ bỏ lọc theo DoctorName
                .OrderByDescending(d => d.DiagnoseDate)
                .Select(d => new
                {
                    diagnosisId = d.Id,                            // khớp FE
                    diagnosedAt = d.DiagnoseDate,                  // khớp FE
                    doctorName = d.DoctorName,
                    diseaseName = d.Diseases,                      // FE dùng diseaseName hoặc result
                    result = string.IsNullOrWhiteSpace(d.DoctorAdvice)
                                    ? d.MedicinesAdvice
                                    : d.DoctorAdvice,
                    confidence = (double?)null
                })
                .ToList();

            return Ok(items);
        }



    }
}