namespace PoulinaWorkflow.Domain.Enums
{
    public static class UserRoles
    {
        public const string Admin = "Admin";
        public const string Designer = "Designer";
        public const string Operator = "Operator";
        public const string Viewer = "Viewer";
    }

    public static class CredentialTypes
    {
        public const string ApiKey = "ApiKey";
        public const string OAuth2 = "OAuth2";
        public const string BasicAuth = "BasicAuth";
        public const string Bearer = "Bearer";
        public const string Custom = "Custom";
    }
}
