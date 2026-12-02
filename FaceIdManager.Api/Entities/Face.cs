namespace FaceIdManager.Api.Entities;

public class Face
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string PhotoPath { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public AppUser User { get; set; } = null!;
    public FaceEmbedding? Embedding { get; set; }
}