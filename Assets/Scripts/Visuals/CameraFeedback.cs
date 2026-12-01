using UnityEngine;

namespace BastionCore.Visuals
{
    /// <summary>
    /// Provides micro screen-shake feedback on hits/bosses and subtle idle camera breathing on Title screen.
    /// Runs smoothly on unscaled time so transitions never freeze.
    /// </summary>
    public class CameraFeedback : MonoBehaviour
    {
        private Vector3 basePosition;
        private float shakeMagnitude;
        private float shakeTimer;
        private float shakeDuration;
        private bool titleIdleMotion;

        private void Awake()
        {
            basePosition = new Vector3(0f, 0f, -10f);
        }

        public void SetTitleIdle(bool active)
        {
            titleIdleMotion = active;
            if (!active && shakeTimer <= 0f)
            {
                transform.position = basePosition;
            }
        }

        public void Shake(float magnitude, float duration)
        {
            if (magnitude > shakeMagnitude || shakeTimer <= 0f)
            {
                shakeMagnitude = magnitude;
                shakeDuration = Mathf.Max(0.05f, duration);
                shakeTimer = shakeDuration;
            }
        }

        private void LateUpdate()
        {
            Vector3 target = basePosition;

            if (titleIdleMotion)
            {
                float t = Time.unscaledTime;
                target.x += Mathf.Sin(t * 0.45f) * 0.35f;
                target.y += Mathf.Cos(t * 0.35f) * 0.22f;
            }

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                float ratio = Mathf.Clamp01(shakeTimer / shakeDuration);
                float currentMag = shakeMagnitude * ratio;
                target.x += Random.Range(-currentMag, currentMag);
                target.y += Random.Range(-currentMag, currentMag);
            }

            transform.position = target;
        }
    }
}
