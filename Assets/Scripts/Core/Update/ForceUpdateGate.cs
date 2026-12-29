using System;

namespace ResolverMaster.Core.Update
{
    /// <summary>What the store says about this installation.</summary>
    public struct AppUpdateStatus
    {
        /// <summary>A newer version can be installed with the immediate flow.</summary>
        public bool Available;
        /// <summary>An immediate update was started and not finished: it must be resumed.</summary>
        public bool InProgress;
    }

    public enum AppUpdateResult
    {
        /// <summary>The flow ended well (on a phone the app restarts before this is read).</summary>
        Done,
        /// <summary>The player closed the store's screen.</summary>
        Cancelled,
        /// <summary>Anything else: never a reason to block.</summary>
        Failed,
    }

    /// <summary>The store's in-app update (Google Play; a fake in tests).</summary>
    public interface IAppUpdateService
    {
        /// <param name="done">Null when the store cannot answer (no network, no Play Store, not installed from it...).</param>
        void Check(Action<AppUpdateStatus?> done);
        /// <summary>Opens the immediate update of the last <see cref="Check"/>.</summary>
        void StartImmediate(Action<AppUpdateResult> finished);
    }

    /// <summary>
    /// CM-002: the forced update. Every newer version is installed at once with the store's immediate flow; a player who closes it finds a
    /// blocking screen until they update. It never blocks by mistake: errors and silence (more than <see cref="CheckTimeout"/>) let the
    /// game run. The store's screen never opens over an ad or a level (<paramref name="canPrompt"/>): it waits.
    /// </summary>
    public sealed class ForceUpdateGate
    {
        public const float CheckTimeout = 6f;

        readonly IAppUpdateService _service;
        readonly Func<bool> _canPrompt;
        int _request;
        float _waited;
        bool _checking, _updating, _pending;

        public ForceUpdateGate(IAppUpdateService service, Func<bool> canPrompt)
        {
            _service = service;
            _canPrompt = canPrompt;
        }

        /// <summary>The blocking screen is up.</summary>
        public bool Blocked { get; private set; }
        /// <summary>An update was found and waits for a menu.</summary>
        public bool Pending => _pending;
        public event Action Changed;

        /// <summary>At start, on every return from the background and from the blocking screen's button.</summary>
        public void Check()
        {
            if (_checking || _updating) return;
            _checking = true;
            _pending = false;
            _waited = 0f;
            int request = ++_request;
            _service.Check(status =>
            {
                if (request != _request || !_checking) return;   // too late: the game is already running
                _checking = false;
                if (status.HasValue && (status.Value.Available || status.Value.InProgress))
                {
                    _pending = true;
                    TryPrompt();
                }
                else SetBlocked(false);
            });
        }

        public void Tick(float seconds)
        {
            if (_checking)
            {
                _waited += seconds;
                if (_waited < CheckTimeout) return;
                _checking = false;
                _request++;
                SetBlocked(false);
            }
            else if (_pending) TryPrompt();
        }

        void TryPrompt()
        {
            if (!_pending || (_canPrompt != null && !_canPrompt())) return;
            _pending = false;
            _updating = true;
            _service.StartImmediate(result =>
            {
                _updating = false;
                SetBlocked(result == AppUpdateResult.Cancelled);
            });
        }

        void SetBlocked(bool blocked)
        {
            if (Blocked == blocked) return;
            Blocked = blocked;
            Changed?.Invoke();
        }
    }
}
