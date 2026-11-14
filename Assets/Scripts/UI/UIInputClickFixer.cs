using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace ARKlinikNusantara.UI
{
    /// <summary>
    /// Memastikan sistem EventSystem dan input sentuhan/klik tombol UI di Unity Editor & Android
    /// selalu responsif 100% tanpa hambatan:
    /// 1. Mencegah XRUIInputModule membajak EventSystem dan mematikan input sentuhan/mouse.
    /// 2. Memastikan InputSystemUIInputModule selalu aktif dengan default actions.
    /// 3. Menjamin tombol UI pada Canvas Overlay selalu dapat diklik dan disentuh.
    /// </summary>
    [RequireComponent(typeof(EventSystem))]
    public class UIInputClickFixer : MonoBehaviour
    {
        private EventSystem eventSystem;

        private void Awake()
        {
            eventSystem = GetComponent<EventSystem>();
            EnforceTouchAndMouseInputModule();
        }

        private void OnEnable()
        {
            EnforceTouchAndMouseInputModule();
        }

        private void Start()
        {
            EnforceTouchAndMouseInputModule();
        }

        private void Update()
        {
            // Periksa jika ada XRUIInputModule yang disisipkan oleh XR Interaction Toolkit di runtime
            var xrui = GetComponent("UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule");
            if (xrui != null)
            {
                DestroyImmediate(xrui);
                EnforceTouchAndMouseInputModule();
            }
        }

        public void EnforceTouchAndMouseInputModule()
        {
            // 1. Matikan interaksi UI pada semua XRRayInteractor di scene agar tidak memaksa pemasangan XRUIInputModule
            var rayInteractors = FindObjectsByType<UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor>(FindObjectsInactive.Include);
            foreach (var ray in rayInteractors)
            {
                if (ray.enableUIInteraction)
                {
                    ray.enableUIInteraction = false;
                }
            }

            // 2. Hapus XRUIInputModule jika terpasang pada EventSystem ini
            var xrui = GetComponent("UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule");
            if (xrui != null)
            {
                DestroyImmediate(xrui);
            }

            // 3. Pastikan InputSystemUIInputModule aktif dan teregistrasi penuh
#if ENABLE_INPUT_SYSTEM
            var inputModule = GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = gameObject.AddComponent<InputSystemUIInputModule>();
            }

            if (!inputModule.enabled)
            {
                inputModule.enabled = true;
            }

            inputModule.AssignDefaultActions();

            if (inputModule.actionsAsset != null)
            {
                inputModule.actionsAsset.Enable();
            }

            if (inputModule.point.action != null && !inputModule.point.action.enabled)
            {
                inputModule.point.action.Enable();
            }

            if (inputModule.leftClick.action != null && !inputModule.leftClick.action.enabled)
            {
                inputModule.leftClick.action.Enable();
            }
#endif
        }
    }
}
