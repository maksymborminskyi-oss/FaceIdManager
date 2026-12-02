namespace FaceIdManager.Api.Services.AccessControl;

public record AccessDecisionResult(
    AccessDecision Decision,
    AccessDecisionReason Reason,
    string Message
);
