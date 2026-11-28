namespace ResolverMaster.Core.Localization
{
    /// <summary>Official policy; language follows the user's saved app language.</summary>
    public static class PrivacyPolicy
    {
        public const string Italian = "https://eebbproduction.netlify.app/resolvermaster/privacy-it";
        public const string English = "https://eebbproduction.netlify.app/resolvermaster/privacy-en";
        public static string Url(Language language) => language == Language.English ? English : Italian;
        public const string Key = "settings.privacy_policy";
    }
}
