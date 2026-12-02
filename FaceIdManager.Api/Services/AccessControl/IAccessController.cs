namespace FaceIdManager.Api.Services.AccessControl;

public interface IAccessController
{
    Task ProcessAccessAsync(
        long accessPointId,
        AccessDecision decision,
        CancellationToken cancellationToken = default);

    DoorState GetDoorState(long accessPointId);
}