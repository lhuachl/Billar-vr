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

        private static readonly Color NeonMagenta = new Color(1f, 0.18f, 0.53f), NeonCian = new Color(0.18f, 0.9f, 1f),
                                      NeonAmbar = new Color(1f, 0.6f, 0.12f), NeonVioleta = new Color(0.55f, 0.3f, 1f);

        /// <summary>
        /// La Gran Final «Tokyo night»: pared oeste reventada (x = -6.1, boquete de z = -3.8 a 0.2), el deportivo de
        /// Kanjo aparcado dentro del todo y los dos coches de la banda (KanjoCrew) que entran detrás, con luces de
        /// bajos, humo de ruedas y la calle de neón al otro lado del boquete. Todo cuelga de «[GranFinal]», que el
        /// ajuste BarFinal enciende; ese ajuste oculta la pared original, la diana, los reservados y la mesita B.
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

            // El deportivo entra hasta el fondo (morro en x = -1.25, junto a la pared norte) y deja libre el resto
            // del boquete para los coches de la banda.
            var car = Model(PropsDir + "/DeportivoKanjo.fbx", "DeportivoKanjo", root.transform);
            car.transform.SetPositionAndRotation(new Vector3(-3.6f, 0, -3.0f), faceRoom);
            var wheels = new System.Collections.Generic.List<Transform>();
            foreach (var t in car.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Rueda_")) wheels.Add(t);
            var lights = Light("Faros", car.transform, LightType.Spot, Vector3.zero, new Color(1f, 0.95f, 0.85f), 3f, 7f, LightShadows.None);
            lights.transform.localPosition = new Vector3(0, 0.7f, 2.45f);
            lights.transform.localRotation = Quaternion.Euler(8, 0, 0);
            lights.spotAngle = 70f;
            Underglow(car.transform, NeonCian, 2.4f);

            // Intermitentes ámbar del deportivo (pulso suave).
            var hazard = car.AddComponent<HazardLights>();
            var hz = Light("Intermitentes", car.transform, LightType.Point, Vector3.zero, NeonAmbar, 1.6f, 3.5f, LightShadows.None);
            hz.transform.localPosition = new Vector3(0, 1.0f, 0.4f);
            hazard.lights = new[] { hz };

            // Luz de neón de la calle entrando por el boquete, y un relleno tenue sobre el coche.
            Light("LuzCalle", root.transform, LightType.Point, new Vector3(-7.6f, 2.6f, -1.8f), new Color(1f, 0.35f, 0.65f), 2.4f, 6.5f, LightShadows.None);
            Light("RellenoCoche", root.transform, LightType.Point, new Vector3(-2.6f, 2.2f, -2.4f), new Color(0.7f, 0.65f, 0.9f), 0.7f, 3.5f, LightShadows.None);
            var dust = BuildDust(root.transform);
            var entrance = root.AddComponent<KanjoEntrance>();
            entrance.car = car.transform;
            entrance.wheels = wheels.ToArray();
            entrance.brokenWall = wall;
            entrance.debris = debris.ToArray();
            entrance.headlights = lights;
            entrance.dust = dust;
            // Kanjo baja por la izquierda, avanza entre su coche y el de la banda y rodea la cabecera de la mesa.
            entrance.walkPath = new[] { Marker("Kanjo_Paso1", root.transform, new Vector3(-0.95f, 0, -1.75f)),
                                        Marker("Kanjo_Paso2", root.transform, new Vector3(-0.95f, 0, 1.35f)) };

            entrance.crew = BuildCrew(root.transform, faceRoom);
            BuildTokyoNight(root.transform, faceRoom);

            // Piezas del bar que desaparecen con el choque (la pared y la diana) y las que la banda ya ha quitado
            // de en medio para aparcar (reservados, sus lámparas y la mesita B).
            var wallParts = new System.Collections.Generic.List<GameObject>();
            var cleared = new System.Collections.Generic.List<GameObject>();
            string[] clearedPrefixes = { "Bar_BoothA_", "Bar_BoothB_", "Bar_LampSA_", "Bar_LampSB_", "Bar_CuadroD_", "Bar_MesaB", "Bar_LampMB", "Bar_Alfombra_B" };
            foreach (var t in bar.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Bar_Pared_E_") || t.name.StartsWith("Bar_Diana_")) wallParts.Add(t.gameObject);
                else if (System.Array.Exists(clearedPrefixes, p => t.name.StartsWith(p))) cleared.Add(t.gameObject);
            }
            entrance.intactWall = wallParts.ToArray();
            wallParts.AddRange(cleared);
            hide = wallParts.ToArray();
            root.SetActive(false);
            return root;
        }

        /// <summary>
        /// Los dos coches de la banda: el compacto amarillo aparca junto a la pared oeste derrapando de lado y el cupé
        /// magenta se queda de morro a la cabecera de la mesa (es el que embiste a mitad de partida).
        /// </summary>
        private static KanjoCrew BuildCrew(Transform root, Quaternion faceRoom)
        {
            var group = new GameObject("BandaKanjo").transform;
            group.SetParent(root, false);
            var crew = root.gameObject.AddComponent<KanjoCrew>();

            var hatch = Model(PropsDir + "/CocheHatch.fbx", "CocheHatch", group);
            hatch.transform.SetPositionAndRotation(new Vector3(-3.95f, 0, 1.6f), faceRoom);
            var ancho = Model(PropsDir + "/CocheAncho.fbx", "CocheAncho", group);
            ancho.transform.SetPositionAndRotation(new Vector3(-3.75f, 0, -0.55f), faceRoom);

            crew.cars = new[] { hatch.transform, ancho.transform };
            crew.carLights = new[] { Underglow(hatch.transform, NeonCian, 2.2f).gameObject, Underglow(ancho.transform, NeonMagenta, 2.2f).gameObject };
            crew.tireSmoke = new[] { BuildTireSmoke(hatch.transform, -1.2f), BuildTireSmoke(ancho.transform, -1.3f) };
            crew.rammer = 1;

            var entry = Marker("Banda_Entrada", group, new Vector3(-9.5f, 0, -0.6f));
            entry.rotation = faceRoom;
            crew.entry = entry;
            crew.via = new[] { Marker("Banda_PasoHatch", group, new Vector3(-4.6f, 0, -0.75f)),
                               Marker("Banda_PasoAncho", group, new Vector3(-5.2f, 0, -0.55f)) };
            // Morro del cupé (4.5 m) contra la cabecera del circuito (x ≈ -0.37).
            var stop = Marker("Banda_Embestida", group, new Vector3(-2.62f, 0, -0.45f));
            stop.rotation = faceRoom;
            crew.ramStop = stop;
            return crew;
        }

        /// <summary>Luz de bajos: un punto de luz pegado al suelo bajo el coche (el coche ya lleva su tira emisiva).</summary>
        private static Light Underglow(Transform car, Color color, float intensity)
        {
            var l = Light("LucesBajos", car, LightType.Point, Vector3.zero, color, intensity, 2.4f, LightShadows.None);
            l.transform.localPosition = new Vector3(0, 0.12f, 0);
            return l;
        }

        private static Transform Marker(string name, Transform parent, Vector3 world)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = world;
            return t;
        }

        private static ParticleSystem BuildTireSmoke(Transform car, float rearZ)
        {
            var go = new GameObject("HumoRuedas");
            go.transform.SetParent(car, false);
            go.transform.localPosition = new Vector3(0, 0.25f, rearZ);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startColor = new Color(0.85f, 0.85f, 0.9f, 0.45f);
            main.gravityModifier = -0.03f;
            main.maxParticles = 50;
            var em = ps.emission;
            em.rateOverTime = 28;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.6f, 0.1f, 0.3f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0.5f, 0), new GradientAlphaKey(0f, 1) });
            col.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMat("HumoRuedas", new Color(0.8f, 0.8f, 0.86f, 0.5f));
            return ps;
        }

        /// <summary>
        /// Decorado «Tokyo night» (Modelos3D/Escenarios/TokyoNoche): la calle de neón detrás del boquete, rótulos
        /// verticales en las paredes, farolillos rojos, charcos y una neblina baja junto al boquete.
        /// </summary>
        private static void BuildTokyoNight(Transform root, Quaternion faceRoom)
        {
            const string fbx = PropsDir + "/TokyoNoche.fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (asset == null) { Debug.LogWarning("[Billar] Falta " + fbx); return; }
            var group = new GameObject("TokyoNoche").transform;
            group.SetParent(root, false);
            var kit = Model(asset, "TokyoNoche_Kit", group);
            PrefabUtility.UnpackPrefabInstance(kit, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);   // para repartir sus piezas
            Transform Piece(string n)
            {
                foreach (var t in kit.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
                Debug.LogWarning("[Billar] TokyoNoche sin " + n);
                return null;
            }
            void Put(Transform t, Vector3 pos, Quaternion rot)
            {
                if (t == null) return;
                t.SetParent(group, true);
                t.SetPositionAndRotation(pos, rot);
                t.gameObject.isStatic = true;
            }
            var faceSouth = Quaternion.Euler(0, 180, 0);   // en la pared sur, mirando a -Z
            var faceNorth = Quaternion.identity;            // en la pared norte, mirando a +Z

            Put(Piece("CalleTokyo"), new Vector3(-11.85f, 0, -1.8f), faceRoom);
            Put(Piece("Rotulo_Garaje"), new Vector3(-6.0f, 1.2f, 3.0f), faceRoom);
            Put(Piece("Rotulo_Taller"), new Vector3(-1.6f, 0.9f, 3.98f), faceSouth);
            Put(Piece("Rotulo_Karaoke"), new Vector3(-0.2f, 1.0f, -3.92f), faceNorth);
            Put(Piece("Charco_1"), new Vector3(-5.1f, 0.001f, -1.3f), Quaternion.Euler(0, 20, 0));
            Put(Piece("Charco_2"), new Vector3(-1.9f, 0.001f, 2.9f), Quaternion.identity);
            Put(Piece("Charco_3"), new Vector3(-7.4f, 0.001f, -1.6f), Quaternion.Euler(0, 70, 0));

            // Farolillos colgados del techo, lejos de la lámpara de la mesa.
            var lantern = Piece("Farolillo");
            var spots = new[] { new Vector3(-4.8f, 3.1f, 1.6f), new Vector3(-4.8f, 3.1f, -0.6f), new Vector3(-2.6f, 3.1f, 2.4f), new Vector3(-2.6f, 3.1f, -1.4f),
                                new Vector3(-1.2f, 3.1f, 3.2f), new Vector3(4.2f, 3.1f, 2.6f), new Vector3(4.2f, 3.1f, -2.6f), new Vector3(2.2f, 3.1f, 3.3f) };
            if (lantern != null)
                for (int i = 0; i < spots.Length; i++)
                {
                    var l = i == 0 ? lantern : Object.Instantiate(lantern.gameObject).transform;
                    l.name = "Farolillo_" + (i + 1);
                    Put(l, spots[i], Quaternion.Euler(0, i * 37f, 0));
                }
            Object.DestroyImmediate(kit);
            BuildGroundHaze(group, new Vector3(-4.6f, 0.15f, -1.0f));
        }

        private static void BuildGroundHaze(Transform parent, Vector3 pos)
        {
            var go = new GameObject("NieblaSuelo");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.prewarm = true;
            main.duration = 6f;
            main.startLifetime = 9f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startColor = new Color(0.75f, 0.6f, 0.95f, 0.07f);
            main.maxParticles = 14;
            var em = ps.emission;
            em.rateOverTime = 1.5f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.2f, 0.05f, 5.0f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1) });
            col.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMat("NieblaSuelo", new Color(0.8f, 0.7f, 1f, 0.35f));
        }

        /// <summary>
        /// Coche teledirigido de la Gran Final (Props/CocheRC.fbx, 14 cm): caja de colisión ajustada a la carrocería y
        /// cuerpo cinemático; RcCars lo mueve con MovePosition y empuja las bolas como el molino del minigolf.
        /// </summary>
        private static GameObject BuildRcCar()
        {
            var go = Model(PropsDir + "/CocheRC.fbx", "CocheRC");
            var b = new Bounds();
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            var box = go.AddComponent<BoxCollider>();
            box.center = go.transform.InverseTransformPoint(b.center);
            box.size = new Vector3(b.size.x, b.size.y * 0.9f, b.size.z);
            box.sharedMaterial = Phys("Rail");
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            return SavePrefab(go, $"{PrefabDir}/Rarezas/CocheRC.prefab");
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
