namespace FaceIdManager.Api.Entities;

public class Notification
{
    public long Id { get; set; }

    // Аккаунт администратора, которому адресовано уведомление.
    public long AccountId { get; set; }

    // Сотрудник, о котором создано уведомление.
    public long? RelatedUserId { get; set; }

    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public bool IsRead { get; set; } = false;
    public DateTime CreatedAt { get; set; }

    public Account Account { get; set; } = null!;
    public AppUser? RelatedUser { get; set; }
}
