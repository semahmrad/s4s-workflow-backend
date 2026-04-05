using Microsoft.AspNetCore.DataProtection;
using PoulinaWorkflow.Domain.Interfaces;

namespace PoulinaWorkflow.Infrastructure.Services
{
    public class CredentialEncryptionService : ICredentialEncryptionService
    {
        private readonly IDataProtector _protector;

        public CredentialEncryptionService(IDataProtectionProvider dataProtection)
        {
            _protector = dataProtection.CreateProtector("PoulinaWorkflow.Credentials");
        }

        public string Encrypt(string plainText)
        {
            return _protector.Protect(plainText);
        }

        public string Decrypt(string encryptedText)
        {
            return _protector.Unprotect(encryptedText);
        }
    }
}
