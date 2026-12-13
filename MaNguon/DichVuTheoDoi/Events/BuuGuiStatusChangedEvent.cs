
namespace DichVuTheoDoi.Events;

public sealed class BuuGuiStatusChangedEvent
{
    public string TrackingCode { get; set; } = string.Empty;

    public string Sender { get; set; } = string.Empty;

    public string Receiver { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime Time { get; set; }

    public string? Note { get; set; }
}
