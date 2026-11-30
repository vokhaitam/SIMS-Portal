using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class SemesterDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
    public int EnrollmentCount { get; set; }
}

public class CreateSemesterDto
{
    [Required(ErrorMessage = "Tên học kỳ không được để trống.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required]
    [DataType(DataType.Date)]
    public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(5);
    
    public bool IsActive { get; set; }
}
