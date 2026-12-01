using BastionCore.Combat;
using BastionCore.Core;
using BastionCore.Enemies;
using BastionCore.Visuals;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace BastionCore.UI
{
    /// <summary>
    /// Single clean composition root placed in Assets/Scenes/BastionCore.unity.
    /// Wires all Managers, Object Pools, Arena, MainTower, HeroSlots, EventSystem, and UI at startup.
    /// </summary>
    public class GameBootstrapper : MonoBehaviour
    {
        public GameManager GameManagerInstance { get; private set; }

        private void Awake()
        {
            EnsureEventSystem();

            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            if (cam.GetComponent<UnityEngine.Rendering.Universal.PixelPerfectCamera>() == null)
            {
                cam.orthographicSize = 8.4375f;
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BastionPalette.ArenaDeep;

            var camFeedback = cam.GetComponent<CameraFeedback>();
            if (camFeedback == null) camFeedback = cam.gameObject.AddComponent<CameraFeedback>();

            // Core Managers
            var poolMgr = CreateChild<ObjectPoolManager>("ObjectPoolManager");
            var econMgr = CreateChild<EconomyManager>("EconomyManager");
            var audioMgr = CreateChild<ProceduralAudioManager>("ProceduralAudioManager");
            var floatingText = CreateChild<FloatingTextManager>("FloatingTextManager");
            floatingText.Initialize(poolMgr);

            // Pre-register combat effect pools
            poolMgr.RegisterPool(Projectile.PoolKey, () => new GameObject("Projectile", typeof(Projectile)), 32);
            poolMgr.RegisterPool(ExplosionRingEffect.PoolKey, () => new GameObject("ExplosionRing", typeof(ExplosionRingEffect)), 10);
            poolMgr.RegisterPool(LightningBeamEffect.PoolKey, () => new GameObject("LightningBeam", typeof(LightningBeamEffect)), 10);
            poolMgr.RegisterPool(MeleeSlashEffect.PoolKey, () => new GameObject("MeleeSlash", typeof(MeleeSlashEffect)), 12);

            // Arena visuals
            var arena = CreateChild<ArenaRenderer>("ArenaRenderer");
            arena.BuildArena(GameManager.HeroRingRadius, 8.8f);

            // Main Tower at center (0, 0, 0)
            var towerGo = new GameObject("MainTower");
            towerGo.transform.position = Vector3.zero;
            var mainTower = towerGo.AddComponent<MainTower>();
            mainTower.SetCameraFeedback(camFeedback);

            // Wave Manager
            var waveMgr = CreateChild<WaveManager>("WaveManager");
            waveMgr.Initialize(poolMgr, econMgr, mainTower, floatingText, audioMgr, camFeedback, 8.8f);

            // Bind MainTower dependencies
            mainTower.BindSystems(waveMgr, poolMgr, econMgr, audioMgr, floatingText);

            // GameManager
            var gm = CreateChild<GameManager>("GameManager");
            gm.Initialize(econMgr, poolMgr, waveMgr, mainTower, arena, floatingText, audioMgr, camFeedback);
            GameManagerInstance = gm;

            // UI Controller
            var uiCtrl = CreateChild<BastionUIController>("BastionUIController");
            uiCtrl.Initialize(gm, cam);
        }

        private T CreateChild<T>(string objName) where T : Component
        {
            var go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(esGo);
        }
    }
}
