using FaceIdManager.Api.Data;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace FaceIdManager.Api.Services.FaceRecognition;

public class FaceMatchingService
{
    private const int EmbeddingDimensions = 512;

    private readonly AppDbContext _dbContext;

    public FaceMatchingService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<FaceMatchResult?> FindBestMatchAsync(
        float[] embedding,
        CancellationToken cancellationToken = default)
    {
        // Проверяем входные биометрические данные.
        if (embedding.Length != EmbeddingDimensions)
        {
            throw new ArgumentException(
                $"Embedding must contain exactly {EmbeddingDimensions} values.",
                nameof(embedding));
        }

        if (embedding.Any(value => !float.IsFinite(value)))
        {
            throw new ArgumentException(
                "Embedding contains invalid values.",
                nameof(embedding));
        }

        var queryVector = new Vector(embedding);

        // Ищем ближайший embedding среди активных пользователей.
        var match = await _dbContext.FaceEmbeddings
            .AsNoTracking()
            .Select(e => new
            {
                FaceId = e.FaceId,
                UserId = e.Face.UserId,
                FirstName = e.Face.User.FirstName,
                LastName = e.Face.User.LastName,
                Distance = e.Embedding.CosineDistance(queryVector)
            })
            .OrderBy(x => x.Distance)
            .FirstOrDefaultAsync(cancellationToken);

        if (match is null)
        {
            return null;
        }

        return new FaceMatchResult(
            match.FaceId,
            match.UserId,
            match.FirstName,
            match.LastName,
            match.Distance,
            1.0 - match.Distance);
    }
}

public record FaceMatchResult(
    long FaceId,
    long UserId,
    string FirstName,
    string LastName,
    double Distance,
    double Similarity);
