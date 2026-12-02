using System.Collections.Generic;

namespace FaceIdManager.Api.Services.AccessControl;

public class VirtualAccessController : IAccessController
{
    private readonly object _sync = new();

    private readonly Dictionary<long, DoorState> _doorStates = new();

    private readonly Dictionary<long, DoorOperation> _doorOperations = new();

    private static readonly TimeSpan DoorOpenDuration =
        TimeSpan.FromSeconds(5);

    private static readonly TimeSpan TransitionDuration =
        TimeSpan.FromMilliseconds(500);

    public Task ProcessAccessAsync(
        long accessPointId,
        AccessDecision decision,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            // Отменяем предыдущую операцию для этой двери.
            if (_doorOperations.TryGetValue(
                accessPointId,
                out var previousOperation))
            {
                previousOperation.Cancellation.Cancel();
                _doorOperations.Remove(accessPointId);
            }

            // При отказе дверь остаётся закрытой.
            if (decision == AccessDecision.AccessDenied)
            {
                _doorStates[accessPointId] = DoorState.Closed;
                return Task.CompletedTask;
            }

            var operation = new DoorOperation();

            _doorOperations[accessPointId] = operation;
            _doorStates[accessPointId] = DoorState.Opening;

            _ = RunDoorCycleAsync(accessPointId, operation);
        }

        return Task.CompletedTask;
    }

    private async Task RunDoorCycleAsync(
        long accessPointId,
        DoorOperation operation)
    {
        var cancellationToken = operation.Cancellation.Token;

        try
        {
            await Task.Delay(TransitionDuration, cancellationToken);

            if (!TrySetState(
                accessPointId,
                operation,
                DoorState.Open))
            {
                return;
            }

            await Task.Delay(DoorOpenDuration, cancellationToken);

            if (!TrySetState(
                accessPointId,
                operation,
                DoorState.Closing))
            {
                return;
            }

            await Task.Delay(TransitionDuration, cancellationToken);

            TryCompleteOperation(accessPointId, operation);
        }
        catch (OperationCanceledException)
        {
            // Операция отменена новым решением.
        }
        catch
        {
            TrySetState(
                accessPointId,
                operation,
                DoorState.Error);
        }
        finally
        {
            operation.Cancellation.Dispose();
        }
    }

    private bool TrySetState(
        long accessPointId,
        DoorOperation operation,
        DoorState state)
    {
        lock (_sync)
        {
            if (!_doorOperations.TryGetValue(
                accessPointId,
                out var currentOperation) ||
                !ReferenceEquals(currentOperation, operation) ||
                operation.Cancellation.IsCancellationRequested)
            {
                return false;
            }

            _doorStates[accessPointId] = state;
            return true;
        }
    }

    private void TryCompleteOperation(
        long accessPointId,
        DoorOperation operation)
    {
        lock (_sync)
        {
            if (!_doorOperations.TryGetValue(
                accessPointId,
                out var currentOperation) ||
                !ReferenceEquals(currentOperation, operation))
            {
                return;
            }

            _doorStates[accessPointId] = DoorState.Closed;
            _doorOperations.Remove(accessPointId);
        }
    }

    public DoorState GetDoorState(long accessPointId)
    {
        lock (_sync)
        {
            return _doorStates.TryGetValue(
                accessPointId,
                out var state)
                    ? state
                    : DoorState.Closed;
        }
    }

    private sealed class DoorOperation
    {
        public CancellationTokenSource Cancellation { get; } = new();
    }
}