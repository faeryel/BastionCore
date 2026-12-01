using System.Collections.Generic;
using BastionCore.Core;
using UnityEngine;

namespace BastionCore.Visuals
{
    /// <summary>
    /// Renders the Clair Obscur pixel-art stone bastion plaza, concentric antique gold rings,
    /// drifting crimson/gold rose petals (ambient Belle Epoque atmosphere), and crisp range indicator.
    /// </summary>
    public class ArenaRenderer : MonoBehaviour
    {
        private SpriteRenderer rangeIndicator;
        private Transform outerRuneRing;

        private readonly List<PetalDrift> petals = new List<PetalDrift>();

        private class PetalDrift
        {
            public Transform Tr;
            public Vector2 Velocity;
            public float Phase;
            public float SwayAmp;
        }

        public void BuildArena(float heroRingRadius, float spawnRadius)
        {
            // Pixel-art cobblestone bastion disc
            var floorGo = new GameObject("BastionStonePlaza");
            floorGo.transform.SetParent(transform, false);
            var floorSr = floorGo.AddComponent<SpriteRenderer>();
            floorSr.sprite = ProceduralSpriteFactory.GetArenaStoneDisc(160);
            floorSr.sortingOrder = -10;
            floorGo.transform.localScale = Vector3.one * (heroRingRadius * 2.85f);

            // Warm Lumina/Gold dithered aura under the central Monolith
            var glowGo = new GameObject("MonolithAmbientGlow");
            glowGo.transform.SetParent(transform, false);
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = ProceduralSpriteFactory.GetSoftPixelGlow("MonolithGlow", 64, BastionPalette.WithAlpha(BastionPalette.TowerCore, 0.28f));
            glowSr.sortingOrder = -9;
            glowGo.transform.localScale = Vector3.one * 4.8f;

            // Concentric antique gold / crimson pixel rings
            CreateRing("HeroRingGilded", heroRingRadius * 2.0f, BastionPalette.WithAlpha(BastionPalette.ArenaRingGlow, 0.45f), 0.968f, 0.988f, -8, 160);
            outerRuneRing = CreateRing("OuterAstrolabeRing", heroRingRadius * 3.55f, BastionPalette.WithAlpha(BastionPalette.ArenaRing, 0.48f), 0.978f, 0.992f, -8, 192).transform;
            CreateRing("PaintressPerimeter", spawnRadius * 1.82f, BastionPalette.WithAlpha(BastionPalette.EnemyBoss, 0.30f), 0.985f, 0.996f, -8, 224);

            // Subtle gilded cardinal lines
            CreateAxisLine("CardinalH", new Vector3(spawnRadius * 1.78f, 0.04f, 1f), BastionPalette.WithAlpha(BastionPalette.ArenaRing, 0.24f), -9);
            CreateAxisLine("CardinalV", new Vector3(0.04f, spawnRadius * 1.78f, 1f), BastionPalette.WithAlpha(BastionPalette.ArenaRing, 0.24f), -9);

            // Ambient Clair Obscur crimson petals & golden lumina motes
            BuildDriftingPetals(28);

            // Dynamic pixel range ring for selected defender
            var rangeGo = new GameObject("SelectedRangeIndicator");
            rangeGo.transform.SetParent(transform, false);
            rangeIndicator = rangeGo.AddComponent<SpriteRenderer>();
            rangeIndicator.sprite = ProceduralSpriteFactory.GetPixelRing("RangeRing_PA", 192, BastionPalette.GoldAccent, 0.975f, 0.995f);
            rangeIndicator.sortingOrder = -5;
            rangeGo.SetActive(false);
        }

        private void BuildDriftingPetals(int count)
        {
            var container = new GameObject("ChiaroscuroPetals").transform;
            container.SetParent(transform, false);

            Sprite rosePetal = ProceduralSpriteFactory.GetPetalSprite("Petal_Crimson", BastionPalette.WithAlpha(BastionPalette.EnemyGrunt, 0.72f));
            Sprite goldMote = ProceduralSpriteFactory.GetPetalSprite("Petal_Gold", BastionPalette.WithAlpha(BastionPalette.GoldAccent, 0.75f));
            Sprite luminaMote = ProceduralSpriteFactory.GetPetalSprite("Petal_Lumina", BastionPalette.WithAlpha(BastionPalette.TowerCore, 0.55f));

            for (int i = 0; i < count; i++)
            {
                var pGo = new GameObject($"Petal_{i}");
                pGo.transform.SetParent(container, false);
                pGo.transform.position = new Vector3(Random.Range(-11.5f, 11.5f), Random.Range(-6.5f, 6.5f), 0f);

                var sr = pGo.AddComponent<SpriteRenderer>();
                sr.sprite = (i % 5 == 0) ? luminaMote : (i % 2 == 0 ? rosePetal : goldMote);
                sr.sortingOrder = -6;
                float scale = (i % 3 == 0) ? 0.65f : 0.45f;
                pGo.transform.localScale = Vector3.one * scale;

                petals.Add(new PetalDrift
                {
                    Tr = pGo.transform,
                    Velocity = new Vector2(Random.Range(0.28f, 0.72f), Random.Range(-0.42f, -0.14f)),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    SwayAmp = Random.Range(0.18f, 0.48f)
                });
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (outerRuneRing != null)
            {
                outerRuneRing.Rotate(0f, 0f, 3f * dt);
            }

            float now = Time.unscaledTime;
            for (int i = 0; i < petals.Count; i++)
            {
                PetalDrift p = petals[i];
                if (p.Tr == null) continue;
                Vector3 pos = p.Tr.position;
                pos.x += (p.Velocity.x + Mathf.Sin(now * 1.4f + p.Phase) * p.SwayAmp) * dt;
                pos.y += p.Velocity.y * dt;

                if (pos.x > 12.2f) pos.x = -12.2f;
                if (pos.y < -7.2f) pos.y = 7.2f;
                p.Tr.position = pos;
            }
        }

        public void ShowRangeIndicator(Vector3 position, float radius, Color tint)
        {
            if (rangeIndicator == null) return;
            rangeIndicator.transform.position = new Vector3(position.x, position.y, 0f);
            rangeIndicator.transform.localScale = Vector3.one * (radius * 2f);
            rangeIndicator.color = BastionPalette.WithAlpha(tint, 0.70f);
            rangeIndicator.gameObject.SetActive(true);
        }

        public void HideRangeIndicator()
        {
            if (rangeIndicator != null) rangeIndicator.gameObject.SetActive(false);
        }

        private GameObject CreateRing(string name, float diameter, Color color, float innerR, float outerR, int sortingOrder, int resolution)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteFactory.GetPixelRing(name, resolution, color, innerR, outerR);
            sr.sortingOrder = sortingOrder;
            go.transform.localScale = Vector3.one * diameter;
            return go;
        }

        private void CreateAxisLine(string name, Vector3 scale, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteFactory.GetSolidSquare();
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            go.transform.localScale = scale;
        }
    }
}
