namespace PoulinaWorkflow.Domain.Interfaces
{
    public interface ICredentialEncryptionService
    {
        string Encrypt(string plainText);
        string Decrypt(string encryptedText);
    }
}
