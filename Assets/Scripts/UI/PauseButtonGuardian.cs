using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TrafficTown2D.Core;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Ensures the top-right Pause button stays above non-modal HUD siblings
    /// and supports Escape (plus P outside Level 5) across all 14 levels.
    /// </summary>
    public sealed class PauseButtonGuardian : MonoBehaviour
    {
        private Action onTogglePause;

        public void Configure(Action toggleAction)
        {
            onTogglePause = toggleAction;
        }

        private void LateUpdate()
        {
            Transform parent = transform.parent;
            if (parent != null && Time.timeScale > 0.01f)
            {
                bool modalVisible = false;
                for (int i = 0; i < parent.childCount; i++)
                {
                    Transform ch = parent.GetChild(i);
                    if (ch != null && ch.gameObject.activeSelf &&
                        (ch.name.Contains("Modal") || ch.name.Contains("Intro") || ch.name.Contains("HowToPlay") || ch.name.Contains("Quiz")))
                    {
                        modalVisible = true;
                        break;
                    }
                }
                if (!modalVisible && transform.GetSiblingIndex() != parent.childCount - 1)
                {
                    transform.SetAsLastSibling();
                }
            }

            if (onTogglePause == null) return;

            bool escapePressed = false;
            bool pPressed = false;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                escapePressed = kb.escapeKey.wasPressedThisFrame;
                pPressed = kb.pKey.wasPressedThisFrame;
            }
            if (!escapePressed && !pPressed)
            {
                try
                {
                    escapePressed = Input.GetKeyDown(KeyCode.Escape);
                    pPressed = Input.GetKeyDown(KeyCode.P);
                }
                catch { }
            }

            bool allowP = SceneManager.GetActiveScene().name != "Level5";
            if (escapePressed || (allowP && pPressed))
            {
                if (!LevelIntroController.HasActiveShowingIntro())
                {
                    onTogglePause.Invoke();
                }
            }
        }
    }
}
