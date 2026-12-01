using System.Collections.Generic;
using BastionCore.Core;
using TMPro;
using UnityEngine;

namespace BastionCore.Visuals
{
    /// <summary>
    /// Pooled floating combat text manager for damage numbers, coin gains, and upgrade notifications.
    /// Uses ObjectPoolManager (Dictionary of Queues) for zero-GC runtime feedback.
    /// </summary>
    public class FloatingTextManager : MonoBehaviour
    {
        private const string PoolKey = "FloatingText";
        private ObjectPoolManager poolManager;
        private readonly List<ActivePopup> activePopups = new List<ActivePopup>();

        private class ActivePopup
        {
            public GameObject Go;
            public TextMeshPro Text;
            public Vector3 Velocity;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        public void Initialize(ObjectPoolManager pool)
        {
            poolManager = pool;
            poolManager.RegisterPool(PoolKey, CreatePopupObject, 18);
        }

        public void Show(Vector3 worldPosition, string message, Color color, float fontSize = 3.2f, float duration = 0.7f)
        {
            if (poolManager == null || !poolManager.HasPool(PoolKey)) return;

            Vector3 jitter = new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0.1f, 0.32f), 0f);
            GameObject go = poolManager.Spawn(PoolKey, worldPosition + jitter, Quaternion.identity);
            var tmp = go.GetComponent<TextMeshPro>();
            tmp.text = message;
            tmp.fontSize = fontSize;
            tmp.color = color;

            activePopups.Add(new ActivePopup
            {
                Go = go,
                Text = tmp,
                Velocity = new Vector3(Random.Range(-0.3f, 0.3f), 1.35f, 0f),
                Elapsed = 0f,
                Duration = duration,
                BaseColor = color
            });
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = activePopups.Count - 1; i >= 0; i--)
            {
                ActivePopup p = activePopups[i];
                if (p.Go == null || !p.Go.activeSelf)
                {
                    activePopups.RemoveAt(i);
                    continue;
                }

                p.Elapsed += dt;
                float t = Mathf.Clamp01(p.Elapsed / p.Duration);
                p.Go.transform.position += p.Velocity * dt;
                p.Velocity *= 0.96f;

                Color c = p.BaseColor;
                c.a = 1f - t * t;
                p.Text.color = c;

                if (p.Elapsed >= p.Duration)
                {
                    poolManager.Despawn(PoolKey, p.Go);
                    activePopups.RemoveAt(i);
                }
            }
        }

        private GameObject CreatePopupObject()
        {
            var go = new GameObject("FloatingText");
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.sortingOrder = 60;
            tmp.rectTransform.sizeDelta = new Vector2(4f, 1.2f);
            return go;
        }
    }
}
