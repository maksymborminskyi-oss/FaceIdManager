using Pgvector;

namespace FaceIdManager.Api.Entities;

public class FaceEmbedding
{
    public long Id { get; set; }
    public long FaceId { get; set; }
    public Vector Embedding { get; set; } = new Vector(Array.Empty<float>());
    public DateTime CreatedAt { get; set; } 
    public Face Face { get; set; } = null!;
}