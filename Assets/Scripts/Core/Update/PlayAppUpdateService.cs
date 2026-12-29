#if UNITY_ANDROID && !UNITY_EDITOR && RESOLVERMASTER_APPUPDATE
using System;
using System.Collections;
using Google.Play.AppUpdate;
using UnityEngine;

namespace ResolverMaster.Core.Update
{
    /// <summary>Google Play In-App Updates, immediate flow. Phone builds only.</summary>
    public sealed class PlayAppUpdateService : MonoBehaviour, IAppUpdateService
    {
        AppUpdateManager _manager;
        AppUpdateInfo _info;

        public static PlayAppUpdateService Create(Transform parent)
        {
            var go = new GameObject("PlayAppUpdate");
            go.transform.SetParent(parent, false);
            return go.AddComponent<PlayAppUpdateService>();
        }

        public void Check(Action<AppUpdateStatus?> done) => StartCoroutine(CheckRoutine(done));

        public void StartImmediate(Action<AppUpdateResult> finished) => StartCoroutine(UpdateRoutine(finished));

        IEnumerator CheckRoutine(Action<AppUpdateStatus?> done)
        {
            Google.Play.Common.PlayAsyncOperation<AppUpdateInfo, AppUpdateErrorCode> operation;
            try
            {
                _manager ??= new AppUpdateManager();
                operation = _manager.GetAppUpdateInfo();
            }
            catch (Exception e)
            {
                Debug.LogWarning("AppUpdate: " + e.Message);
                done(null);
                yield break;
            }
            yield return operation;
            if (!operation.IsSuccessful)
            {
                Debug.Log("AppUpdate: no information (" + operation.Error + ")");
                done(null);
                yield break;
            }
            _info = operation.GetResult();
            done(new AppUpdateStatus
            {
                Available = _info.UpdateAvailability == UpdateAvailability.UpdateAvailable
                    && _info.IsUpdateTypeAllowed(AppUpdateOptions.ImmediateAppUpdateOptions()),
                InProgress = _info.UpdateAvailability == UpdateAvailability.DeveloperTriggeredUpdateInProgress,
            });
        }

        IEnumerator UpdateRoutine(Action<AppUpdateResult> finished)
        {
            AppUpdateRequest request;
            try
            {
                request = _manager.StartUpdate(_info, AppUpdateOptions.ImmediateAppUpdateOptions());
            }
            catch (Exception e)
            {
                Debug.LogWarning("AppUpdate: " + e.Message);
                finished(AppUpdateResult.Failed);
                yield break;
            }
            yield return request;
            if (request.Error == AppUpdateErrorCode.ErrorUserCanceled || request.Status == Google.Play.AppUpdate.AppUpdateStatus.Canceled)
                finished(AppUpdateResult.Cancelled);
            else if (request.Error != AppUpdateErrorCode.NoError) finished(AppUpdateResult.Failed);
            else finished(AppUpdateResult.Done);
        }
    }
}
#endif
