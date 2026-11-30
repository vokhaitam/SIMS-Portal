namespace SIMS.Domain.Entities;

public class TuitionFee : BaseEntity
{
    public Guid StudentId { get; set; }
    public Guid SemesterId { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public bool IsPaid { get; set; }
    public DateTime? PaymentDate { get; set; }

    // Navigation properties
    public virtual Student? Student { get; set; }
    public virtual Semester? Semester { get; set; }
}
