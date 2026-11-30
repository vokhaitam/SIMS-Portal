namespace SIMS.Application.DTOs;

public class TuitionFeeDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public Guid SemesterId { get; set; }
    public string SemesterName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public bool IsPaid { get; set; }
    public DateTime? PaymentDate { get; set; }
}

public class CreateTuitionFeeDto
{
    public Guid StudentId { get; set; }
    public Guid SemesterId { get; set; }
    public decimal TotalAmount { get; set; }
}
