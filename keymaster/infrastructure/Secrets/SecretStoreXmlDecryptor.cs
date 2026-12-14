using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;

namespace keymaster.Infrastructure.Secrets;

/// <summary>
/// Dekrypterer Data Protection-nøgler, som <see cref="SecretStoreXmlEncryptor"/> har krypteret. Bruger alle indlæste nøgler,
/// så en tidligere SecretStore-nøgle i SecretStore:PreviousEncryptionKeys stadig kan læse dem. Kan en nøgle ikke læses
/// (fx efter en gendannelse med en anden krypteringsnøgle), springer Data Protection den over og laver en ny, og brugerne logger ind igen.
/// </summary>
/// <remarks>Data Protection opretter klassen selv med en IServiceProvider.</remarks>
public sealed class SecretStoreXmlDecryptor(IServiceProvider services) : IXmlDecryptor
{
    public XElement Decrypt(XElement encryptedElement)
    {
        var ciphertext = encryptedElement.Element("value")?.Value
            ?? throw new SecretStoreException("Data Protection-nøglen mangler sin krypterede værdi.");
        var protector = services.GetRequiredService<SecretProtector>();
        return XElement.Parse(protector.Unprotect(ciphertext, SecretStoreXmlEncryptor.AssociatedData));
    }
}
