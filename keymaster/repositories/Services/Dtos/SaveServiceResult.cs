namespace keymaster.Repositories.Services.Dtos;

public enum SaveServiceResult
{
    Success,
    NotFound,

    /// <summary>En anden service, der ikke er arkiveret, har samme navn i samme miljø.</summary>
    DuplicateName,

    /// <summary>En anden service, der ikke er arkiveret, har samme KeyController-URL i samme miljø.</summary>
    DuplicateKeyController,

    /// <summary>Servicen er ændret af en anden, siden formularen blev hentet.</summary>
    ConcurrencyConflict,

    /// <summary>Handlingen passer ikke til servicens status, fx rettelse af en arkiveret service.</summary>
    InvalidStatus
}
