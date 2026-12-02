namespace ECommerce.Persistence.Services;

public sealed class QueuedMail
{
    public Guid Id { get; set; }
    public string Recipient { get; set; } = "";
    public string Subject { get; set; } = "";
    public string ProtectedBody { get; set; } = "";
    public DateTime NextAttemptAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public int Attempts { get; set; }
}
