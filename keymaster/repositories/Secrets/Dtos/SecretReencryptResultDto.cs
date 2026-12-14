namespace keymaster.Repositories.Secrets.Dtos;

/// <summary>Resultatet af en genkryptering med den aktuelle nøgle.</summary>
public class SecretReencryptResultDto
{
    /// <summary>Hemmeligheder, der nu er krypteret med den aktuelle nøgle.</summary>
    public int Reencrypted { get; set; }

    /// <summary>Hemmeligheder, der blev ændret af en anden undervejs og springes over (de har allerede den aktuelle nøgle).</summary>
    public int Changed { get; set; }

    /// <summary>Hemmeligheder med en tidligere, indlæst nøgle, der stadig mangler (fx fordi grænsen pr. kørsel blev nået).</summary>
    public int Remaining { get; set; }

    /// <summary>Hemmeligheder med en nøgle, der ikke er indlæst, og som derfor ikke kan genkrypteres.</summary>
    public int UnknownKey { get; set; }
}
