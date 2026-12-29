#if UNITY_ANDROID && RESOLVERMASTER_NOTIFICATIONS
using System;
using Unity.Notifications.Android;
using UnityEngine;

namespace ResolverMaster.Core.Notifications
{
    /// <summary>Local notifications of Android (Unity Mobile Notifications). Inexact alarms only.</summary>
    public sealed class AndroidReminderNotifications : MonoBehaviour, ILocalNotifications
    {
        const string Channel = "daily_reminder";
        PermissionRequest _request;
        Action<bool> _done;

        public static AndroidReminderNotifications Create(Transform parent, string channelName)
        {
            var go = new GameObject("ReminderNotifications");
            go.transform.SetParent(parent, false);
            var service = go.AddComponent<AndroidReminderNotifications>();
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel(Channel, channelName, channelName, Importance.Default));
            return service;
        }

        public bool Allowed => AndroidNotificationCenter.UserPermissionToPost == PermissionStatus.Allowed;

        public void RequestPermission(Action<bool> done)
        {
            _done = done;
            _request = new PermissionRequest();
        }

        void Update()
        {
            if (_request == null || _request.Status == PermissionStatus.RequestPending) return;
            _request = null;
            var done = _done;
            _done = null;
            done?.Invoke(Allowed);
        }

        public void CancelAll() => AndroidNotificationCenter.CancelAllNotifications();

        public void Schedule(int id, DateTime when, string title, string text) =>
            AndroidNotificationCenter.SendNotificationWithExplicitID(
                new AndroidNotification { Title = title, Text = text, FireTime = when, SmallIcon = AndroidReminderNotificationIds.SmallIcon, ShouldAutoCancel = true },
                Channel, id);
    }
}
#endif
