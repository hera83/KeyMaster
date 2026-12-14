namespace keymaster.Infrastructure.Secrets;

/// <summary>
/// En hemmelighed kunne ikke dekrypteres: ukendt nøgle-id, forkert nøgle, ødelagt eller flyttet ciphertext.
/// Beskeden indeholder aldrig klartekst eller nøglemateriale.
/// </summary>
public class SecretStoreException(string message) : Exception(message);
