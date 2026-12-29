using System.Text;
using ResolverMaster.Core.Notifications;
using Unity.Notifications;
using Unity.Notifications.Android;
using UnityEditor;
using UnityEngine;

namespace ResolverMaster.Editor
{
    /// <summary>
    /// CM-002: settings of the local notifications (ProjectSettings/NotificationsSettings.asset): the small white icon, no exact alarms,
    /// no re-scheduling at device restart (no extra permission). Part of Setup > Apply Project Settings.
    /// </summary>
    public static class NotificationSetup
    {
        /// <summary>White bell on transparent (Tools/Art/make_icons.py).</summary>
        public const string IconPath = "Assets/Art/Icons/notifications.png";

        [MenuItem("Resolver Master/Setup/Apply Notification Settings")]
        public static void Apply() => Apply(new StringBuilder());

        public static void Apply(StringBuilder log)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(IconPath);
            if (importer == null)
            {
                Debug.LogError("NotificationSetup: " + IconPath + " missing");
                return;
            }
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            NotificationSettings.AndroidSettings.RemoveDrawableResource(AndroidReminderNotificationIds.SmallIcon);
            NotificationSettings.AndroidSettings.AddDrawableResource(AndroidReminderNotificationIds.SmallIcon, icon, NotificationIconType.Small);
            NotificationSettings.AndroidSettings.RescheduleOnDeviceRestart = false;
            NotificationSettings.AndroidSettings.ExactSchedulingOption = 0;
            AssetDatabase.SaveAssets();
            log.Append("\n  notifications: small icon, no exact alarms, no restart receiver");
        }

        public static void ApplyBatch()
        {
            var log = new StringBuilder("NotificationSetup:");
            Apply(log);
            Debug.Log(log.ToString());
        }
    }
}
