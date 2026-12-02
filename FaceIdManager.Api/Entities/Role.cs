namespace FaceIdManager.Api.Entities;

public class Role
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<Account> Accounts { get; set; } =
        new List<Account>();
}