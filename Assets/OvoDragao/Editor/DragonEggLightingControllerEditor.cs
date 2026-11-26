using UnityEditor;
using UnityEngine;

namespace OvoDragao.Editor
{
    [CustomEditor(typeof(DragonEggLightingController))]
    public class DragonEggLightingControllerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var controller = (DragonEggLightingController)target;

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Controle Rápido de Presets", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();
            DrawPresetButton(controller, "1. Frontal", LightingPreset.Frontal);
            DrawPresetButton(controller, "2. Lateral", LightingPreset.Lateral);
            DrawPresetButton(controller, "3. Superior", LightingPreset.Superior);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            DrawPresetButton(controller, "4. Colorida", LightingPreset.Colorida);
            DrawPresetButton(controller, "5. Contraluz", LightingPreset.Contraluz);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6);

            string normalBtnText = controller.NormalMapEnabled
                ? "Normal Map: ON (Clique para desativar)"
                : "Normal Map: OFF (Clique para ativar)";

            if (GUILayout.Button(normalBtnText, GUILayout.Height(26)))
            {
                Undo.RecordObject(controller, "Toggle Normal Map");
                controller.ToggleNormalMap();
                EditorUtility.SetDirty(controller);
            }

            EditorGUILayout.Space(4);

            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (GUILayout.Button("Capturar PNG Atual (Play Mode - Tecla P)", GUILayout.Height(26)))
                {
                    controller.CaptureScreenshot();
                }

                if (GUILayout.Button("Capturar Todas as 10 (Play Mode - Shift + P)", GUILayout.Height(28)))
                {
                    controller.CaptureAllExpectedScreenshots();
                }
            }

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Entre em Play Mode (1920x1080 na Game View) e use 1-5, N, P (1 captura) ou Shift+P (todas as 10) para salvar em Capturas/.", MessageType.Info);
            }
        }

        private static void DrawPresetButton(DragonEggLightingController controller, string label, LightingPreset preset)
        {
            bool isSelected = controller.CurrentPreset == preset;
            Color prevBg = GUI.backgroundColor;
            if (isSelected)
            {
                GUI.backgroundColor = new Color(0.55f, 0.85f, 0.65f);
            }

            if (GUILayout.Button(label, GUILayout.Height(24)))
            {
                Undo.RecordObject(controller, $"Apply Preset {preset}");
                controller.ApplyPreset(preset);
                EditorUtility.SetDirty(controller);
            }

            GUI.backgroundColor = prevBg;
        }
    }
}
