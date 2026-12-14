namespace keymaster.Infrastructure.Secrets;

/// <summary>Resultatet af SecretProtector.Protect: nøgle-id'et og ciphertexten (v1:&lt;nøgle-id&gt;:&lt;base64&gt;).</summary>
public sealed record ProtectedSecret(string KeyId, string Ciphertext);
