// Models/Patient.cs
using System.ComponentModel.DataAnnotations;

namespace hechuyengia.Models
{
    public class Patient
    {
        public int PatientId { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; } = "";

        [DataType(DataType.Date)]
        public DateTime Dob { get; set; }

        [Required]
        public string Gender { get; set; } = "Nam";

        // NEW: CCCD (12 số). Cho phép null để không vỡ dữ liệu cũ;
        // POST/PUT sẽ kiểm tra và bắt buộc.
        [StringLength(12)]
        public string? CitizenId { get; set; }

        public ICollection<Diagnosis> Diagnoses { get; set; } = new List<Diagnosis>();
    }
}
