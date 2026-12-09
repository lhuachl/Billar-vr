using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Billar.EditorTools
{
    public static partial class BillarBuilder
    {
        private static readonly string[] RivalStates = { "Idle", "Walk", "Aim", "Celebrate", "Angry" };
        private static readonly string[] LoopingStates = { "Idle", "Walk", "Celebrate", "Angry" };

        /// <summary>Rivales, piezas de las rarezas, niveles de la campaña y catálogo.</summary>
        private static GameAssets BuildData(Dictionary<string, TableDefinition> tables)
        {
            var tex = BuildRival("Tex", "Tex el Vaquero", 2.12f, 1.0f, 8.5f,
                "Dueño del bar y de todas las mesas del pueblo.",
                intro: new[] { "¡Yee-haw! Este bar es mío, forastero.", "¿Tú otra vez? Saca, que no tengo toda la noche." },
                goodShot: new[] { "¡Como en el viejo oeste!", "¡Directa al agujero, como mi primo Cletus!", "Eso es puntería de sheriff." },
                miss: new[] { "Maldita sea...", "El taco está torcido. Seguro.", "Esa bola me tiene manía." },
                foul: new[] { "¡Eso no cuenta, había una mosca!", "Ups. Hoy no es mi día, compañero." },
                playerFoul: new[] { "Je, je. Bola en mano, compañero.", "En mi pueblo eso se paga con una ronda." },
                playerGood: new[] { "No está mal para un forastero.", "¿Has hecho trampa? Dime que has hecho trampa." },
                win: new[] { "Vuelve cuando sepas sujetar el taco.", "Este pueblo es pequeño para los dos... y gano yo." },
                lose: new[] { "Me has dejado más seco que el desierto...", "Está bien, está bien. Invito yo." },
                weird: new[] { "¿Ese armadillo es tuyo?", "Las mesas redondas son cosa del demonio." });
            var golfista = BuildRival("TexGolfista", "Tex Golfista", 2.08f, 1.05f, 8.5f,
                "Tex ha descubierto el golf. Nadie sabe por qué.",
                intro: new[] { "¿Billar? Hoy es noche de golf, forastero. ¡Fore!", "Par 3. Molino incluido." },
                goodShot: new[] { "¡Hoyo en uno!", "¡Birdie!", "Swing perfecto." },
                miss: new[] { "Bogey...", "Se me ha metido arena en el taco." },
                foul: new[] { "Ese molino tiene algo contra mí.", "¡El lago se ha movido!" },
                playerFoul: new[] { "Penalización de un golpe, colega.", "Al agua patos." },
                playerGood: new[] { "Buen swing... para ser billar.", "¿Juegas al golf? Se nota." },
                win: new[] { "Par 3, victoria 1.", "Al hoyo 19 a celebrarlo." },
                lose: new[] { "Me vuelvo al hoyo 19 a llorar.", "Ni el molino me ha ayudado." },
                weird: new[] { "Cuidado con el faro, que no da propina." });
            var pinguino = BuildRival("Pinguino", "Don Pingüino", 1.62f, 1.65f, 11f,
                "Campeón del Polo Norte. Juega con las aletas.",
                intro: new[] { "Bienvenido al Polo. Aquí se juega con hielo... y con aletas.", "¿Frío? Esto es primavera." },
                goodShot: new[] { "¡Cuac! Digo... ¡bien!", "Deslizamiento perfecto.", "¡Toma pescado!" },
                miss: new[] { "Las aletas no ayudan, ¿vale?", "Se me ha congelado el pulso." },
                foul: new[] { "Se me resbaló el taco. Es el hielo.", "¡Eso no vale, me ha mirado la foca!" },
                playerFoul: new[] { "¡Bola en mano! Qué fresquito.", "Je, je. Te has resbalado." },
                playerGood: new[] { "Grrr... ¿eso es legal en el Polo?", "Hmpf. Suerte de principiante." },
                win: new[] { "Vuelve cuando aprendas a deslizarte.", "¡El Polo es mío!" },
                lose: new[] { "Me voy a mi iceberg a llorar.", "Esto... esto no se lo cuentes al oso." },
                weird: new[] { "La aurora dice que vas a perder.", "Esa tronera está dormida. Shhh." });
            var kanjo = BuildRival("Kanjo", "Kanjo «Night 01»", 2.1f, 0.85f, 10f,
                "Piloto callejero. Aparca donde quiere. Incluso dentro del bar.",
                intro: new[] { "¿Esto es un bar? Lo era. Ahora es mi garaje.", "He venido a por el trofeo. Y a por gasolina." },
                goodShot: new[] { "Nitro.", "Cambio de marcha y dentro.", "Demasiado fácil." },
                miss: new[] { "Se me ha calado el taco.", "Mal agarre en la curva." },
                foul: new[] { "Eso ha sido un derrape controlado.", "Mi taco tiene el turbo roto." },
                playerFoul: new[] { "Pit stop obligatorio para ti.", "Te has salido de la pista." },
                playerGood: new[] { "Nada mal... para ir a pie.", "Vale, vale. Tienes motor." },
                win: new[] { "Te he doblado, novato.", "El trofeo se viene en el maletero." },
                lose: new[] { "Esto no ha terminado... necesito más caballos.", "Me llevo el coche. Y la dignidad, si la encuentro." },
                weird: new[] { "¿Quién ha dejado un armadillo en la pista?", "Este caos me encanta." });

            kanjo.rifleCue = true;   // juega con el rifle-taco láser
            EditorUtility.SetDirty(kanjo);

            var walker = BuildArmadilloWalker();
            var ballVisual = SavePrefab(Model(Root + "/Art/Armadillo/ArmadilloBola.fbx", "ArmadilloBola"), $"{PrefabDir}/Rarezas/ArmadilloBola.prefab");

            var normal = tables[TableImporter.Normal];
            var levels = new List<LevelDefinition>
            {
                Level(1, "El Bar", "BOLA 8 · EL BAR", Venue.Bar, normal, new ModifierKind[0], tex, Difficulty.Facil,
                    "Partida de bola 8 normal contra Tex, el dueño del bar.",
                    "¡Bienvenido a El Bar! Bola 8 contra Tex. Te toca sacar.", "Taco de madera"),
                Level(2, "El Armadillo", "BOLA 8 · EL ARMADILLO", Venue.Bar, normal, new[] { ModifierKind.Armadillo }, tex, Difficulty.Normal,
                    "La blanca es un armadillo: después de cada tiro se despierta y se va a pasear.",
                    "Nivel 2: ¡la blanca es un armadillo! Después de cada tiro se despierta y se va a otro sitio. Te toca sacar.", "Armadillo dorado"),
                Level(3, "Billar Pinball", "BILLAR PINBALL", Venue.BarNoche, tables[TableImporter.Circular], new[] { ModifierKind.Pinball }, tex, Difficulty.Normal,
                    "Mesa circular del club inglés: los topes lanzan las bolas como en un pinball.",
                    "Nivel 3: noche de pinball. Los topes de la mesa redonda escupen las bolas. ¡Úsalos!", "Bola de pinball"),
                Level(4, "Paño Helado", "PAÑO HELADO", Venue.BarArtico, normal, new[] { ModifierKind.IcyFelt, ModifierKind.FrozenBalls }, pinguino, Difficulty.Normal,
                    "En el bar ártico el paño casi no frena y, cada pocos turnos, una bola se congela.",
                    "Nivel 4: bienvenido al Polo. El paño está helado y las bolas se congelan de vez en cuando.", "Pingüino de hielo"),
                Level(5, "Aurora Mística", "AURORA MÍSTICA", Venue.BarAurora, tables[TableImporter.Estrella], new[] { ModifierKind.MoonPockets }, pinguino, Difficulty.Dificil,
                    "Mesa en estrella: solo dos troneras están despiertas; las dormidas son portales.",
                    "Nivel 5: la estrella mística. Solo valen las troneras encendidas; las apagadas escupen la bola por otra punta.", "Estrella de amatista"),
                Level(6, "Hoyo en Uno", "HOYO EN UNO", Venue.Bar, tables[TableImporter.Minigolf], new ModifierKind[0], golfista, Difficulty.Dificil,
                    "Bola 8 en la mesa de minigolf: molino giratorio, lago y búnkeres de arena.",
                    "Nivel 6: noche de minigolf. Cuidado con las aspas del molino, el lago y la arena.", "Bandera de golf"),
                Level(7, "La Gran Final", "LA GRAN FINAL", Venue.BarFinal, normal, new[] { ModifierKind.Chaos }, kanjo, Difficulty.Dificil,
                    "Kanjo ha aparcado su deportivo dentro del bar. Caos: cada turno, una rareza al azar.",
                    "La Gran Final. Kanjo ha entrado con el coche. Cada turno, una rareza distinta. ¡Gana el torneo!", "Copa de oro"),
            };
            for (int i = 0; i < levels.Count - 1; i++) { levels[i].next = levels[i + 1]; EditorUtility.SetDirty(levels[i]); }

            var assets = ScriptableObject.CreateInstance<GameAssets>();
            assets.campaign = levels.ToArray();
            assets.tables = new[] { normal, tables[TableImporter.Circular], tables[TableImporter.Estrella], tables[TableImporter.Minigolf] };
            assets.rivals = new[] { tex, golfista, pinguino, kanjo };
            assets.challenges = BuildChallenges(assets.tables);
            assets.markerMaterial = SpriteMat("Marcador", Color.white);
            assets.armadilloWalker = walker;
            assets.armadilloBall = ballVisual;
            assets.iceBlock = BuildIceBlock();
            var saved = SaveAsset(assets, $"{DataDir}/GameAssets.asset");
            AssetDatabase.SaveAssets();
            return saved;
        }

        private static LevelDefinition Level(int number, string title, string board, Venue venue, TableDefinition table, ModifierKind[] mods,
            RivalProfile rival, Difficulty difficulty, string description, string welcome, string trophy)
        {
            var lv = ScriptableObject.CreateInstance<LevelDefinition>();
            lv.id = "nivel" + number;
            lv.number = number;
            lv.title = title;
            lv.boardTitle = board;
            lv.venue = venue;
            lv.table = table;
            lv.modifiers = mods;
            lv.rival = rival;
            lv.difficulty = difficulty;
            lv.description = description;
            lv.welcome = welcome;
            lv.trophyName = trophy;
            var saved = SaveAsset(lv, $"{DataDir}/Niveles/Nivel{number:00}_{title.Replace(" ", "")}.asset");
            saved.next = null;
            return saved;
        }

        // ------------------------------------------------------------------ Rivales

        private static RivalProfile BuildRival(string model, string display, float bubbleHeight, float pitch, float rate, string tagline,
            string[] intro, string[] goodShot, string[] miss, string[] foul, string[] playerFoul, string[] playerGood,
            string[] win, string[] lose, string[] weird)
        {
            var profile = ScriptableObject.CreateInstance<RivalProfile>();
            profile.displayName = display;
            profile.tagline = tagline;
            profile.voicePitch = pitch;
            profile.voiceRate = rate;
            profile.intro = intro; profile.goodShot = goodShot; profile.miss = miss; profile.foul = foul;
            profile.playerFoul = playerFoul; profile.playerGoodShot = playerGood; profile.win = win; profile.lose = lose; profile.weird = weird;

            string fbx = $"{CharDir}/{model}.fbx";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) != null)
            {
                ConfigureCharacterImport(fbx);
                var ctrl = CharacterController(fbx, $"{PrefabDir}/Rivales/{model}.controller");
                var root = new GameObject("Rival_" + model);
                var rc = root.AddComponent<RivalController>();
                var m = Model(fbx, "Modelo", root.transform);
                // Los personajes de Blender miran a -Z: girados 180° para que la raíz (que el juego orienta) mire al frente.
                m.transform.localRotation = Quaternion.Euler(0, 180, 0);
                var animator = m.GetComponent<Animator>();
                if (animator == null) animator = m.AddComponent<Animator>();
                animator.runtimeAnimatorController = ctrl;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                rc.animator = animator;
                rc.bubble = BuildSpeechBubble(root.transform, bubbleHeight, pitch, rate);
                profile.prefab = SavePrefab(root, $"{PrefabDir}/Rivales/Rival_{model}.prefab");
            }
            else Debug.LogWarning($"[Billar] Falta el modelo del rival {model} ({fbx}); jugará sin figura.");
            return SaveAsset(profile, $"{DataDir}/Rivales/{model}.asset");
        }

        /// <summary>Rig genérico sin avatar, ejes de Blender horneados y clips con nombre limpio (Tex_Rig|Idle → Idle).</summary>
        private static void ConfigureCharacterImport(string fbx)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            imp.bakeAxisConversion = true;
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;
                c.loopTime = LoopingStates.Contains(c.name);
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
        }

        private static AnimatorController CharacterController(string fbx, string path, string[] states = null, string defaultState = "Idle")
        {
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ctrl.layers[0].stateMachine;
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview"))
                .GroupBy(c => c.name).ToDictionary(g => g.Key, g => g.First());
            foreach (var name in states ?? RivalStates)
            {
                if (!clips.TryGetValue(name, out var clip)) { Debug.LogWarning($"[Billar] {fbx} no tiene el clip {name}"); continue; }
                var st = sm.AddState(name);
                st.motion = clip;
                if (name == defaultState) sm.defaultState = st;
            }
            return ctrl;
        }

        /// <summary>Bloque de hielo de Blender con material transparente (la colisión la añade FrozenBalls).</summary>
        private static GameObject BuildIceBlock()
        {
            const string fbx = Root + "/Art/Props/BloqueHielo.fbx";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(fbx) == null) { Debug.LogWarning("[Billar] Falta " + fbx); return null; }
            var go = Model(fbx, "BloqueHielo");
            var ice = TransparentMat("Hielo", new Color(0.75f, 0.9f, 1f, 0.45f), 0.92f);
            var crack = TransparentMat("HieloGrieta", new Color(0.95f, 0.98f, 1f, 0.75f), 0.6f);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mats[i] != null && mats[i].name.Contains("Grieta") ? crack : ice;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return SavePrefab(go, $"{PrefabDir}/Rarezas/BloqueHielo.prefab");
        }

        private static GameObject BuildArmadilloWalker()
        {
            string fbx = Root + "/Art/Armadillo/ArmadilloAndando.fbx";
            var ctrl = CharacterController(fbx, $"{PrefabDir}/Rarezas/ArmadilloAndando.controller", new[] { "RollOut", "Walk_Loop", "RollIntoBall" }, "RollOut");
            var root = new GameObject("ArmadilloAndando");
            // El modelo mira a -Z: va girado 180° bajo una raíz que mira a +Z.
            var model = Model(fbx, "Modelo", root.transform);
            model.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = ctrl;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return SavePrefab(root, $"{PrefabDir}/Rarezas/ArmadilloAndando.prefab");
        }

        private static SpeechBubble BuildSpeechBubble(Transform parent, float height, float pitch, float rate)
        {
            var c = Canvas("Bocadillo", parent, new Vector2(620, 170), 0.62f);
            c.transform.localPosition = new Vector3(0, height, 0);
            var group = c.gameObject.AddComponent<CanvasGroup>();
            var bg = Panel(c.transform, "Fondo", Vector2.zero, new Vector2(620, 170), new Color(0.98f, 0.96f, 0.9f, 0.95f));
            bg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            bg.type = UnityEngine.UI.Image.Type.Sliced;
            var tail = Panel(c.transform, "Pico", new Vector2(0, -92), new Vector2(30, 30), new Color(0.98f, 0.96f, 0.9f, 0.95f));
            tail.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            var t = Text(c.transform, "", 34, new Color(0.12f, 0.08f, 0.05f), Vector2.zero, new Vector2(580, 150));
            t.textWrappingMode = TextWrappingModes.Normal;
            var sb = c.gameObject.AddComponent<SpeechBubble>();
            sb.text = t;
            sb.group = group;
            sb.voicePitch = pitch;
            sb.syllablesPerSecond = rate;
            return sb;
        }
    }
}
