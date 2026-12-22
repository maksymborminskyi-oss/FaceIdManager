using Microsoft.AspNetCore.Authorization;
using FaceIdManager.Api.Data;
using FaceIdManager.Api.Entities;
using FaceIdManager.Api.DTOs.FaceRecognition;
using FaceIdManager.Api.Services.FaceRecognition;
using FaceIdManager.Api.Services.Python;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FaceIdManager.Api.Services.AccessControl;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/face-recognition")]
public class FaceRecognitionController : ControllerBase
{
    private const long MaxFileSize = 5 * 1024 * 1024;
    private const int EmbeddingDimensions = 512;

    private const double MinimumSimilarity = 0.80;

    private readonly AppDbContext _dbContext;
    private readonly FaceAnalysisClient _faceAnalysisClient;
    private readonly FaceMatchingService _faceMatchingService;
    private readonly AccessDecisionService _accessDecisionService;
    private readonly IAccessController _accessController;
    private readonly ILogger<FaceRecognitionController> _logger;

    public FaceRecognitionController(
        AppDbContext dbContext,
        FaceAnalysisClient faceAnalysisClient,
        FaceMatchingService faceMatchingService,
        AccessDecisionService accessDecisionService,
        IAccessController accessController,
        ILogger<FaceRecognitionController> logger)
    {
        _dbContext = dbContext;
        _faceAnalysisClient = faceAnalysisClient;
        _faceMatchingService = faceMatchingService;
        _accessDecisionService = accessDecisionService;
        _accessController = accessController;
        _logger = logger;
    }

    [HttpPost("identify")]
    [Consumes("multipart/form-data")]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<ActionResult<IdentifyFaceResponse>> Identify(
        [FromForm] IdentifyFaceRequest request,
        CancellationToken cancellationToken)
    {
        // 1. Проверяем точку доступа.
        var accessPoint = await _dbContext.AccessPoints
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == request.AccessPointId,
                cancellationToken);

        if (accessPoint == null)
        {
            return NotFound(new
            {
                message = "Access point does not exist."
            });
        }

        // 2. Проверяем фотографию.
        if (request.Photo == null || request.Photo.Length == 0)
        {
            return BadRequest(new
            {
                message = "Photo is required."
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

        if (extension is not (".jpg" or ".jpeg" or ".png"))
        {
            return BadRequest(new
            {
                message = "Only JPG and PNG images are supported."
            });
        }

        // 3. Отправляем фотографию в Python.
        try
        {
            var analysis = await _faceAnalysisClient.AnalyzeAsync(
                request.Photo,
                cancellationToken);

            if (analysis.Faces == null ||
                analysis.FacesDetected != analysis.Faces.Count)
            {
                _logger.LogError(
                    "Python returned inconsistent face analysis data.");

                return StatusCode(502, new
                {
                    message = "Invalid response from face analysis service."
                });
            }

            if (analysis.FacesDetected != 1)
            {
                return BadRequest(new
                {
                    message = analysis.FacesDetected == 0
                        ? "No face detected."
                        : "Multiple faces detected. Only one face is allowed."
                });
            }

            var embedding = analysis.Faces[0].Embedding;

            if (embedding == null ||
                embedding.Length != EmbeddingDimensions ||
                embedding.Any(x => !float.IsFinite(x)))
            {
                _logger.LogError(
                    "Python returned an invalid face embedding.");

                return StatusCode(502, new
                {
                    message = "Invalid face embedding."
                });
            }

            // 4. Ищем ближайшее зарегистрированное лицо.
            var match = await _faceMatchingService.FindBestMatchAsync(
                embedding,
                cancellationToken);

           // 5. Проверяем, достаточно ли сходства для идентификации.
            var now = DateTime.UtcNow;

            if (match == null || match.Similarity < MinimumSimilarity)
            {
                _dbContext.AccessLogs.Add(new AccessLog
                {
                    AccessPointId = accessPoint.Id,
                    StatusId = 2,
                    UserId = null,
                    SimilarityScore = match?.Similarity,
                    Timestamp = now
                });

                await _dbContext.SaveChangesAsync(cancellationToken);

                return Ok(new IdentifyFaceResponse
                {
                    IsRecognized = false,
                    Similarity = match?.Similarity,
                    Status = "NotFound",
                    Message = "The person could not be reliably identified."
                });
            }

            // 6. Централизованно принимаем решение о доступе.
            var decision = await _accessDecisionService.EvaluateAsync(
                match.UserId,
                accessPoint.Id,
                cancellationToken);

            await _accessController.ProcessAccessAsync(
                accessPoint.Id,
                decision.Decision,
                cancellationToken);

            // 7. Определяем статус для журнала.
            var statusId = decision.Decision == AccessDecision.AccessGranted
                ? (short)1
                : (short)5;

            // 8. Записываем результат проверки.
            _dbContext.AccessLogs.Add(new AccessLog
            {
                AccessPointId = accessPoint.Id,
                StatusId = statusId,
                UserId = match.UserId,
                SimilarityScore = match.Similarity,
                Timestamp = now
            });

            await _dbContext.SaveChangesAsync(cancellationToken);

            // 9. Возвращаем результат.
            return Ok(new IdentifyFaceResponse
            {
                IsRecognized = true,
                UserId = match.UserId,
                FirstName = match.FirstName,
                LastName = match.LastName,
                Similarity = match.Similarity,
                Status = decision.Decision == AccessDecision.AccessGranted
                    ? "Confirmed"
                    : "AccessDenied",
                Message = decision.Message
            });
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(
                exception,
                "Python face analysis service failed.");

            return StatusCode(503, new
            {
                message = "Face analysis service is unavailable."
            });
        }
    }
}

