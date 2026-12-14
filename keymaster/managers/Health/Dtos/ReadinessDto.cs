namespace keymaster.Managers.Health.Dtos;

/// <summary>Om appen er klar: databasen og (når baggrundsjob kører i denne instans) overvågningens hjerteslag.</summary>
public sealed class ReadinessDto
{
    public bool DatabaseReady { get; init; }

    /// <summary>Workers:Enabled i denne instans: så skal overvågningen give hjerteslag.</summary>
    public bool WorkerRequired { get; init; }

    public bool WorkerAlive { get; init; }

    public bool IsReady => DatabaseReady && (!WorkerRequired || WorkerAlive);
}
