using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace OvoDragao.Editor
{
    [InitializeOnLoad]
    public static class DragonEggSceneSetup
    {
        private const string BaseFolder = "Assets/OvoDragao";
        private const string ModelPath = BaseFolder + "/Models/DragonEgg.obj";
        private const string AlbedoPath = BaseFolder + "/Textures/DragonEgg_Albedo.png";
        private const string NormalPath = BaseFolder + "/Textures/DragonEgg_Normal.png";
        private const string HeightPath = BaseFolder + "/Textures/DragonEgg_Height.png";

        private const string MaterialsFolder = BaseFolder + "/Materials";
        private const string MatNormalPath = MaterialsFolder + "/DragonEgg_Mat.mat";
        private const string MatNoNormalPath = MaterialsFolder + "/DragonEgg_NoNormal.mat";
        private const string MatPedestalPath = MaterialsFolder + "/Pedestal_Mat.mat";

        private const string ScenesFolder = BaseFolder + "/Scenes";
        private const string ScenePath = ScenesFolder + "/DragonEgg_Lighting.unity";

        private static readonly Vector3 CameraPosition = new Vector3(3f, 2.2f, -5f);
        private static readonly Vector3 EggCenter = new Vector3(0f, 0.85f, 0f);

        static DragonEggSceneSetup()
        {
            EditorApplication.delayCall += TryAutoSetupOnce;
        }

        private static void TryAutoSetupOnce()
        {
            if (Application.isPlaying) return;
            if (File.Exists(ScenePath)) return;
            if (!File.Exists(ModelPath)) return;

            if (SceneManager.GetActiveScene().isDirty)
            {
                Debug.LogWarning("[OvoDragao] A cena atual possui alterações não salvas. Salve sua cena e execute 'Tools > OvoDragao > Configurar e Criar Cena' para gerar DragonEgg_Lighting.unity.");
                return;
            }

            SetupAll();
        }

        [MenuItem("Tools/OvoDragao/Configurar e Criar Cena")]
        public static void SetupAll()
        {
            ConfigureImports();
            var (matNormal, matNoNormal, matPedestal) = CreateOrUpdateMaterials();
            BuildAndSaveScene(matNormal, matNoNormal, matPedestal);
        }

        private static void ConfigureImports()
        {
            // 1. Model: DragonEgg.obj
            var modelImporter = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (modelImporter != null)
            {
                bool changed = false;
                if (modelImporter.importNormals != ModelImporterNormals.Import)
                {
                    modelImporter.importNormals = ModelImporterNormals.Import;
                    changed = true;
                }
                if (modelImporter.importTangents != ModelImporterTangents.CalculateMikk)
                {
                    modelImporter.importTangents = ModelImporterTangents.CalculateMikk;
                    changed = true;
                }
                if (!Mathf.Approximately(modelImporter.globalScale, 1f))
                {
                    modelImporter.globalScale = 1f;
                    changed = true;
                }
                if (modelImporter.addCollider)
                {
                    modelImporter.addCollider = false;
                    changed = true;
                }
                if (changed)
                {
                    modelImporter.SaveAndReimport();
                }
            }
            else
            {
                Debug.LogError($"[OvoDragao] Modelo não encontrado em {ModelPath}");
            }

            // 2. Albedo: Default, sRGB ON, Max Size 2048
            ConfigureTexture(AlbedoPath, TextureImporterType.Default, sRGB: true, maxSize: 2048);

            // 3. Normal: NormalMap, Create from Grayscale OFF, Max Size 2048
            ConfigureTexture(NormalPath, TextureImporterType.NormalMap, sRGB: false, maxSize: 2048);

            // 4. Height: Linear auxiliary, Max Size 2048 (não usado em displacement/parallax)
            ConfigureTexture(HeightPath, TextureImporterType.Default, sRGB: false, maxSize: 2048);
        }

        private static void ConfigureTexture(string path, TextureImporterType type, bool sRGB, int maxSize)
        {
            var texImporter = AssetImporter.GetAtPath(path) as TextureImporter;
            if (texImporter == null) return;

            bool changed = false;
            if (texImporter.textureType != type)
            {
                texImporter.textureType = type;
                changed = true;
            }
            if (texImporter.sRGBTexture != sRGB)
            {
                texImporter.sRGBTexture = sRGB;
                changed = true;
            }
            if (texImporter.convertToNormalmap)
            {
                texImporter.convertToNormalmap = false;
                changed = true;
            }
            if (texImporter.maxTextureSize != maxSize)
            {
                texImporter.maxTextureSize = maxSize;
                changed = true;
            }

            if (changed)
            {
                texImporter.SaveAndReimport();
            }
        }

        private static (Material matNormal, Material matNoNormal, Material matPedestal) CreateOrUpdateMaterials()
        {
            Directory.CreateDirectory(MaterialsFolder);

            Shader litShader = FindPipelineLitShader();
            var albedoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath);
            var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath);

            // DragonEgg_Mat
            Material matNormal = LoadOrCreateMaterial(MatNormalPath, litShader);
            ConfigureEggMaterial(matNormal, litShader, albedoTex, normalTex, bumpScale: 1f);
            EditorUtility.SetDirty(matNormal);

            // DragonEgg_NoNormal
            Material matNoNormal = LoadOrCreateMaterial(MatNoNormalPath, litShader);
            ConfigureEggMaterial(matNoNormal, litShader, albedoTex, null, bumpScale: 0f);
            EditorUtility.SetDirty(matNoNormal);

            // Pedestal_Mat
            Material matPedestal = LoadOrCreateMaterial(MatPedestalPath, litShader);
            matPedestal.shader = litShader;
            Color pedestalColor = new Color(0.26f, 0.26f, 0.27f, 1f);
            if (matPedestal.HasProperty("_BaseColor")) matPedestal.SetColor("_BaseColor", pedestalColor);
            if (matPedestal.HasProperty("_Color")) matPedestal.SetColor("_Color", pedestalColor);
            if (matPedestal.HasProperty("_Metallic")) matPedestal.SetFloat("_Metallic", 0f);
            if (matPedestal.HasProperty("_Smoothness")) matPedestal.SetFloat("_Smoothness", 0.12f);
            if (matPedestal.HasProperty("_Glossiness")) matPedestal.SetFloat("_Glossiness", 0.12f);
            EditorUtility.SetDirty(matPedestal);

            AssetDatabase.SaveAssets();
            return (matNormal, matNoNormal, matPedestal);
        }

        private static Shader FindPipelineLitShader()
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s != null) return s;
            s = Shader.Find("HDRP/Lit");
            if (s != null) return s;
            return Shader.Find("Standard");
        }

        private static Material LoadOrCreateMaterial(string path, Shader shader)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static void ConfigureEggMaterial(Material mat, Shader shader, Texture2D albedo, Texture2D normal, float bumpScale)
        {
            mat.shader = shader;

            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", albedo);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedo);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);

            if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normal);
            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);

            if (normal != null && bumpScale > 0f)
                mat.EnableKeyword("_NORMALMAP");
            else
                mat.DisableKeyword("_NORMALMAP");

            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.38f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.38f);

            // Sem emissão
            mat.DisableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
        }

        private static void BuildAndSaveScene(Material matNormal, Material matNoNormal, Material matPedestal)
        {
            Directory.CreateDirectory(ScenesFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Ambiente neutro escuro, constante e sem skybox brilhante / fog
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.08f, 0.08f, 0.09f, 1f);
            RenderSettings.fog = false;
            RenderSettings.reflectionIntensity = 0.1f;

            // Câmera fixa em (3, 2.2, -5) apontada para (0, 0.85, 0), FOV 35
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = CameraPosition;
            camGo.transform.LookAt(EggCenter);

            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.06f, 0.07f, 1f);
            camGo.AddComponent<AudioListener>();
            DisableUrpPostProcessing(camGo);

            // Pedestal simples cinza fosco (topo em Y=0)
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            pedestal.transform.position = new Vector3(0f, -0.15f, 0f);
            pedestal.transform.localScale = new Vector3(1.8f, 0.15f, 1.8f);
            var pedestalCol = pedestal.GetComponent<Collider>();
            if (pedestalCol != null) UnityEngine.Object.DestroyImmediate(pedestalCol);
            var pedestalRenderer = pedestal.GetComponent<Renderer>();
            if (pedestalRenderer != null) pedestalRenderer.sharedMaterial = matPedestal;

            // Ovo de Dragão centralizado em (0, 0, 0)
            GameObject eggPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            Renderer[] eggRenderers = Array.Empty<Renderer>();
            if (eggPrefab != null)
            {
                var eggInstance = (GameObject)PrefabUtility.InstantiatePrefab(eggPrefab);
                eggInstance.name = "DragonEgg";
                eggInstance.transform.position = Vector3.zero;
                eggInstance.transform.rotation = Quaternion.identity;
                eggInstance.transform.localScale = Vector3.one;

                eggRenderers = eggInstance.GetComponentsInChildren<Renderer>(true);
                foreach (var r in eggRenderers)
                {
                    r.sharedMaterial = matNormal;
                }
            }
            else
            {
                Debug.LogError($"[OvoDragao] Não foi possível instanciar {ModelPath}.");
            }

            // Base relativa à câmera
            Vector3 toCam = (CameraPosition - EggCenter).normalized;
            Vector3 up = Vector3.up;

            // Controlador de iluminação
            var rigGo = new GameObject("LightingController");
            var controller = rigGo.AddComponent<DragonEggLightingController>();

            // 1. Frontal: luz branca próxima ao eixo da câmera, ligeiramente acima
            Vector3 frontalDir = (toCam + up * 0.25f).normalized;
            Light lFrontal = CreatePresetLight(rigGo.transform, "01_Frontal_Key", frontalDir, Color.white, 1.8f, LightShadows.Soft);

            // 2. Lateral rasante: luz branca a ~75 graus do eixo da câmera
            Vector3 lateralDir = (Quaternion.AngleAxis(75f, up) * toCam + up * 0.15f).normalized;
            Light lLateral = CreatePresetLight(rigGo.transform, "02_Lateral_Key", lateralDir, Color.white, 2.2f, LightShadows.Soft);

            // 3. Superior: luz branca acima do ovo, inclinada para baixo
            Vector3 superiorDir = (up * 1.0f + toCam * 0.25f).normalized;
            Light lSuperior = CreatePresetLight(rigGo.transform, "03_Superior_Key", superiorDir, Color.white, 2.0f, LightShadows.Soft);

            // 4. Colorida: azul de um lado, âmbar do outro
            Vector3 blueDir = (Quaternion.AngleAxis(-65f, up) * toCam + up * 0.2f).normalized;
            Vector3 amberDir = (Quaternion.AngleAxis(65f, up) * toCam + up * 0.2f).normalized;
            Light lColorBlue = CreatePresetLight(rigGo.transform, "04_Colorida_Azul", blueDir, new Color(0.35f, 0.62f, 1.0f), 1.6f, LightShadows.Soft);
            Light lColorAmber = CreatePresetLight(rigGo.transform, "04_Colorida_Ambar", amberDir, new Color(1.0f, 0.68f, 0.30f), 1.6f, LightShadows.Soft);

            // 5. Contraluz: luz atrás e acima + preenchimento frontal fraco
            Vector3 rimDir = (-toCam + up * 0.55f).normalized;
            Vector3 fillDir = (toCam + up * 0.15f).normalized;
            Light lContraRim = CreatePresetLight(rigGo.transform, "05_Contraluz_Rim", rimDir, new Color(0.95f, 0.97f, 1.0f), 2.4f, LightShadows.Soft);
            Light lContraFill = CreatePresetLight(rigGo.transform, "05_Contraluz_FillFrontal", fillDir, Color.white, 0.45f, LightShadows.None);

            controller.ConfigureReferences(
                eggRenderers,
                matNormal,
                matNoNormal,
                new[] { lFrontal },
                new[] { lLateral },
                new[] { lSuperior },
                new[] { lColorBlue, lColorAmber },
                new[] { lContraRim, lContraFill }
            );

            // Deixa o preset Lateral (principal) ativo por padrão
            controller.ApplyPreset(LightingPreset.Lateral);
            controller.ApplyNormalMapState(true);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[OvoDragao] Cena criada e salva com sucesso em {ScenePath}.");
        }

        private static Light CreatePresetLight(Transform parent, string lightName, Vector3 directionFromEgg, Color color, float intensity, LightShadows shadows)
        {
            var go = new GameObject(lightName);
            go.transform.SetParent(parent, false);
            go.transform.position = EggCenter + directionFromEgg * 5f;
            go.transform.LookAt(EggCenter);

            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows;
            light.shadowStrength = 0.85f;
            return light;
        }

        private static void DisableUrpPostProcessing(GameObject camGo)
        {
            // Usa reflection para evitar dependência rígida de assembly caso o pipeline mude
            Type urpCamDataType = Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (urpCamDataType == null) return;

            Component camData = camGo.GetComponent(urpCamDataType) ?? camGo.AddComponent(urpCamDataType);
            PropertyInfo prop = urpCamDataType.GetProperty("renderPostProcessing", BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(camData, false);
            }
        }
    }
}
