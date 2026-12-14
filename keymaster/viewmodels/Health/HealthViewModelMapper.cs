namespace keymaster.ViewModels.Health;

public static class HealthViewModelMapper
{
    public static LiveHealthViewModel ToLiveHealthViewModel(DateTime timestampUtc) =>
        new() { Status = "Live", TimestampUtc = timestampUtc };

    public static ReadyHealthViewModel ToReadyHealthViewModel(bool ready, DateTime timestampUtc) =>
        new() { Status = ready ? "Ready" : "NotReady", TimestampUtc = timestampUtc };

    public static WorkerHealthViewModel ToWorkerHealthViewModel(bool running, DateTime timestampUtc) =>
        new() { Status = running ? "Running" : "NotRunning", TimestampUtc = timestampUtc };
}
