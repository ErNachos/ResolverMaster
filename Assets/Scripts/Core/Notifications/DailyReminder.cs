using System;
using System.Collections.Generic;
using ResolverMaster.Core.Challenge;
using ResolverMaster.Core.Localization;
using ResolverMaster.Core.Save;

namespace ResolverMaster.Core.Notifications
{
    /// <summary>The phone's local notifications: only what the daily challenge reminder needs. No server, nothing is collected.</summary>
    public interface ILocalNotifications
    {
        /// <summary>The system lets the app post notifications (Android 13+: the permission was granted).</summary>
        bool Allowed { get; }
        /// <summary>Asks the system for the permission (at once "true" where none is needed).</summary>
        void RequestPermission(Action<bool> done);
        void CancelAll();
        /// <summary>An inexact notification (no exact alarm); a tap opens the app.</summary>
        void Schedule(int id, DateTime when, string title, string text);
    }

    public static class AndroidReminderNotificationIds
    {
        /// <summary>Drawable registered by the editor setup (white silhouette).</summary>
        public const string SmallIcon = "reminder_small";
    }

    /// <summary>One reminder to schedule; <see cref="Streak"/> is 0 when the text must not mention a streak.</summary>
    public struct PlannedReminder
    {
        public DateTime When;
        public int Streak;
    }

    /// <summary>
    /// CM-002: when to remind of the daily challenge, pure rules: at most one a day around 18:00 of the phone, none today once a daily
    /// challenge was played (or after 18:00), for the next <see cref="Days"/> days. The app plans again at every start, resume and
    /// finished challenge; if it is never opened again the reminders simply run out.
    /// </summary>
    public static class ReminderPlanner
    {
        public const int Days = 7;
        public const int Hour = 18;
        /// <summary>A streak is worth naming from this length on.</summary>
        public const int MinStreak = 2;

        public static List<PlannedReminder> Plan(DateTime now, bool on, bool playedToday, Func<DateTime, int> streakOn)
        {
            var plan = new List<PlannedReminder>();
            if (!on) return plan;
            var today = now.Date;
            int first = playedToday || now >= today.AddHours(Hour) ? 1 : 0;
            for (int i = first; i < first + Days; i++)
            {
                var day = today.AddDays(i);
                int streak = streakOn?.Invoke(day) ?? 0;
                plan.Add(new PlannedReminder { When = day.AddHours(Hour), Streak = streak >= MinStreak ? streak : 0 });
            }
            return plan;
        }

        /// <summary>A daily challenge of any game was started or played on <paramref name="day"/> (YYYYMMDD).</summary>
        public static bool PlayedOn(SaveData data, int day)
        {
            if (data.settings.dailyPlayedDay == day) return true;
            foreach (var s in data.challenge.daily)
                if (s.lastStartedDay == day) return true;
            return false;
        }

        /// <summary>The longest streak (of any game) still alive on <paramref name="day"/> if today's challenge is played then.</summary>
        public static int StreakOn(SaveData data, int day)
        {
            int best = 0;
            foreach (var s in data.challenge.daily)
                if (s.streak > best && s.lastCompletedDay != 0
                    && DailyChallenge.DayIndex(day) - DailyChallenge.DayIndex(s.lastCompletedDay) == 1) best = s.streak;
            return best;
        }
    }

    /// <summary>
    /// The daily challenge reminder of the app: the player's consent (popup after the first daily challenge, or the Settings switch),
    /// the system permission and the planning. Off until the player accepts.
    /// </summary>
    public sealed class DailyReminder
    {
        public const string TitleKey = "reminder.title", TextKey = "reminder.text", StreakTextKey = "reminder.text.streak";

        readonly ILocalNotifications _notifications;
        readonly SaveData _data;
        readonly Func<Localizer> _loc;
        readonly Func<DateTime> _clock;
        readonly Action _save;

        public DailyReminder(ILocalNotifications notifications, SaveData data, Func<Localizer> loc, Func<DateTime> clock, Action save)
        {
            _notifications = notifications;
            _data = data;
            _loc = loc;
            _clock = clock;
            _save = save;
        }

        /// <summary>The switch as shown: chosen by the player and still allowed by the system.</summary>
        public bool IsOn => _data.settings.reminder && _notifications.Allowed;

        /// <summary>The popup is shown once only, and never to who already switched the reminder on.</summary>
        public bool ShouldAsk => !_data.settings.reminderAsked && !_data.settings.reminder;

        public void MarkAsked()
        {
            _data.settings.reminderAsked = true;
            _save?.Invoke();
        }

        /// <summary>The player accepted: asks the system; <paramref name="done"/> = whether the reminder is now on.</summary>
        public void Enable(Action<bool> done)
        {
            _data.settings.reminderAsked = true;
            _notifications.RequestPermission(granted =>
            {
                _data.settings.reminder = granted;
                _save?.Invoke();
                Refresh();
                done?.Invoke(granted);
            });
        }

        public void Disable()
        {
            _data.settings.reminder = false;
            _save?.Invoke();
            Refresh();
        }

        /// <summary>A daily challenge was played now: no reminder for today any more.</summary>
        public void MarkPlayed()
        {
            _data.settings.dailyPlayedDay = DailyChallenge.DayKey(_clock());
            Refresh();
        }

        /// <summary>Cancels and plans again (start, resume, after a challenge, language or switch changed).</summary>
        public void Refresh()
        {
            _notifications.CancelAll();
            var now = _clock();
            var plan = ReminderPlanner.Plan(now, IsOn, ReminderPlanner.PlayedOn(_data, DailyChallenge.DayKey(now)),
                day => ReminderPlanner.StreakOn(_data, DailyChallenge.DayKey(day)));
            var loc = _loc();
            for (int i = 0; i < plan.Count; i++)
                _notifications.Schedule(i + 1, plan[i].When, loc.Get(TitleKey),
                    plan[i].Streak > 0 ? string.Format(loc.Get(StreakTextKey), plan[i].Streak) : loc.Get(TextKey));
        }
    }
}
