using keymaster.Data.Models;
using keymaster.Repositories.NotificationJobs.Dtos;

namespace keymaster.Repositories.NotificationJobs.Interfaces;

public interface INotificationJobRepository
{
    /// <summary>Lægger en mail i kø. Duplicate, når en mail med samme DedupKey allerede findes.</summary>
    Task<(NotificationJobChangeResult Result, NotificationJobDto? Job)> EnqueueAsync(CreateNotificationJobDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Claimer atomisk op til max forfaldne mails (Planlagt eller Genforsøg med NextAttemptAt passeret, og Sender med udløbet
    /// lease). Hver mail claimes med sin egen betingede opdatering, så to instanser aldrig får den samme.
    /// </summary>
    Task<List<ClaimedNotificationJobDto>> ClaimDueAsync(string owner, DateTime now, DateTime leaseUntil, int max, CancellationToken cancellationToken = default);

    /// <summary>Mailen, hvis den stadig er claimet af owner (State = Sending og leasen ikke udløbet). Kontrolleres lige før afsendelse.</summary>
    Task<NotificationJobDto?> GetClaimedAsync(Guid id, string owner, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gemmer forsøget og mailens nye tilstand i én transaktion. Forsøget gemmes altid. Tilstanden gemmes kun, hvis leasen stadig
    /// er Owners, og så tælles Attempts op. False, når leasen er tabt.
    /// </summary>
    Task<bool> CompleteAttemptAsync(CompleteNotificationAttemptDto dto, CancellationToken cancellationToken = default);

    Task<NotificationJobDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Mailen med indhold og forsøg, eller null.</summary>
    Task<NotificationJobDetailsDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<NotificationJobSearchResultDto> SearchAsync(SearchNotificationJobsDto search, CancellationToken cancellationToken = default);

    /// <summary>Antal mails pr. tilstand for de synlige services og mails uden service (null: alle).</summary>
    Task<Dictionary<NotificationJobState, int>> CountByStateAsync(List<Guid>? visibleServiceIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sender mailen igen fra start: Planlagt nu med Attempts = 0. Kun Genforsøg, Opgivet og Fejlet. InvalidState ellers.
    /// </summary>
    Task<NotificationJobChangeResult> RetryAsync(Guid id, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>De af dedupKeys, der allerede findes i køen (i alle tilstande).</summary>
    Task<HashSet<string>> GetExistingDedupKeysAsync(IReadOnlyCollection<string> dedupKeys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Annullerer påmindelser om udløb (Planlagt, Genforsøg og Sender med udløbet lease), hvis nøglens revision er ændret,
    /// nøglen ikke længere kan få påmindelser, eller nøglen er udløbet (kun påmindelser før udløbet). Fejlkoden er
    /// mail.superseded, og DedupKey fjernes. Returnerer antallet.
    /// </summary>
    Task<int> CancelStaleKeyRemindersAsync(DateTime now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Annullerer en nøgles påmindelser med samme revision fra tidligere trin, der ikke er sendt, når currentDedupKey er det
    /// aktuelle trin. Fejlkoden er mail.superseded, og DedupKey beholdes. Returnerer antallet.
    /// </summary>
    Task<int> CancelEarlierKeyRemindersAsync(Guid keyId, int revision, string currentDedupKey, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Annullerer en mail, der venter (Planlagt, Genforsøg eller Opgivet). InvalidState ellers.</summary>
    Task<NotificationJobChangeResult> CancelAsync(Guid id, DateTime now, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mailhistorik (retention): sletter færdige mails (Sendt, Fejlet, Opgivet og Annulleret), der er lagt i kø før
    /// <paramref name="cutoff"/>, med deres forsøg. Mails, der venter eller sendes, slettes aldrig. Returnerer antallet.
    /// </summary>
    Task<int> DeleteFinishedBeforeAsync(DateTime cutoff, CancellationToken cancellationToken = default);
}
