using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.XmlEncryption;

namespace keymaster.Infrastructure.Secrets;

/// <summary>
/// Krypterer ASP.NET Core Data Protection-nøglerne (som beskytter login-cookien og anti-forgery) med secret store,
/// før de gemmes i app_dbs/dataprotection-keys. En kopi af mappen kan derfor ikke bruges til at lave en login-cookie
/// uden SecretStore:EncryptionKey, ligesom hemmelighederne i app.db.
/// </summary>
public sealed class SecretStoreXmlEncryptor(SecretProtector protector) : IXmlEncryptor
{
    /// <summary>Associated data, så ciphertexten ikke kan flyttes til en hemmelighed i tabellen Secrets eller omvendt.</summary>
    public const string AssociatedData = "keymaster:dataprotection-key";

    public const string ElementName = "secretStoreEncryptedKey";

    public EncryptedXmlInfo Encrypt(XElement plaintextElement)
    {
        var protectedKey = protector.Protect(plaintextElement.ToString(SaveOptions.DisableFormatting), AssociatedData);
        var element = new XElement(ElementName,
            new XComment(" Krypteret med SecretStore:EncryptionKey (AES-256-GCM). "),
            new XElement("value", protectedKey.Ciphertext));
        return new EncryptedXmlInfo(element, typeof(SecretStoreXmlDecryptor));
    }
}
