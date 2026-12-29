using System.IO;
using System.Linq;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.Notifications;
using ResolverMaster.Core.UI;
using Unity.Notifications;
using UnityEditor;

namespace ResolverMaster.Editor.Validation
{
    /// <summary>
    /// CM-002: the daily reminder and the forced update: packages, Android libraries, notification settings (small icon, no exact alarm, no
    /// restart receiver), texts, and no exact-alarm permission in the last built manifest. Required features are covered by AndroidFeatures.
    /// </summary>
    public sealed class NotificationUpdateCheck : IValidationCheck
    {
        public string Name => "NotificationsAndUpdate";

        public void Run(ValidationReport report)
        {
            string manifest = File.ReadAllText("Packages/manifest.json");
            foreach (var package in new[] { "com.unity.mobile.notifications", "com.google.play.appupdate" })
                if (!manifest.Contains("\"" + package + "\"")) report.Error($"package {package} missing");
            string gradle = File.ReadAllText("Assets/Plugins/Android/mainTemplate.gradle");
            foreach (var library in new[] { "com.google.android.play:app-update:", "com.google.android.play:core-common:" })
                if (!gradle.Contains(library)) report.Error($"mainTemplate.gradle: {library} missing");

            if (NotificationSettings.AndroidSettings.ExactSchedulingOption != 0) report.Error("notifications: exact alarms must stay off");
            if (NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart) report.Error("notifications: restart re-scheduling must stay off");
            string settings = "ProjectSettings/NotificationsSettings.asset";
            if (!File.Exists(settings) || !File.ReadAllText(settings).Contains(AndroidReminderNotificationIds.SmallIcon))
                report.Error("notifications: small icon not registered (Resolver Master > Setup > Apply Notification Settings)");

            foreach (var file in AndroidFeatures.LastMergedManifests())
                if (File.ReadAllText(file).Contains("_EXACT_ALARM")) report.Error($"{file}: exact alarm permission in the manifest");

            var icons = AssetDatabase.LoadAssetAtPath<IconLibrary>(UiKitAssets.IconLibraryPath);
            if (icons == null || !icons.Has("notifications"))
                report.Error("the bell icon is not in the IconLibrary: run Resolver Master > UI Kit > Rebuild Sprite Libraries");

            var loc = LocalizationLoader.Load(Language.English);
            var keys = new[]
            {
                DailyReminder.TitleKey, DailyReminder.TextKey, DailyReminder.StreakTextKey, LocKeys.ReminderAskTitle, LocKeys.ReminderAsk1,
                LocKeys.ReminderAsk2, LocKeys.ReminderYes, LocKeys.ReminderNo, LocKeys.SettingsReminder, LocKeys.ReminderDeniedTitle,
                LocKeys.ReminderDenied1, LocKeys.ReminderDenied2, LocKeys.CommonOk, LocKeys.UpdateTitle, LocKeys.UpdateLine1,
                LocKeys.UpdateLine2, LocKeys.UpdateButton,
            };
            foreach (var lang in LanguageCodes.All)
                foreach (var key in keys.Where(k => !loc.Has(lang, k)))
                    report.Error($"text '{key}' missing in '{LanguageCodes.ToCode(lang)}'");
        }
    }
}
