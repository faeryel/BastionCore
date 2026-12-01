using System.Collections.Generic;
using BastionCore.Core;
using UnityEngine;

namespace BastionCore.Visuals
{
    /// <summary>
    /// Renders the Clair Obscur pixel-art Forest Clearing battlefield:
    /// lush mossy glade grass with wildflowers, an ancient stone sanctuary disc around the central Monolith,
    /// an enclosing ring of pixel-art evergreen & crimson-autumn forest trees, mossy rocks,
    /// drifting rose/gold leaves, and a crisp range indicator.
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
            // 1. Full-screen Pixel-Art Forest Clearing Backdrop
            var bgGo = new GameObject("ForestClearingGround");
            bgGo.transform.SetParent(transform, false);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = ProceduralSpriteFactory.GetForestClearingBackdrop(320, 180);
            bgSr.sortingOrder = -20;
            // Scale cleanly to fill 100% edge-to-edge across all 16:9 / ultrawide viewports
            bgGo.transform.localScale = new Vector3(2.05f, 2.05f, 1f);

            // 2. Ancient mossy stone sanctuary platform around the central Monolith
            var floorGo = new GameObject("BastionStoneSanctuary");
            floorGo.transform.SetParent(transform, false);
            var floorSr = floorGo.AddComponent<SpriteRenderer>();
            floorSr.sprite = ProceduralSpriteFactory.GetArenaStoneDisc(160);
            floorSr.sortingOrder = -12;
            floorGo.transform.localScale = Vector3.one * 3.8f;

            // Warm Lumina glow under the Monolith
            var glowGo = new GameObject("MonolithAmbientGlow");
            glowGo.transform.SetParent(transform, false);
            var glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = ProceduralSpriteFactory.GetSoftPixelGlow("MonolithGlow", 64, BastionPalette.WithAlpha(BastionPalette.TowerCore, 0.25f));
            glowSr.sortingOrder = -11;
            glowGo.transform.localScale = Vector3.one * 4.4f;

            // Subtle gilded sanctuary & spawn perimeter rings
            outerRuneRing = CreateRing("ClearingSanctuaryRing", 6.2f, BastionPalette.WithAlpha(BastionPalette.ArenaRingGlow, 0.34f), 0.980f, 0.994f, -10, 192).transform;
            CreateRing("ClearingEdgeRing", spawnRadius * 1.68f, BastionPalette.WithAlpha(BastionPalette.EnemyBoss, 0.22f), 0.986f, 0.996f, -10, 224);

            // 3. Enclosing Pixel-Art Forest Treeline & Mossy Rocks framing the open clearing!
            BuildForestTreeline();

            // 4. Drifting crimson-autumn petals & golden lumina motes
            BuildDriftingPetals(30);

            // 5. Dynamic pixel range ring for selected defender / placement ghost
            var rangeGo = new GameObject("SelectedRangeIndicator");
            rangeGo.transform.SetParent(transform, false);
            rangeIndicator = rangeGo.AddComponent<SpriteRenderer>();
            rangeIndicator.sprite = ProceduralSpriteFactory.GetPixelRing("RangeRing_PA", 192, BastionPalette.GoldAccent, 0.975f, 0.995f);
            rangeIndicator.sortingOrder = -5;
            rangeGo.SetActive(false);
        }

        private void BuildForestTreeline()
        {
            var forestRoot = new GameObject("ForestTreeline").transform;
            forestRoot.SetParent(transform, false);

            Sprite pineTree = ProceduralSpriteFactory.GetPixelTreeSprite(
                "Pine",
                new Color(0.08f, 0.16f, 0.12f, 1f),
                new Color(0.14f, 0.26f, 0.18f, 1f),
                new Color(0.22f, 0.39f, 0.26f, 1f));

            Sprite emeraldOak = ProceduralSpriteFactory.GetPixelTreeSprite(
                "Oak",
                new Color(0.10f, 0.20f, 0.13f, 1f),
                new Color(0.18f, 0.34f, 0.21f, 1f),
                new Color(0.30f, 0.49f, 0.30f, 1f));

            Sprite crimsonTree = ProceduralSpriteFactory.GetPixelTreeSprite(
                "Crimson",
                new Color(0.34f, 0.10f, 0.15f, 1f),
                new Color(0.58f, 0.17f, 0.24f, 1f),
                new Color(0.84f, 0.36f, 0.32f, 1f));

            Sprite goldTree = ProceduralSpriteFactory.GetPixelTreeSprite(
                "Gilded",
                new Color(0.42f, 0.28f, 0.12f, 1f),
                new Color(0.68f, 0.48f, 0.20f, 1f),
                new Color(0.90f, 0.72f, 0.36f, 1f));

            Sprite[] treeVariants = { pineTree, emeraldOak, pineTree, crimsonTree, emeraldOak, goldTree };
            Sprite rockSprite = ProceduralSpriteFactory.GetPixelRockSprite();

            // Place an organic outer ring of 30 trees framing the open clearing (leaving the center completely open!)
            System.Random rng = new System.Random(2026);
            int treeCount = 30;
            for (int i = 0; i < treeCount; i++)
            {
                float angle = (i / (float)treeCount) * Mathf.PI * 2f + (float)(rng.NextDouble() - 0.5) * 0.12f;
                float rx = 11.4f + (float)rng.NextDouble() * 2.4f;
                float ry = 6.7f + (float)rng.NextDouble() * 1.4f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry, 0f);

                var tGo = new GameObject($"ForestTree_{i}");
                tGo.transform.SetParent(forestRoot, false);
                tGo.transform.position = pos;

                var sr = tGo.AddComponent<SpriteRenderer>();
                sr.sprite = treeVariants[i % treeVariants.Length];
                sr.flipX = (i % 2 == 0);
                // Y-sort trees slightly behind gameplay units so clearing reads cleanly
                sr.sortingOrder = -7 - Mathf.RoundToInt(pos.y);

                float scale = 1.25f + (float)rng.NextDouble() * 0.45f;
                tGo.transform.localScale = Vector3.one * scale;
            }

            // Extra corner grove clusters so corners feel deeply forested
            Vector2[] cornerTrees =
            {
                new Vector2(-13.2f, 6.8f), new Vector2(-12.2f, 5.2f), new Vector2(-13.5f, -5.8f), new Vector2(-11.8f, -6.5f),
                new Vector2(13.2f, 6.8f),  new Vector2(12.2f, 5.2f),  new Vector2(13.5f, -5.8f),  new Vector2(11.8f, -6.5f),
                new Vector2(-13.8f, 1.5f), new Vector2(-13.6f, -2.0f), new Vector2(13.8f, 1.5f),  new Vector2(13.6f, -2.0f)
            };
            for (int i = 0; i < cornerTrees.Length; i++)
            {
                var tGo = new GameObject($"CornerTree_{i}");
                tGo.transform.SetParent(forestRoot, false);
                tGo.transform.position = new Vector3(cornerTrees[i].x, cornerTrees[i].y, 0f);
                var sr = tGo.AddComponent<SpriteRenderer>();
                sr.sprite = treeVariants[(i + 2) % treeVariants.Length];
                sr.sortingOrder = -8;
                tGo.transform.localScale = Vector3.one * 1.55f;
            }

            // Mossy forest boulders scattered near the clearing rim
            Vector2[] rockSpots =
            {
                new Vector2(-8.6f, 4.4f), new Vector2(8.8f, 4.1f),
                new Vector2(-9.1f, -3.6f), new Vector2(8.4f, -3.9f),
                new Vector2(-5.4f, 5.5f), new Vector2(5.9f, -5.1f)
            };
            for (int i = 0; i < rockSpots.Length; i++)
            {
                var rGo = new GameObject($"MossyRock_{i}");
                rGo.transform.SetParent(forestRoot, false);
                rGo.transform.position = new Vector3(rockSpots[i].x, rockSpots[i].y, 0f);
                var sr = rGo.AddComponent<SpriteRenderer>();
                sr.sprite = rockSprite;
                sr.flipX = (i % 2 == 1);
                sr.sortingOrder = -9;
                rGo.transform.localScale = Vector3.one * (0.95f + (i % 3) * 0.2f);
            }
        }

        private void BuildDriftingPetals(int count)
        {
            var container = new GameObject("ChiaroscuroLeaves").transform;
            container.SetParent(transform, false);

            Sprite rosePetal = ProceduralSpriteFactory.GetPetalSprite("Petal_Crimson", BastionPalette.WithAlpha(BastionPalette.EnemyGrunt, 0.78f));
            Sprite goldMote = ProceduralSpriteFactory.GetPetalSprite("Petal_Gold", BastionPalette.WithAlpha(BastionPalette.GoldAccent, 0.80f));
            Sprite luminaMote = ProceduralSpriteFactory.GetPetalSprite("Petal_Lumina", BastionPalette.WithAlpha(BastionPalette.TowerCore, 0.60f));

            for (int i = 0; i < count; i++)
            {
                var pGo = new GameObject($"Leaf_{i}");
                pGo.transform.SetParent(container, false);
                pGo.transform.position = new Vector3(Random.Range(-12.5f, 12.5f), Random.Range(-7f, 7f), 0f);

                var sr = pGo.AddComponent<SpriteRenderer>();
                sr.sprite = (i % 5 == 0) ? luminaMote : (i % 2 == 0 ? rosePetal : goldMote);
                sr.sortingOrder = 15; // Gentle foreground leaves floating over the clearing!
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
                outerRuneRing.Rotate(0f, 0f, 2.5f * dt);
            }

            float now = Time.unscaledTime;
            for (int i = 0; i < petals.Count; i++)
            {
                PetalDrift p = petals[i];
                if (p.Tr == null) continue;
                Vector3 pos = p.Tr.position;
                pos.x += (p.Velocity.x + Mathf.Sin(now * 1.4f + p.Phase) * p.SwayAmp) * dt;
                pos.y += p.Velocity.y * dt;

                if (pos.x > 13.0f) pos.x = -13.0f;
                if (pos.y < -7.5f) pos.y = 7.5f;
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
    }
}
