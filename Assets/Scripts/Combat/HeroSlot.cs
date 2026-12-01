using BastionCore.Core;
using BastionCore.Visuals;
using UnityEngine;

namespace BastionCore.Combat
{
    /// <summary>
    /// Tactical placement pedestal orbiting the Main Tower.
    /// Highlights during Hero placement mode and holds at most one HeroBase instance.
    /// </summary>
    public class HeroSlot : MonoBehaviour
    {
        public int SlotIndex { get; private set; }
        public HeroBase PlacedHero { get; private set; }
        public bool IsOccupied => PlacedHero != null;

        private SpriteRenderer padRenderer;
        private SpriteRenderer highlightRing;
        private bool placementHighlight;
        private Color highlightColor = BastionPalette.GoldAccent;

        public void Initialize(int index, Vector3 worldPos)
        {
            SlotIndex = index;
            transform.position = worldPos;

            padRenderer = gameObject.AddComponent<SpriteRenderer>();
            padRenderer.sprite = ProceduralSpriteFactory.GetHeroSlotSprite();
            padRenderer.sortingOrder = -3;
            transform.localScale = Vector3.one * 1.05f;

            var ringGo = new GameObject("PlacementHighlight");
            ringGo.transform.SetParent(transform, false);
            highlightRing = ringGo.AddComponent<SpriteRenderer>();
            highlightRing.sprite = ProceduralSpriteFactory.GetPixelRing("SlotHighlight_PA", 32, Color.white, 0.80f, 0.98f);
            highlightRing.sortingOrder = -2;
            ringGo.transform.localScale = Vector3.one * 1.24f;
            ringGo.SetActive(false);
        }

        public void SetPlacementHighlight(bool active, Color color)
        {
            placementHighlight = active && !IsOccupied;
            highlightColor = color;
            if (highlightRing != null)
            {
                highlightRing.gameObject.SetActive(placementHighlight);
                highlightRing.color = color;
            }
        }

        public void AssignHero(HeroBase hero)
        {
            PlacedHero = hero;
            if (highlightRing != null) highlightRing.gameObject.SetActive(false);
            placementHighlight = false;
        }

        public void ClearHero()
        {
            if (PlacedHero != null)
            {
                Destroy(PlacedHero.gameObject);
                PlacedHero = null;
            }
            SetPlacementHighlight(false, BastionPalette.GoldAccent);
        }

        private void Update()
        {
            if (placementHighlight && highlightRing != null)
            {
                float pulse = 1.18f + Mathf.Sin(Time.unscaledTime * 6f) * 0.08f;
                highlightRing.transform.localScale = Vector3.one * pulse;
                highlightRing.color = BastionPalette.WithAlpha(highlightColor, 0.65f + Mathf.Sin(Time.unscaledTime * 6f) * 0.25f);
            }
        }
    }
}
