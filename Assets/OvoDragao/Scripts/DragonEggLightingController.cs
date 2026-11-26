using System;
using System.Collections;
using System.IO;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OvoDragao
{
    public enum LightingPreset
    {
        Frontal = 0,
        Lateral = 1,
        Superior = 2,
        Colorida = 3,
        Contraluz = 4
    }

    public class DragonEggLightingController : MonoBehaviour
    {
        [Header("Estado Atual")]
        [SerializeField] private LightingPreset currentPreset = LightingPreset.Lateral;
        [SerializeField] private bool normalMapEnabled = true;
        [SerializeField] private bool showHud = true;

        [Header("Referências do Ovo")]
        [SerializeField] private Renderer[] eggRenderers;
        [SerializeField] private Material materialWithNormal;
        [SerializeField] private Material materialWithoutNormal;

        [Header("Luzes por Preset")]
        [SerializeField] private Light[] frontalLights;
        [SerializeField] private Light[] lateralLights;
        [SerializeField] private Light[] superiorLights;
        [SerializeField] private Light[] coloridaLights;
        [SerializeField] private Light[] contraluzLights;

        [Header("Capturas")]
        [SerializeField] private string capturesFolderName = "Capturas";

        private bool _isCapturing;
        private bool _hideHudForCapture;

        public LightingPreset CurrentPreset => currentPreset;
        public bool NormalMapEnabled => normalMapEnabled;

        private void Start()
        {
            ApplyPreset(currentPreset);
            ApplyNormalMapState(normalMapEnabled);
        }

        private void OnValidate()
        {
            if (!Application.isPlaying)
            {
                ApplyPreset(currentPreset);
                ApplyNormalMapState(normalMapEnabled);
            }
        }

        private void Update()
        {
            if (WasKeyPressed(KeyCode.Alpha1)) ApplyPreset(LightingPreset.Frontal);
            else if (WasKeyPressed(KeyCode.Alpha2)) ApplyPreset(LightingPreset.Lateral);
            else if (WasKeyPressed(KeyCode.Alpha3)) ApplyPreset(LightingPreset.Superior);
            else if (WasKeyPressed(KeyCode.Alpha4)) ApplyPreset(LightingPreset.Colorida);
            else if (WasKeyPressed(KeyCode.Alpha5)) ApplyPreset(LightingPreset.Contraluz);
            else if (WasKeyPressed(KeyCode.N)) ToggleNormalMap();
            else if (WasKeyPressed(KeyCode.P))
            {
                if (IsShiftHeld()) CaptureAllExpectedScreenshots();
                else CaptureScreenshot();
            }
        }

        private static bool IsShiftHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                return kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#else
            return false;
#endif
        }

        private static bool WasKeyPressed(KeyCode key)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                switch (key)
                {
                    case KeyCode.Alpha1: return kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame;
                    case KeyCode.Alpha2: return kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame;
                    case KeyCode.Alpha3: return kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame;
                    case KeyCode.Alpha4: return kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame;
                    case KeyCode.Alpha5: return kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame;
                    case KeyCode.N: return kb.nKey.wasPressedThisFrame;
                    case KeyCode.P: return kb.pKey.wasPressedThisFrame;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(key);
#else
            return false;
#endif
        }

        public void ApplyPreset(LightingPreset preset)
        {
            currentPreset = preset;

            // Desativa todas as luzes anteriores primeiro
            SetLightsActive(frontalLights, false);
            SetLightsActive(lateralLights, false);
            SetLightsActive(superiorLights, false);
            SetLightsActive(coloridaLights, false);
            SetLightsActive(contraluzLights, false);

            // Ativa apenas as luzes do preset escolhido
            switch (preset)
            {
                case LightingPreset.Frontal:
                    SetLightsActive(frontalLights, true);
                    break;
                case LightingPreset.Lateral:
                    SetLightsActive(lateralLights, true);
                    break;
                case LightingPreset.Superior:
                    SetLightsActive(superiorLights, true);
                    break;
                case LightingPreset.Colorida:
                    SetLightsActive(coloridaLights, true);
                    break;
                case LightingPreset.Contraluz:
                    SetLightsActive(contraluzLights, true);
                    break;
            }
        }

        public void ApplyNormalMapState(bool enabled)
        {
            normalMapEnabled = enabled;
            Material targetMat = normalMapEnabled ? materialWithNormal : materialWithoutNormal;
            if (targetMat == null || eggRenderers == null) return;

            foreach (var r in eggRenderers)
            {
                if (r != null)
                {
                    r.sharedMaterial = targetMat;
                }
            }
        }

        [ContextMenu("Preset 1 - Frontal")]
        public void SetPresetFrontal() => ApplyPreset(LightingPreset.Frontal);

        [ContextMenu("Preset 2 - Lateral Rasante")]
        public void SetPresetLateral() => ApplyPreset(LightingPreset.Lateral);

        [ContextMenu("Preset 3 - Superior")]
        public void SetPresetSuperior() => ApplyPreset(LightingPreset.Superior);

        [ContextMenu("Preset 4 - Colorida")]
        public void SetPresetColorida() => ApplyPreset(LightingPreset.Colorida);

        [ContextMenu("Preset 5 - Contraluz")]
        public void SetPresetContraluz() => ApplyPreset(LightingPreset.Contraluz);

        [ContextMenu("Alternar Normal Map (N)")]
        public void ToggleNormalMap() => ApplyNormalMapState(!normalMapEnabled);

        [ContextMenu("Capturar PNG (P)")]
        public void CaptureScreenshot()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[OvoDragao] A captura via tecla P / CaptureScreenshot requer Play Mode.");
                return;
            }

            if (_isCapturing) return;
            StartCoroutine(CaptureCoroutine());
        }

        [ContextMenu("Capturar Todas as 10 (Shift+P)")]
        public void CaptureAllExpectedScreenshots()
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("[OvoDragao] A captura em lote requer Play Mode.");
                return;
            }

            if (_isCapturing) return;
            StartCoroutine(CaptureAllCoroutine());
        }

        private IEnumerator CaptureCoroutine()
        {
            _isCapturing = true;
            _hideHudForCapture = true;

            // Aguarda um frame para garantir que o HUD foi ocultado antes da captura
            yield return new WaitForEndOfFrame();

            SaveCurrentScreenshot();

            // Aguarda mais um frame para que o ScreenCapture finalize antes de restaurar o HUD
            yield return new WaitForEndOfFrame();

            _hideHudForCapture = false;
            _isCapturing = false;
        }

        private IEnumerator CaptureAllCoroutine()
        {
            _isCapturing = true;
            _hideHudForCapture = true;

            LightingPreset previousPreset = currentPreset;
            bool previousNormal = normalMapEnabled;

            var sequence = new (LightingPreset preset, bool normalOn)[]
            {
                (LightingPreset.Frontal, true),
                (LightingPreset.Lateral, true),
                (LightingPreset.Superior, true),
                (LightingPreset.Colorida, true),
                (LightingPreset.Contraluz, true),
                (LightingPreset.Lateral, false),
                (LightingPreset.Frontal, false),
                (LightingPreset.Superior, false),
                (LightingPreset.Colorida, false),
                (LightingPreset.Contraluz, false)
            };

            foreach (var step in sequence)
            {
                ApplyPreset(step.preset);
                ApplyNormalMapState(step.normalOn);

                // Aguarda renderização completa do novo estado antes de capturar
                yield return null;
                yield return new WaitForEndOfFrame();

                SaveCurrentScreenshot();
                yield return new WaitForEndOfFrame();
            }

            ApplyPreset(previousPreset);
            ApplyNormalMapState(previousNormal);

            _hideHudForCapture = false;
            _isCapturing = false;
            Debug.Log("[OvoDragao] Captura em lote concluída (10 imagens em Capturas/).");
        }

        private void SaveCurrentScreenshot()
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Application.dataPath;
            string folderPath = Path.Combine(projectRoot, capturesFolderName);
            Directory.CreateDirectory(folderPath);

            string baseName = BuildCaptureBaseName();
            string fullPath = Path.Combine(folderPath, baseName + ".png");

            if (File.Exists(fullPath))
            {
                string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string altPath = Path.Combine(folderPath, $"{baseName}_{timestamp}.png");
                Debug.LogWarning($"[OvoDragao] Arquivo '{fullPath}' já existe e não será sobrescrito. Salvando como '{altPath}'.");
                fullPath = altPath;
            }

            ScreenCapture.CaptureScreenshot(fullPath);
            Debug.Log($"[OvoDragao] Captura solicitada: {fullPath}");
        }

        private string BuildCaptureBaseName()
        {
            if (normalMapEnabled)
            {
                int index = (int)currentPreset + 1;
                return $"{index:00}_{currentPreset}_Normal_ON";
            }

            switch (currentPreset)
            {
                case LightingPreset.Lateral: return "06_Lateral_Normal_OFF";
                case LightingPreset.Frontal: return "07_Frontal_Normal_OFF";
                case LightingPreset.Superior: return "08_Superior_Normal_OFF";
                case LightingPreset.Colorida: return "09_Colorida_Normal_OFF";
                case LightingPreset.Contraluz: return "10_Contraluz_Normal_OFF";
                default: return $"{(int)currentPreset + 6:00}_{currentPreset}_Normal_OFF";
            }
        }

        private static void SetLightsActive(Light[] lights, bool active)
        {
            if (lights == null) return;
            foreach (var l in lights)
            {
                if (l != null)
                {
                    l.gameObject.SetActive(active);
                }
            }
        }

        public void ConfigureReferences(
            Renderer[] renderers,
            Material matNormal,
            Material matNoNormal,
            Light[] frontal,
            Light[] lateral,
            Light[] superior,
            Light[] colorida,
            Light[] contraluz)
        {
            eggRenderers = renderers;
            materialWithNormal = matNormal;
            materialWithoutNormal = matNoNormal;
            frontalLights = frontal;
            lateralLights = lateral;
            superiorLights = superior;
            coloridaLights = colorida;
            contraluzLights = contraluz;
        }

        private void OnGUI()
        {
            if (!showHud || _hideHudForCapture) return;

            const float width = 380f;
            const float height = 96f;
            GUI.Box(new Rect(14f, 14f, width, height), "Ovo de Dragão — Iluminação");

            string presetLabel = $"Preset: {(int)currentPreset + 1} - {currentPreset}";
            string normalLabel = $"Normal Map: {(normalMapEnabled ? "ON" : "OFF")}";
            string helpLabel = "Teclas: [1-5] Presets | [N] Normal | [P] 1x | [Shift+P] Todas (10)";

            GUI.Label(new Rect(26f, 38f, width - 24f, 20f), presetLabel);
            GUI.Label(new Rect(26f, 58f, width - 24f, 20f), normalLabel);
            GUI.Label(new Rect(26f, 78f, width - 24f, 20f), helpLabel);
        }
    }
}
