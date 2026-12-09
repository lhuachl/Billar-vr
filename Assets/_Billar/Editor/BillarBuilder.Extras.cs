using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Billar.EditorTools
{
    /// <summary>
    /// Piezas de las fases 4 y 5: la Gran Final (pared rota, deportivo, polvo y la entrada de Kanjo),
    /// el oso comentarista del bar ártico, la vitrina de trofeos del menú y el audio.
    /// </summary>
    public static partial class BillarBuilder
    {
        private const string PropsDir = Root + "/Art/Props";
        private static readonly string[] TrophyNames =
            { "Trofeo_ElBar", "Trofeo_ElArmadillo", "Trofeo_BillarPinball", "Trofeo_PanoHelado", "Trofeo_AuroraMistica", "Trofeo_HoyoEnUno", "Trofeo_LaGranFinal", "Trofeo_Desafios" };

        // ------------------------------------------------------------------ Gran Final

        /// <summary>
        /// Pared oeste reventada (x = -6.1), deportivo aparcado dentro y la escena de entrada. Todo cuelga de
        /// «[GranFinal]», que el ajuste BarFinal enciende; ese ajuste oculta la pared original y la diana.
        /// </summary>
        private static GameObject BuildGranFinal(GameObject bar, out GameObject[] hide)
        {
            var root = new GameObject("[GranFinal]");
            var faceRoom = Quaternion.Euler(0, 90, 0);   // frente del modelo (+Z) hacia el interior (+X)

            var wall = Model(PropsDir + "/ParedRota.fbx", "ParedRota", root.transform);
            wall.transform.SetPositionAndRotation(new Vector3(-6.1f, 0, 0), faceRoom);
            var debris = new System.Collections.Generic.List<Transform>();
            foreach (var t in wall.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Cascote_")) debris.Add(t);

            var car = Model(PropsDir + "/DeportivoKanjo.fbx", "DeportivoKanjo", root.transform);
            car.transform.SetPositionAndRotation(new Vector3(-5.75f, 0, -2.8f), faceRoom);   // el morro queda en x = -3.4, antes de la mesita B
            var wheels = new System.Collections.Generic.List<Transform>();
            foreach (var t in car.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Rueda_")) wheels.Add(t);
            var lights = Light("Faros", car.transform, LightType.Spot, Vector3.zero, new Color(1f, 0.95f, 0.85f), 3f, 7f, LightShadows.None);
            lights.transform.localPosition = new Vector3(0, 0.7f, 2.45f);
            lights.transform.localRotation = Quaternion.Euler(8, 0, 0);
            lights.spotAngle = 70f;

            // Luz de la farola de la calle entrando por el boquete, y un relleno tenue sobre el coche.
            Light("LuzCalle", root.transform, LightType.Point, new Vector3(-7.4f, 2.8f, -1.6f), new Color(1f, 0.78f, 0.45f), 2.2f, 6f, LightShadows.None);
            Light("RellenoCoche", root.transform, LightType.Point, new Vector3(-4.6f, 2.2f, -2.2f), new Color(0.85f, 0.75f, 0.7f), 0.8f, 3.5f, LightShadows.None);
            var dust = BuildDust(root.transform);
            var entrance = root.AddComponent<KanjoEntrance>();
            entrance.car = car.transform;
            entrance.wheels = wheels.ToArray();
            entrance.brokenWall = wall;
            entrance.debris = debris.ToArray();
            entrance.headlights = lights;
            entrance.dust = dust;

            // Piezas del bar que desaparecen con el choque.
            var list = new System.Collections.Generic.List<GameObject>();
            foreach (var t in bar.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Bar_Pared_E_") || t.name.StartsWith("Bar_Diana_")) list.Add(t.gameObject);
            hide = list.ToArray();
            entrance.intactWall = hide;
            root.SetActive(false);
            return root;
        }

        private static ParticleSystem BuildDust(Transform parent)
        {
            var go = new GameObject("Polvo");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startColor = new Color(0.6f, 0.56f, 0.5f, 0.5f);
            main.gravityModifier = -0.02f;
            main.maxParticles = 60;
            var em = ps.emission;
            em.rateOverTime = 0;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.8f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0.6f, 0), new GradientAlphaKey(0f, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticleMat("Polvo", new Color(0.75f, 0.7f, 0.62f, 0.55f));
            return ps;
        }

        private static Material ParticleMat(string name, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ Oso comentarista (bar ártico)

        private static void BuildBear(GameObject bar)
        {
            const string fbx = CharDir + "/OsoComentarista.fbx";
            Transform placa = null;
            foreach (var t in bar.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Art_Oso_Placa") placa = t;
                else if (t.name.StartsWith("Art_Oso_")) t.gameObject.SetActive(false);   // la cabeza de cajas original
            }
            if (placa == null || AssetDatabase.LoadAssetAtPath<GameObject>(fbx) == null) { Debug.LogWarning("[Billar] Sin oso comentarista"); return; }
            var b = placa.GetComponent<Renderer>().bounds;
            var bear = Model(fbx, "OsoComentarista");
            bear.transform.SetPositionAndRotation(new Vector3(b.center.x, b.center.y, b.max.z), Quaternion.identity);
            var com = bear.AddComponent<BearCommentator>();
            foreach (var t in bear.GetComponentsInChildren<Transform>(true))
                if (t.name == "OsoComentarista_Mandibula") com.jaw = t;
            com.bubble = BuildSpeechBubble(bear.transform, 0.0f, 0.55f, 7f);
            com.bubble.transform.localPosition = new Vector3(0, -0.45f, 0.35f);
        }

        // ------------------------------------------------------------------ Vitrina de trofeos (menú)

        private static void BuildTrophyCase(GameAssets assets, Vector3 pos, Vector3 lookAt)
        {
            string vitrinaFbx = PropsDir + "/Vitrina.fbx", trofeosFbx = PropsDir + "/Trofeos.fbx";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(vitrinaFbx) == null) return;
            var dir = lookAt - pos; dir.y = 0;
            var vitrina = Model(vitrinaFbx, "Vitrina");
            vitrina.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            var glass = TransparentMat("Vitrina_Cristal", new Color(0.8f, 0.9f, 0.95f, 0.15f), 0.95f);
            foreach (var r in vitrina.GetComponentsInChildren<Renderer>())
                if (r.name.Contains("Cristal")) { r.sharedMaterial = glass; r.shadowCastingMode = ShadowCastingMode.Off; }

            var trophies = Model(trofeosFbx, "Trofeos", vitrina.transform);
            var renderers = new Renderer[TrophyNames.Length];
            for (int i = 0; i < TrophyNames.Length; i++)
            {
                Transform t = null, slot = null;
                foreach (var c in trophies.GetComponentsInChildren<Transform>(true)) if (c.name == TrophyNames[i]) t = c;
                foreach (var c in vitrina.GetComponentsInChildren<Transform>(true)) if (c.name == "Hueco_" + (i + 1)) slot = c;
                if (t == null || slot == null) continue;
                t.SetPositionAndRotation(slot.position, vitrina.transform.rotation);
                t.localScale = Vector3.one * 1.35f;
                renderers[i] = t.GetComponent<Renderer>();
            }
            var light = Light("LuzVitrina", vitrina.transform, LightType.Point, Vector3.zero, new Color(1f, 0.9f, 0.75f), 0.9f, 1.6f, LightShadows.None);
            light.transform.localPosition = new Vector3(0, 1.5f, 0.6f);

            var label = BuildTrophyLabel(vitrina.transform);

            var tc = vitrina.AddComponent<TrophyCase>();
            tc.assets = assets;
            tc.trophies = renderers;
            tc.locked = LitMat("Trofeo_Bloqueado", new Color(0.05f, 0.05f, 0.06f), 0f, 0.3f);
            tc.label = label;
        }

        // ------------------------------------------------------------------ Audio real (Assets/_Billar/Audio)
        private const string AudioDir = Root + "/Audio";
        private const string MusicClip = AudioDir + "/MusicaFondo_ElProblema.mp3";
        private const string AmbienceClip = AudioDir + "/AmbienteBarBillar.wav";

        private static void SetupAudio(BillarAudio audio, float ambienceVolume)
        {
            audio.backgroundMusic = LoadAudio(MusicClip, 0.45f);
            audio.ambience = LoadAudio(AmbienceClip, 0.4f);
            audio.ambienceVolume = ambienceVolume;
            audio.bank = BuildSoundBank();
        }

        private const string SfxDir = AudioDir + "/SFX";
        private const string SoundBankPath = Root + "/Data/SoundBank.asset";

        /// <summary>Rellena el SoundBank con los WAV de Audio/SFX/&lt;Evento&gt;/ (origen y licencias en Audio/FUENTES.md).</summary>
        public static SoundBank BuildSoundBank()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(SoundBankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(SoundBankPath));
                AssetDatabase.CreateAsset(bank, SoundBankPath);
            }
            bank.bolas = Sfx("Bolas"); bank.banda = Sfx("Banda"); bank.tronera = Sfx("Tronera"); bank.taco = Sfx("Taco");
            bank.rodar = One(Sfx("Rodar", true));
            bank.tope = Sfx("Tope"); bank.hielo = Sfx("Hielo"); bank.portal = Sfx("Portal"); bank.motor = Sfx("Motor");
            bank.choque = Sfx("Choque"); bank.cascotes = Sfx("Cascotes");
            bank.derrape = Sfx("Derrape"); bank.turbo = Sfx("Turbo"); bank.claxon = Sfx("Claxon"); bank.rc = One(Sfx("RC"));   // bucle corto: en memoria (lo suenan tres coches a la vez)
            bank.falta = Sfx("Falta"); bank.aplausos = Sfx("Aplausos"); bank.oooh = Sfx("Oooh");
            bank.victoria = One(Sfx("Victoria")); bank.derrota = One(Sfx("Derrota"));
            bank.uiMover = Sfx("UiMover"); bank.uiAceptar = Sfx("UiAceptar"); bank.voz = Sfx("Voz");
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            return bank;
        }

        private static AudioClip One(AudioClip[] clips) => clips.Length > 0 ? clips[0] : null;

        /// <summary>Clips de un evento. Cortos: Vorbis comprimido en memoria; bucles largos: streaming.</summary>
        private static AudioClip[] Sfx(string evento, bool loop = false)
        {
            string dir = SfxDir + "/" + evento;
            if (!AssetDatabase.IsValidFolder(dir)) { Debug.LogWarning("[Billar] No hay sonidos en " + dir); return new AudioClip[0]; }
            var list = new System.Collections.Generic.List<AudioClip>();
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var imp = (AudioImporter)AssetImporter.GetAtPath(path);
                var s = imp.defaultSampleSettings;
                var load = loop ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                if (s.loadType != load || s.compressionFormat != AudioCompressionFormat.Vorbis || !imp.forceToMono)
                {
                    s.loadType = load;
                    s.compressionFormat = AudioCompressionFormat.Vorbis;
                    s.quality = 0.6f;
                    imp.defaultSampleSettings = s;
                    imp.forceToMono = true;
                    imp.SaveAndReimport();
                }
                list.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }

        /// <summary>Vorbis en streaming (poca memoria en el Quest).</summary>
        private static AudioClip LoadAudio(string path, float quality)
        {
            var imp = AssetImporter.GetAtPath(path) as AudioImporter;
            if (imp == null) { Debug.LogWarning("[Billar] Falta " + path + "; ese sonido quedará en silencio."); return null; }
            var s = imp.defaultSampleSettings;
            if (s.loadType != AudioClipLoadType.Streaming || s.compressionFormat != AudioCompressionFormat.Vorbis || !Mathf.Approximately(s.quality, quality))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = quality;
                s.preloadAudioData = true;
                imp.defaultSampleSettings = s;
                imp.loadInBackground = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}
