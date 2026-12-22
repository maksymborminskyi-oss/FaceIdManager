using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Faces;
using FaceIdManager.Api.Entities;
using FaceIdManager.Api.Services.Python;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Pgvector;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/faces")]
public class FacesController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FacesController> _logger;
    private readonly FaceAnalysisClient _faceAnalysisClient;

    private const long MaxFileSize = 5 * 1024 * 1024;
    private const int EmbeddingDimensions = 512;

    public FacesController(
        AppDbContext dbContext,
        IWebHostEnvironment environment,
        ILogger<FacesController> logger,
        FaceAnalysisClient faceAnalysisClient)
    {
        _dbContext = dbContext;
        _environment = environment;
        _logger = logger;
        _faceAnalysisClient = faceAnalysisClient;
    }

    // GET: api/faces
    [Authorize(Policy = "AdminOrOperator")]
    [HttpGet]
    public async Task<ActionResult<List<FaceResponse>>> GetFaces()
    {
        var faces = await _dbContext.Faces
            .AsNoTracking()
            .Select(f => new FaceResponse
            {
                Id = f.Id,
                UserId = f.UserId,
                PhotoPath = f.PhotoPath,
                CreatedAt = f.CreatedAt
            })
            .ToListAsync();

        return Ok(faces);
    }

    // GET: api/faces/{id}
    [Authorize(Policy = "AdminOrOperator")]
    [HttpGet("{id:long}")]
    public async Task<ActionResult<FaceResponse>> GetFaceById(long id)
    {
        var face = await _dbContext.Faces
            .AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new FaceResponse
            {
                Id = f.Id,
                UserId = f.UserId,
                PhotoPath = f.PhotoPath,
                CreatedAt = f.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (face == null)
        {
            return NotFound();
        }

        return Ok(face);
    }

    // GET: api/faces/user/{userId}
    [Authorize(Policy = "AdminOrOperator")]
    [HttpGet("user/{userId:long}")]
    public async Task<ActionResult<List<FaceResponse>>> GetFacesByUser(long userId)
    {
        var userExists = await _dbContext.AppUsers
            .AnyAsync(u => u.Id == userId);

        if (!userExists)
        {
            return NotFound(new
            {
                message = $"User with ID {userId} does not exist."
            });
        }

        var faces = await _dbContext.Faces
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .Select(f => new FaceResponse
            {
                Id = f.Id,
                UserId = f.UserId,
                PhotoPath = f.PhotoPath,
                CreatedAt = f.CreatedAt
            })
            .ToListAsync();

        return Ok(faces);
    }

    // GET: api/faces/me
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<List<FaceResponse>>> GetMyFaces()
    {
        var userIdClaim = User.FindFirst("user_id")?.Value;

        if (!long.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var faces = await _dbContext.Faces
            .AsNoTracking()
            .Where(face => face.UserId == userId)
            .Select(face => new FaceResponse
            {
                Id = face.Id,
                UserId = face.UserId,
                PhotoPath = face.PhotoPath,
                CreatedAt = face.CreatedAt
            })
            .ToListAsync();

        return Ok(faces);
    }

    // POST: api/faces
    [Authorize(Policy = "AdminOnly")]
    [HttpPost]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<FaceResponse>> CreateFace(
        [FromForm] CreateFaceRequest request,
        CancellationToken cancellationToken)
    {
        var userExists = await _dbContext.AppUsers
            .AnyAsync(u => u.Id == request.UserId, cancellationToken);

        if (!userExists)
        {
            return BadRequest(new
            {
                message = $"User with ID {request.UserId} does not exist."
            });
        }

        if (request.Photo == null || request.Photo.Length == 0)
        {
            return BadRequest(new
            {
                message = "Photo file is required."
            });
        }

        if (request.Photo.Length > MaxFileSize)
        {
            return BadRequest(new
            {
                message = "Maximum photo size is 5 MB."
            });
        }

        var extension = Path.GetExtension(request.Photo.FileName)
            .ToLowerInvariant();

        if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
        {
            return BadRequest(new
            {
                message = "Only JPG and PNG images are allowed."
            });
        }

        // Проверяем сигнатуру файла, а не только расширение.
        var signature = new byte[8];

        await using (var stream = request.Photo.OpenReadStream())
        {
            var bytesRead = await stream.ReadAsync(
                signature.AsMemory(0, 8),
                cancellationToken);

            if (!IsValidImage(signature, bytesRead, extension))
            {
                return BadRequest(new
                {
                    message = "The uploaded file is not a valid JPG or PNG image."
                });
            }
        }

        // Отправляем фотографию в Python для распознавания.
        try
        {
            var analysis = await _faceAnalysisClient.AnalyzeAsync(
                request.Photo,
                cancellationToken);

            if (analysis.Faces == null ||
                analysis.FacesDetected != analysis.Faces.Count)
            {
                _logger.LogError("Python service returned an inconsistent face analysis response.");

                return StatusCode(502, new
                {
                    message = "Face analysis service returned an invalid response."
                });
            }

            if (analysis.FacesDetected == 0)
            {
                return BadRequest(new
                {
                    message = "No face detected in the uploaded photo."
                });
            }

            if (analysis.FacesDetected > 1)
            {
                return BadRequest(new
                {
                    message = "Multiple faces detected. Please upload a photo containing only one person."
                });
            }

            var detectedFace = analysis.Faces[0];

            if (detectedFace.Embedding == null ||
                detectedFace.Embedding.Length != EmbeddingDimensions ||
                detectedFace.Embedding.Any(value => !float.IsFinite(value)))
            {
                _logger.LogError("Python service returned an invalid face embedding.");

                return StatusCode(502, new
                {
                    message = "Face analysis service returned an invalid embedding."
                });
            }

            // Создаём запись лица и связанный embedding.
            var face = new Face
            {
                UserId = request.UserId,
                CreatedAt = DateTime.UtcNow
            };

            face.Embedding = new FaceEmbedding
            {
                Embedding = new Vector(detectedFace.Embedding),
                CreatedAt = DateTime.UtcNow,
                Face = face
            };

            var storageDirectory = Path.Combine(
                _environment.ContentRootPath,
                "Storage",
                "Faces");

            Directory.CreateDirectory(storageDirectory);

            var fileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(storageDirectory, fileName);

            face.PhotoPath = $"Storage/Faces/{fileName}";

            try
            {
                await using (var fileStream = new FileStream(
                    filePath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    81920,
                    useAsync: true))
                {
                    await request.Photo.CopyToAsync(
                        fileStream,
                        cancellationToken);
                }

                // EF Core сохранит Face и FaceEmbedding одним SaveChanges.
                _dbContext.Faces.Add(face);

                await _dbContext.SaveChangesAsync(cancellationToken);

                var response = new FaceResponse
                {
                    Id = face.Id,
                    UserId = face.UserId,
                    PhotoPath = face.PhotoPath,
                    CreatedAt = face.CreatedAt
                };

                return CreatedAtAction(
                    nameof(GetFaceById),
                    new { id = face.Id },
                    response);
            }
            catch
            {
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }

                throw;
            }
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(
                exception,
                "Python face analysis request failed.");

            if ((int?)exception.StatusCode == 400)
            {
                return BadRequest(new
                {
                    message = "Python service rejected the uploaded image.",
                    detail = exception.Message
                });
            }

            return StatusCode(503, new
            {
                message = "Face analysis service is currently unavailable."
            });
        }
    }

    // DELETE: api/faces/{id}
    [Authorize(Policy = "AdminOnly")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteFace(long id)
    {
        var face = await _dbContext.Faces
            .FirstOrDefaultAsync(f => f.Id == id);

        if (face == null)
        {
            return NotFound();
        }

        var filePath = Path.Combine(
            _environment.ContentRootPath,
            face.PhotoPath);

        _dbContext.Faces.Remove(face);

        await _dbContext.SaveChangesAsync();

        try
        {
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }
        catch (IOException exception)
        {
            _logger.LogWarning(
                exception,
                "Could not delete photo file for face {FaceId}",
                id);
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogWarning(
                exception,
                "No permission to delete photo file for face {FaceId}",
                id);
        }

        return NoContent();
    }

    private static bool IsValidImage(
        byte[] signature,
        int bytesRead,
        string extension)
    {
        if (extension == ".jpg" || extension == ".jpeg")
        {
            return bytesRead >= 3
                && signature[0] == 0xFF
                && signature[1] == 0xD8
                && signature[2] == 0xFF;
        }

        if (extension == ".png")
        {
            byte[] pngSignature =
            [
                0x89, 0x50, 0x4E, 0x47,
                0x0D, 0x0A, 0x1A, 0x0A
            ];

            return bytesRead == 8
                && signature.SequenceEqual(pngSignature);
        }

        return false;
    }
}