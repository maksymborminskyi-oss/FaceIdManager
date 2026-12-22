namespace FaceIdManager.Api.DTOs.Notifications;

public class NotificationResponse
{
    public long Id { get; set; }
    public long? RelatedUserId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}
