using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Billar.EditorTools
{
    /// <summary>
    /// Construye todo el juego a partir de los modelos de Blender:
    ///   - datos: mesas (desde sus JSON de geometría), rivales, niveles de la campaña y catálogo (GameAssets);
    ///   - prefabs: las 4 mesas con sus colisiones, los rivales con animaciones y las piezas de las rarezas;
    ///   - escenas: MainMenu, Escenario_Bar y Escenario_Artico (la partida se monta en tiempo de juego con MatchBootstrap).
    /// Se puede volver a ejecutar cuando quieras: regenera todo. Menú: Billar → Construir escenas.
    /// </summary>
    public static partial class BillarBuilder
    {
        private const string Root = "Assets/_Billar";
        private const string MatDir = Root + "/Materials";
        private const string PhysDir = Root + "/Physics";
        private const string SceneDir = Root + "/Scenes";
        private const string DataDir = Root + "/Data";
        private const string PrefabDir = Root + "/Prefabs";
        private const string TemplateScene = "Assets/Scenes/SampleScene.unity";

        // Todos los modelos salen de Blender; sus .blend de respaldo están en Modelos3D/ (fuera de Assets).
        private const string BarFbx = Root + "/Art/Bar/bar.fbx";
        private const string BarArticoFbx = Root + "/Art/BarArtico/bar_artico.fbx";
        private const string NormalTableFbx = Root + "/Art/PoolTable/MesaBillar.fbx";
        private const string BackingFbx = Root + "/Art/UI/MarcoMenu.fbx";
        private const string BallFbx = Root + "/Art/Balls/Bola.fbx";
        private const string CueFbx = Root + "/Art/Cue/Taco.fbx";
        private const string LampFbx = Root + "/Art/Lamp/LamparaMesa.fbx";
        private const string BoardFbx = Root + "/Art/Scoreboard/Pizarra.fbx";
        private const string OverlayFbx = Root + "/Art/Overlay/PlanoOverlay.fbx";
        private const string CharDir = Root + "/Art/Personajes";

        // Dónde va la mesa dentro de los bares (los dos tienen la misma distribución).
        private static readonly Vector3 TablePos = new Vector3(1.2f, 0f, 0f);

        [MenuItem("Billar/Construir escenas")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // Los FBX que exporta Blender con el editor en segundo plano no se importan solos: refrescar primero.
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureLayer(BillarLayers.ObstacleName);
            PrepareAssets();
            BuildStarSprites();
            var tables = TableImporter.ImportAll();
            foreach (var def in tables.Values) BuildTablePrefab(def);
            var assets = BuildData(tables);
            BuildVenue(SceneNames.VenueBar, false, assets);
            BuildVenue(SceneNames.VenueArctic, true, assets);
            BuildMainMenu(assets);
            DeleteOldScenes();
            SetBuildScenes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene($"{SceneDir}/{SceneNames.MainMenu}.unity");
            Debug.Log("[Billar] Construido: datos, prefabs, MainMenu, Escenario_Bar y Escenario_Artico.");
        }

        // ------------------------------------------------------------------ Assets

        private static void PrepareAssets()
        {
            EnsureFolder(MatDir); EnsureFolder(PhysDir); EnsureFolder(SceneDir); EnsureFolder(DataDir); EnsureFolder(PrefabDir);

            // Materiales de la mesa normal (el FBX no trae las texturas enlazadas).
            var felt = LitMat("Table_Felt", new Color(1f, 1f, 1f), 0f, 0.12f, Root + "/Art/PoolTable/Textures/tapete_carbon_basecolor.png", Root + "/Art/PoolTable/Textures/tapete_carbon_normal.png");
            var silver = LitMat("Table_SilverOak", Color.white, 0.2f, 0.45f, Root + "/Art/PoolTable/Textures/roble_plateado_basecolor.png", Root + "/Art/PoolTable/Textures/roble_plateado_normal.png");
            var blue = LitMat("Table_DeepBlue", new Color(0.16f, 0.22f, 0.27f), 0.1f, 0.5f);
            var rubber = LitMat("Table_Rubber", new Color(0.09f, 0.12f, 0.15f), 0f, 0.3f);
            var markers = LitMat("Table_Markers", new Color(0.9f, 0.92f, 0.88f), 0.6f, 0.7f);
            var pockets = LitMat("Table_Pockets", new Color(0.03f, 0.05f, 0.07f), 0f, 0.1f);
            Remap(NormalTableFbx, new Dictionary<string, Material>
            {
                { "02_Tapete_carbon", felt }, { "01_Plata_suave", silver }, { "03_Azul_profundo", blue },
                { "05_Goma", rubber }, { "06_Marcadores", markers }, { "04_Negro_troneras", pockets },
            });

            var walnut = LitMat("Menu_Walnut", Color.white, 0f, 0.55f, Root + "/Art/UI/MenuWalnutBaseColor.png");
            var brass = LitMat("Menu_Brass", new Color(0.85f, 0.65f, 0.3f), 0.9f, 0.6f);
            Remap(BackingFbx, new Dictionary<string, Material> { { "MenuWalnut", walnut }, { "BarBrass", brass } });

            for (int n = 0; n <= 15; n++)
            {
                string tex = n == 0 ? null : $"{Root}/Art/Balls/Ball_{n:00}.png";
                LitMat($"Ball_{n:00}", n == 0 ? new Color(0.97f, 0.96f, 0.92f) : Color.white, 0f, 0.8f, tex);
            }

            // El difusor de la lámpara necesita una emisión controlada (la del FBX llega sin intensidad fija).
            var glow = LitMat("Lamp_Glow", new Color(1f, 0.9f, 0.7f), 0f, 0.2f, null, null, new Color(1f, 0.85f, 0.6f) * 1.0f);
            Remap(LampFbx, new Dictionary<string, Material> { { "Lampara_Difusor", glow } });

            SpriteMat("Overlay_Black", Color.black);
            SpriteMat("Ghost_Ball", new Color(1f, 1f, 1f, 0.35f));
            SpriteMat("Guide_Line", new Color(1f, 1f, 1f, 0.75f));
            SpriteMat("Guide_Object", new Color(1f, 0.85f, 0.3f, 0.8f));

            PhysMat("Ball", 0.93f, 0.05f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Average);
            PhysMat("Felt", 0f, 0.2f, PhysicsMaterialCombine.Minimum, PhysicsMaterialCombine.Maximum);
            PhysMat("Rail", 0.8f, 0.15f, PhysicsMaterialCombine.Multiply, PhysicsMaterialCombine.Average);

            VignetteTexture();
        }

        /// <summary>Crea la capa de física si no existe (las capas de usuario empiezan en la 8).</summary>
        private static void EnsureLayer(string name)
        {
            if (LayerMask.NameToLayer(name) >= 0) return;
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                var p = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(p.stringValue))
                {
                    p.stringValue = name;
                    tagManager.ApplyModifiedProperties();
                    return;
                }
            }
            Debug.LogWarning("[Billar] No queda hueco para la capa " + name);
        }

        private static void DeleteOldScenes()
        {
            foreach (var n in new[] { "Level01_Bar", "Level02_Armadillo" })
            {
                AssetDatabase.DeleteAsset($"{SceneDir}/{n}.unity");
                AssetDatabase.DeleteAsset($"{SceneDir}/{n}_Reflejos.exr");
            }
        }

        private static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{SceneDir}/{SceneNames.MainMenu}.unity", true),
                new EditorBuildSettingsScene($"{SceneDir}/{SceneNames.VenueBar}.unity", true),
                new EditorBuildSettingsScene($"{SceneDir}/{SceneNames.VenueArctic}.unity", true),
            };
        }

        // ------------------------------------------------------------------ Utilidades

        /// <summary>Instancia un modelo FBX (hecho en Blender) como prefab.</summary>
        private static GameObject Model(string path, string name, Transform parent = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new System.IO.FileNotFoundException("Falta el modelo " + path + " (exportarlo desde Modelos3D/_scripts)");
            return Model(asset, name, parent);
        }

        private static GameObject Model(GameObject asset, string name, Transform parent = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        /// <summary>Malla de un FBX, para objetos que necesitan componentes propios (bolas, overlays).</summary>
        private static Mesh MeshOf(string path)
        {
            var mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
            if (mesh == null) throw new System.IO.FileNotFoundException("Falta la malla de " + path);
            return mesh;
        }

        private static GameObject MeshObject(string name, string fbx, Material mat, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshOf(fbx);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static Light Light(string name, Transform parent, LightType type, Vector3 pos, Color color, float intensity, float range, LightShadows shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows;
            l.renderMode = shadows != LightShadows.None ? LightRenderMode.ForcePixel : LightRenderMode.Auto;
            return l;
        }

        private static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, PhysicsMaterial mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            bc.sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        private static T SaveAsset<T>(T obj, string path) where T : Object
        {
            obj.name = System.IO.Path.GetFileNameWithoutExtension(path);
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(obj, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(obj, path);
            return obj;
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Material LitMat(string name, Color color, float metallic, float smoothness, string tex = null, string normal = null, Color? emission = null)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (tex != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
            if (normal != null)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(normal);
                if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
                m.EnableKeyword("_NORMALMAP");
            }
            if (emission.HasValue)
            {
                m.SetColor("_EmissionColor", emission.Value);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>URP Lit transparente (hielo, cristal).</summary>
        private static Material TransparentMat(string name, Color color, float smoothness)
        {
            var m = LitMat(name, color, 0f, smoothness);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material SpriteMat(string name, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = color;
            m.renderQueue = 3500;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void VignetteTexture()
        {
            string texPath = MatDir + "/Vignette.png";
            if (!System.IO.File.Exists(texPath))
            {
                const int s = 128;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float dx = (x + 0.5f) / s * 2 - 1, dy = (y + 0.5f) / s * 2 - 1;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, d));
                        tex.SetPixel(x, y, new Color(1, 1, 1, a));
                    }
                System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(texPath);
                var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            var m = SpriteMat("Overlay_Vignette", Color.black);
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        }

        private static PhysicsMaterial PhysMat(string name, float bounce, float friction, PhysicsMaterialCombine bounceCombine, PhysicsMaterialCombine frictionCombine)
        {
            string path = $"{PhysDir}/{name}.asset";
            var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (m == null) { m = new PhysicsMaterial(name); AssetDatabase.CreateAsset(m, path); }
            m.bounciness = bounce;
            m.staticFriction = friction;
            m.dynamicFriction = friction;
            m.bounceCombine = bounceCombine;
            m.frictionCombine = frictionCombine;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void Remap(string modelPath, Dictionary<string, Material> map)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            bool changed = false;
            foreach (var kv in map)
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                var existing = imp.GetExternalObjectMap();
                if (existing.TryGetValue(id, out var cur) && cur == kv.Value) continue;
                imp.AddRemap(id, kv.Value);
                changed = true;
            }
            if (changed) imp.SaveAndReimport();
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private static PhysicsMaterial Phys(string name) => AssetDatabase.LoadAssetAtPath<PhysicsMaterial>($"{PhysDir}/{name}.asset");
        private static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{name}.mat");
    }
}
