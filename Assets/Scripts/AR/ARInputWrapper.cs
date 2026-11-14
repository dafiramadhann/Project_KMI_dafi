using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ARKlinikNusantara.AR
{
    /// <summary>
    /// Abstraksi sistem input untuk mendukung cross-platform (Android Touch & Unity Editor Mouse).
    /// Memungkinkan game AR diuji langsung di Unity Editor Play Mode tanpa physical device.
    /// </summary>
    public static class ARInputWrapper
    {
        private static readonly List<RaycastResult> s_RaycastResults = new List<RaycastResult>();

        /// <summary>
        /// Mengecek apakah posisi kursor/sentuhan berada di atas elemen UI interaktif (Tombol, Modal, dsb).
        /// Mengabaikan panel transparan atau canvas latar belakang agar tidak memblokir tap AR.
        /// </summary>
        public static bool IsPointerOverInteractiveUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null) return false;

            PointerEventData eventData = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };

            s_RaycastResults.Clear();
            EventSystem.current.RaycastAll(eventData, s_RaycastResults);

            for (int i = 0; i < s_RaycastResults.Count; i++)
            {
                var hitObj = s_RaycastResults[i].gameObject;
                if (hitObj == null) continue;

                // Jika elemen memiliki Button, Toggle, Slider, ScrollRect, atau merupakan bagian dari Modal Dialog
                if (hitObj.GetComponentInParent<UnityEngine.UI.Button>() != null ||
                    hitObj.GetComponentInParent<UnityEngine.UI.Toggle>() != null ||
                    hitObj.GetComponentInParent<UnityEngine.UI.Slider>() != null ||
                    hitObj.GetComponentInParent<UnityEngine.UI.ScrollRect>() != null ||
                    hitObj.name.StartsWith("Modal_") ||
                    hitObj.name.Contains("Modal") ||
                    hitObj.name.StartsWith("Btn_") ||
                    hitObj.name.Contains("Button"))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Mengecek apakah terjadi input klik atau sentuhan layar pada frame ini.
        /// Mengembalikan false jika sentuhan berada di atas elemen UI interaktif Canvas.
        /// </summary>
        public static bool TryGetTouchDown(out Vector2 screenPosition)
        {
            screenPosition = Vector2.zero;

            // 1. Cek Touch fisik pada perangkat mobile (Android/iOS)
            if (Input.touchSupported && Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    if (IsPointerOverInteractiveUI(touch.position))
                    {
                        return false;
                    }

                    screenPosition = touch.position;
                    return true;
                }
            }

            // 2. Fallback Mouse Click untuk testing di Unity Editor
            if (Input.GetMouseButtonDown(0))
            {
                if (IsPointerOverInteractiveUI(Input.mousePosition))
                {
                    return false;
                }

                screenPosition = Input.mousePosition;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Melakukan Physics Raycast dari posisi ketukan/klik layar ke objek 3D di dunia nyata/virtual.
        /// </summary>
        public static bool RaycastWorld(Camera camera, Vector2 screenPosition, out RaycastHit hit, float maxDistance = 30f, int layerMask = ~0)
        {
            hit = default;
            if (camera == null) return false;

            Ray ray = camera.ScreenPointToRay(screenPosition);
            return Physics.Raycast(ray, out hit, maxDistance, layerMask);
        }
    }
}
