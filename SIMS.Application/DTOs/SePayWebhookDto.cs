namespace SIMS.Application.DTOs;

public class SePayWebhookDto
{
    public long Id { get; set; }
    public string Gateway { get; set; } = string.Empty;
    public string TransactionDate { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string SubAccount { get; set; } = string.Empty;
    public decimal TransferAmount { get; set; }
    public string TransferType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ReferenceCode { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}
