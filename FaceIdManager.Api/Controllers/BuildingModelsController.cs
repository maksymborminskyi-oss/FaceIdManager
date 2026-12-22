using Microsoft.AspNetCore.Authorization;
using FaceIdManager.Api.Data;
using FaceIdManager.Api.Services.Buildings;
using FaceIdManager.Api.Entities;
using FaceIdManager.Api.Entities.Buildings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/buildings/{buildingId:long}/models")]
public class BuildingModelsController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly BuildingModelStorage _storage;

    private readonly GlbParser _parser;

    public BuildingModelsController(
        AppDbContext dbContext,
        BuildingModelStorage storage,
        GlbParser parser)
    {
        _dbContext = dbContext;
        _storage = storage;
        _parser = parser;
    }

    // GET: api/buildings/{buildingId}/models/active
    [HttpGet("active")]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<IActionResult> GetActiveModel(
        long buildingId,
        CancellationToken cancellationToken)
    {
        var model = await _dbContext.BuildingModels
            .AsNoTracking()
            .Where(m => m.BuildingId == buildingId && m.IsActive)
            .Select(m => new
            {
                m.Id,
                m.FileName,
                m.FileHash,
                m.FilePath,
                m.UploadedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (model == null)
        {
            return NotFound(new
            {
                message = "Active building model was not found."
            });
        }

        return Ok(model);
    }

    // DELETE: api/buildings/{buildingId}/models/{modelId}
    [HttpDelete("{modelId:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteModel(
        long buildingId,
        long modelId,
        CancellationToken cancellationToken)
    {
        var model = await _dbContext.BuildingModels
            .FirstOrDefaultAsync(
                m => m.Id == modelId && m.BuildingId == buildingId,
                cancellationToken);

        if (model == null)
        {
            return NotFound(new
            {
                message = "Building model was not found."
            });
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        if (model.IsActive)
        {
            await _dbContext.AccessPoints
                .Where(point => point.BuildingId == buildingId)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            point => point.ModelNodeName,
                            (string?)null),
                    cancellationToken);
        }

        var filePath = model.FilePath;

        _dbContext.BuildingModels.Remove(model);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var fileDeleted = _storage.DeleteStoredFile(filePath);

        return Ok(new
        {
            message = "Building model was deleted.",
            modelId,
            fileDeleted
        });
    }

    // GET: api/buildings/{buildingId}/models/active/file
    [HttpGet("active/file")]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<IActionResult> GetActiveModelFile(
        long buildingId,
        CancellationToken cancellationToken)
    {
        var model = await _dbContext.BuildingModels
            .AsNoTracking()
            .FirstOrDefaultAsync(
                m => m.BuildingId == buildingId && m.IsActive,
                cancellationToken);

        if (model == null)
        {
            return NotFound(new
            {
                message = "Active building model was not found."
            });
        }

        if (!_storage.TryGetStoredFilePath(
                model.FilePath,
                out var filePath))
        {
            return NotFound(new
            {
                message = "Active building model file was not found."
            });
        }

        Response.Headers.CacheControl = "no-store";

        return PhysicalFile(
            filePath,
            "model/gltf-binary",
            enableRangeProcessing: true);
    }

    // POST: api/buildings/{buildingId}/models/upload
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(110 * 1024 * 1024)]
    [RequestFormLimits(
        MultipartBodyLengthLimit = 100 * 1024 * 1024)]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Upload(
        long buildingId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new
            {
                message = "A GLB file must be provided."
            });
        }

        var buildingExists = await _dbContext.Buildings
            .AnyAsync(
                b => b.Id == buildingId,
                cancellationToken);

        if (!buildingExists)
        {
            return NotFound(new
            {
                message = $"Building with ID {buildingId} was not found."
            });
        }

        try
        {
            await using var stream = file.OpenReadStream();

            var storedModel = await _storage.SaveAsync(
                stream,
                file.FileName,
                cancellationToken);

            return Ok(new
            {
                status = "Uploaded",
                buildingId,
                storedModel.FileName,
                storedModel.FileHash,
                storedModel.FileSizeBytes
            });
        }
        catch (InvalidDataException exception)
        {
            return BadRequest(new
            {
                message = exception.Message
            });
        }
    }

    // POST: api/buildings/{buildingId}/models/{fileName}/analyze
    [HttpPost("{fileName}/analyze")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Analyze(
        long buildingId,
        string fileName,
        CancellationToken cancellationToken)
    {
        var building = await _dbContext.Buildings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.Id == buildingId,
                cancellationToken);

        if (building == null)
        {
            return NotFound(new
            {
                message = $"Building with ID {buildingId} was not found."
            });
        }

        if (!_storage.TryGetPendingFilePath(fileName, out var filePath))
        {
            return NotFound(new
            {
                message = "Pending GLB model was not found."
            });
        }

        var analysis = _parser.Parse(filePath);

        if (!string.Equals(
                analysis.BuildingCode,
                building.Code,
                StringComparison.OrdinalIgnoreCase))
        {
            analysis.Errors.Add(
                $"Model building code '{analysis.BuildingCode}' " +
                $"does not match target building code '{building.Code}'.");
        }

        return Ok(new
        {
            buildingId = building.Id,
            buildingCode = building.Code,
            fileName,
            analysis
        });
    }

    // POST: api/buildings/{buildingId}/models/{fileName}/confirm
    [HttpPost("{fileName}/confirm")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Confirm(
        long buildingId,
        string fileName,
        CancellationToken cancellationToken)
    {
        var building = await _dbContext.Buildings
            .FirstOrDefaultAsync(
                b => b.Id == buildingId,
                cancellationToken);

        if (building == null)
        {
            return NotFound(new
            {
                message = $"Building with ID {buildingId} was not found."
            });
        }

        var storedModel = await _storage.GetPendingModelMetadataAsync(
            fileName,
            cancellationToken);

        if (storedModel == null)
        {
            return NotFound(new
            {
                message = "Pending GLB model was not found."
            });
        }

        var analysis = _parser.Parse(storedModel.FilePath);

        if (!analysis.IsValid)
        {
            return BadRequest(new
            {
                message = "GLB model validation failed.",
                errors = analysis.Errors
            });
        }

        if (!string.Equals(
                analysis.BuildingCode,
                building.Code,
                StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                message = "Model building code does not match target building."
            });
        }

        var existingModelByHash = await _dbContext.BuildingModels
            .FirstOrDefaultAsync(
                m => m.BuildingId == buildingId &&
                    m.FileHash == storedModel.FileHash,
                cancellationToken);

        var fileNameConflict = await _dbContext.BuildingModels
            .AnyAsync(
                m => m.BuildingId == buildingId &&
                    m.FileName == storedModel.FileName &&
                    m.FileHash != storedModel.FileHash,
                cancellationToken);

        if (fileNameConflict)
        {
            return Conflict(new
            {
                message = "A building model with this file name already exists but has different content."
            });
        }

        if (existingModelByHash != null &&
            !_storage.TryGetStoredFilePath(
                existingModelByHash.FilePath,
                out _))
        {
            return Conflict(new
            {
                message = "The registered model has the same content hash, but its stored file is missing. Restore the registered file before confirming this upload."
            });
        }

        // Validate database column limits.
        foreach (var point in analysis.AccessPoints)
        {
            if (point.Code.Length > 100 ||
                point.Name.Length > 150 ||
                point.NodeName.Length > 255)
            {
                return BadRequest(new
                {
                    message = $"Access point '{point.Code}' exceeds allowed field lengths."
                });
            }
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        var existingPoints = await _dbContext.AccessPoints
            .Where(p => p.BuildingId == buildingId)
            .ToListAsync(cancellationToken);

        // Check name conflicts with existing access points.
        foreach (var importedPoint in analysis.AccessPoints)
        {
            var normalizedCode = importedPoint.Code.Trim();
            var normalizedName = importedPoint.Name.Trim();

            var existingWithSameName = existingPoints.FirstOrDefault(
                p => string.Equals(
                    p.Name,
                    normalizedName,
                    StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(
                        p.Code,
                        normalizedCode,
                        StringComparison.OrdinalIgnoreCase));

            if (existingWithSameName != null)
            {
                return Conflict(new
                {
                    message =
                        $"Access point name '{normalizedName}' is already used " +
                        $"by another access point (ID: {existingWithSameName.Id})."
                });
            }
        }

        // Unbind access points that are absent from the new model.
        // Keep their database records, permissions and access logs.
        var importedCodes = analysis.AccessPoints
            .Select(point => point.Code.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var existingPoint in existingPoints)
        {
            var existingCode = existingPoint.Code?.Trim() ?? string.Empty;

            if (!importedCodes.Contains(existingCode))
            {
                existingPoint.ModelNodeName = null;
            }
        }

        var createdCount = 0;
        var updatedCount = 0;

        foreach (var importedPoint in analysis.AccessPoints)
        {
            var code = importedPoint.Code.Trim();
            var name = importedPoint.Name.Trim();

            var existingPoint = existingPoints.FirstOrDefault(
                p => string.Equals(
                    p.Code,
                    code,
                    StringComparison.OrdinalIgnoreCase));

            if (existingPoint != null)
            {
                // Update existing access point.
                existingPoint.Code = code;
                existingPoint.Name = name;
                existingPoint.ModelNodeName = importedPoint.NodeName;
                existingPoint.FloorNumber = importedPoint.FloorNumber;
                existingPoint.PositionX = importedPoint.PositionX;
                existingPoint.PositionZ = importedPoint.PositionZ;
                existingPoint.RotationY = importedPoint.RotationY;

                updatedCount++;
            }
            else
            {
                // Create a new access point.
                var newPoint = new AccessPoint
                {
                    BuildingId = buildingId,
                    Code = code,
                    Name = name,
                    ModelNodeName = importedPoint.NodeName,
                    Location = building.Location,
                    FloorNumber = importedPoint.FloorNumber,
                    IsActive = importedPoint.IsEnabled,
                    PositionX = importedPoint.PositionX,
                    PositionZ = importedPoint.PositionZ,
                    RotationY = importedPoint.RotationY,
                    CreatedAt = DateTime.UtcNow
                };

                _dbContext.AccessPoints.Add(newPoint);

                createdCount++;
            }
        }

        // Deactivate the previous active model.
        var activeModels = await _dbContext.BuildingModels
            .Where(m => m.BuildingId == buildingId && m.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var activeModel in activeModels)
        {
            activeModel.IsActive = false;
        }

        // Reuse an existing model or register a new one.
        var registeredModel = existingModelByHash;

        if (registeredModel == null)
        {
            registeredModel = new BuildingModel
            {
                BuildingId = buildingId,
                FileName = storedModel.FileName,
                FilePath = storedModel.FilePath,
                FileHash = storedModel.FileHash,
                UploadedAt = DateTime.UtcNow,
                IsActive = true
            };

            _dbContext.BuildingModels.Add(registeredModel);
        }
        else
        {
            registeredModel.IsActive = true;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        // Delete the duplicate pending file after successful commit.
        if (existingModelByHash != null)
        {
            _storage.DeletePendingFile(
                storedModel.FileName,
                registeredModel.FilePath);
        }

        return Ok(new
        {
            status = "Confirmed",
            buildingId,
            buildingCode = building.Code,
            fileName = registeredModel.FileName,
            uploadedFileName = storedModel.FileName,
            fileHash = storedModel.FileHash,
            createdAccessPoints = createdCount,
            updatedAccessPoints = updatedCount,
            activeModelId = registeredModel.Id
        });
    }
}
