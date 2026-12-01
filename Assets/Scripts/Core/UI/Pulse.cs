using UnityEngine;

namespace ResolverMaster.Core.UI
{
    /// <summary>
    /// ErNa-017: a gentle, endless "breathing" of an element (e.g. the Challenge card): the scale goes 1 -> 1 + <see cref="Amount"/> -> 1
    /// every <see cref="Period"/> seconds, on real time (pauses and timeScale do not matter). The rest state is scale 1 (previews).
    /// </summary>
    public sealed class Pulse : MonoBehaviour
    {
        public float Amount = 0.025f;
        public float Period = 1.8f;
        float _time;

        /// <summary>Scale at <paramref name="time"/> seconds: a smooth cosine beat, 1 at time 0.</summary>
        public static float ScaleAt(float time, float amount, float period)
        {
            if (period <= 0f || amount <= 0f) return 1f;
            float phase = time / period;
            return 1f + amount * 0.5f * (1f - Mathf.Cos(phase * 2f * Mathf.PI));
        }

        void OnEnable() => _time = 0f;

        void OnDisable() => transform.localScale = Vector3.one;

        void Update()
        {
            _time = (_time + Time.unscaledDeltaTime) % Mathf.Max(0.01f, Period);
            float k = ScaleAt(_time, Amount, Period);
            transform.localScale = new Vector3(k, k, 1f);
        }
    }
}
