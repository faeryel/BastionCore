using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BastionCore.UI
{
    /// <summary>
    /// Persona 5-inspired uGUI Mesh Effect:
    /// Skews the background Image quad cleanly (-9 to -11 deg) while leaving child TextMeshProUGUI
    /// completely upright and razor-sharp for WCAG-friendly readability.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class PersonaSkew : BaseMeshEffect
    {
        public float SkewX = -0.15f;

        private readonly List<UIVertex> verts = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;

            verts.Clear();
            vh.GetUIVertexStream(verts);

            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = 0; i < verts.Count; i++)
            {
                float y = verts[i].position.y;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            float centerY = (minY + maxY) * 0.5f;

            for (int i = 0; i < verts.Count; i++)
            {
                UIVertex v = verts[i];
                v.position.x += (v.position.y - centerY) * SkewX;
                verts[i] = v;
            }

            vh.Clear();
            vh.AddUIVertexTriangleStream(verts);
        }
    }

    /// <summary>
    /// Persona 5-inspired Snappy Micro-Interaction (140ms unscaled snap):
    /// Slightly scales and tilts buttons on hover for energetic JRPG responsiveness.
    /// </summary>
    public class PersonaButtonSnap : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float HoverScale = 1.045f;
        public float HoverTiltZ = -1.4f;
        public float SnapSpeed = 22f;

        private bool isHovered;
        private bool isPressed;
        private Vector3 baseScale = Vector3.one;
        private float baseRotZ;
        private bool captured;

        private void OnEnable()
        {
            if (!captured)
            {
                baseScale = transform.localScale;
                baseRotZ = transform.localEulerAngles.z;
                if (baseRotZ > 180f) baseRotZ -= 360f;
                captured = true;
            }
            isHovered = false;
            isPressed = false;
            transform.localScale = baseScale;
            transform.localRotation = Quaternion.Euler(0f, 0f, baseRotZ);
        }

        public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
        public void OnPointerExit(PointerEventData eventData) { isHovered = false; isPressed = false; }
        public void OnPointerDown(PointerEventData eventData) => isPressed = true;
        public void OnPointerUp(PointerEventData eventData) => isPressed = false;

        private void Update()
        {
            float targetScale = isPressed ? 0.96f : (isHovered ? HoverScale : 1f);
            float targetTilt = isHovered ? baseRotZ + HoverTiltZ : baseRotZ;

            float t = Mathf.Clamp01(Time.unscaledDeltaTime * SnapSpeed);
            transform.localScale = Vector3.Lerp(transform.localScale, baseScale * targetScale, t);

            float curZ = transform.localEulerAngles.z;
            if (curZ > 180f) curZ -= 360f;
            float nextZ = Mathf.Lerp(curZ, targetTilt, t);
            transform.localRotation = Quaternion.Euler(0f, 0f, nextZ);
        }
    }
}
