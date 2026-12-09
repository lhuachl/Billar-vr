using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Billar.EditorTools
{
    public static partial class BillarBuilder
    {
        private static readonly Color Gold = new Color(0.98f, 0.82f, 0.42f);

        private static AimHud BuildAimHud()
        {
            var c = Canvas("HudApuntado", null, new Vector2(240, 120), 0.18f);
            var hud = c.gameObject.AddComponent<AimHud>();
            Panel(c.transform, "Fondo", Vector2.zero, new Vector2(240, 120), new Color(0, 0, 0, 0.55f));
            Text(c.transform, "POTENCIA", 18, new Color(0.9f, 0.85f, 0.7f), new Vector2(-40, 40), new Vector2(150, 26));
            Panel(c.transform, "BarraFondo", new Vector2(-40, 5), new Vector2(140, 22), new Color(0.15f, 0.15f, 0.15f, 0.9f));
            var fill = Panel(c.transform, "Barra", new Vector2(-40, 5), new Vector2(136, 18), Color.white);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            fill.fillAmount = 0;
            hud.powerFill = fill;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(0.3f, 0.9f, 0.4f), 0), new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0.6f), new GradientColorKey(new Color(1f, 0.25f, 0.15f), 1f) },
                      new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            hud.powerColors = g;
            Text(c.transform, "EFECTO", 16, new Color(0.9f, 0.85f, 0.7f), new Vector2(75, 48), new Vector2(90, 22));
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var circle = Panel(c.transform, "Blanca", new Vector2(75, -5), new Vector2(84, 84), new Color(0.95f, 0.95f, 0.9f));
            circle.sprite = knob;
            var dot = Panel(circle.transform, "Punto", Vector2.zero, new Vector2(16, 16), new Color(0.85f, 0.1f, 0.1f));
            dot.sprite = knob;
            hud.spinDot = dot.rectTransform;
            hud.spinRadiusPixels = 30f;
            Text(c.transform, "Gatillo: cargar · A: vista libre", 14, new Color(0.8f, 0.8f, 0.75f), new Vector2(-40, -38), new Vector2(160, 40));
            c.gameObject.SetActive(false);
            return hud;
        }

        /// <summary>Pizarra de Blender colgada en la pared (frente hacia +Z del modelo) con el marcador escrito encima.</summary>
        private static Scoreboard BuildScoreboard(Vector3 wallPos, Quaternion facing)
        {
            var board = Model(BoardFbx, "Pizarra");
            board.transform.SetPositionAndRotation(wallPos, facing);
            foreach (var t in board.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            // El canvas UGUI se ve desde su -Z: se gira 180 grados y se pega a la superficie (a 2 cm de la pared).
            var c = Canvas("Marcador", board.transform, new Vector2(1000, 520), 1.3f);
            c.transform.localPosition = new Vector3(0, 0, 0.022f);
            c.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var sb = c.gameObject.AddComponent<Scoreboard>();
            sb.titleLine = Text(c.transform, "BOLA 8", 58, Gold, new Vector2(0, 185), new Vector2(940, 80), FontStyles.Bold);
            sb.turnLine = Text(c.transform, "", 48, Color.white, new Vector2(0, 110), new Vector2(900, 60));
            sb.playerLine = Text(c.transform, "", 44, Color.white, new Vector2(0, 30), new Vector2(900, 56));
            sb.rivalLine = Text(c.transform, "", 44, Color.white, new Vector2(0, -35), new Vector2(900, 56));
            sb.messageLine = Text(c.transform, "", 34, new Color(1f, 0.75f, 0.45f), new Vector2(0, -125), new Vector2(900, 110));
            sb.messageLine.textWrappingMode = TextWrappingModes.Normal;
            sb.difficultyLine = Text(c.transform, "", 26, new Color(0.7f, 0.7f, 0.65f), new Vector2(0, -205), new Vector2(900, 36));
            return sb;
        }

        private static Toast BuildToast()
        {
            var c = Canvas("Mensaje", null, new Vector2(1000, 150), 0.75f);
            var group = c.gameObject.AddComponent<CanvasGroup>();
            Panel(c.transform, "Fondo", Vector2.zero, new Vector2(1000, 150), new Color(0.05f, 0.04f, 0.03f, 0.82f));
            var t = Text(c.transform, "", 40, new Color(1f, 0.92f, 0.75f), Vector2.zero, new Vector2(950, 140));
            t.textWrappingMode = TextWrappingModes.Normal;
            var toast = c.gameObject.AddComponent<Toast>();
            toast.text = t;
            toast.group = group;
            return toast;
        }

        private static PauseMenu BuildPauseMenu()
        {
            var root = new GameObject("[Pausa]");
            var pm = root.AddComponent<PauseMenu>();
            pm.pausePanel = MenuPanel("Pausa", root.transform, new[] { "Reanudar", "Reiniciar partida", "Recolocar triángulo", "Menú principal" }, "PAUSA");
            var go = MenuPanel("FinPartida", root.transform, new[] { "Revancha", "Siguiente nivel", "Menú principal" }, "", topOffset: 110);
            pm.gameOverPanel = go;
            var canvas = go.GetComponentInChildren<Canvas>().transform;
            pm.gameOverTitle = Text(canvas, "", 80, Color.white, new Vector2(0, 245), new Vector2(760, 100), FontStyles.Bold);
            pm.gameOverStars = Text(canvas, "", 52, Gold, new Vector2(0, 175), new Vector2(760, 70));
            pm.gameOverDetail = Text(canvas, "", 30, new Color(0.9f, 0.85f, 0.75f), new Vector2(0, 110), new Vector2(760, 70));
            pm.gameOverDetail.textWrappingMode = TextWrappingModes.Normal;
            pm.credits = BuildCredits(root.transform);
            pm.pausePanel.gameObject.SetActive(false);
            pm.gameOverPanel.gameObject.SetActive(false);
            return pm;
        }

        /// <summary>
        /// Panel de menú con botones verticales y un MenuNavigator. El alto de los botones se ajusta al número
        /// de opciones para que siempre quepan en el panel.
        /// </summary>
        private static MenuNavigator MenuPanel(string name, Transform parent, string[] labels, string title = null, float topOffset = 60)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var nav = root.AddComponent<MenuNavigator>();
            var c = Canvas("Canvas", root.transform, new Vector2(800, 640), 0.72f);
            c.transform.localPosition = new Vector3(0, -0.05f, -0.004f);
            if (title != null)
            {
                Panel(c.transform, "Fondo", Vector2.zero, new Vector2(800, 640), new Color(0.07f, 0.05f, 0.04f, 0.98f));
                if (title.Length > 0) Text(c.transform, title, 72, Gold, new Vector2(0, 230), new Vector2(760, 100), FontStyles.Bold);
            }
            float offset = title != null ? topOffset : 0;
            float available = 600 - offset * 2;
            float gap = labels.Length > 6 ? 10 : 16;
            float h = Mathf.Min(74, (available - gap * (labels.Length - 1)) / labels.Length);
            float font = 36 * Mathf.Clamp01(h / 74f + 0.15f);
            float top = (labels.Length - 1) * (h + gap) * 0.5f - offset;
            for (int i = 0; i < labels.Length; i++)
            {
                var bg = Panel(c.transform, "Boton_" + i, new Vector2(0, top - i * (h + gap)), new Vector2(600, h), new Color(0.12f, 0.09f, 0.06f, 0.85f));
                bg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                bg.type = Image.Type.Sliced;
                var label = Text(bg.transform, labels[i], font, Color.white, Vector2.zero, new Vector2(580, h));
                nav.items.Add(new MenuNavigator.Item { background = bg, label = label });
            }
            return nav;
        }

        private static Canvas Canvas(string name, Transform parent, Vector2 px, float widthMeters)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = px;
            float s = widthMeters / px.x;
            rt.localScale = new Vector3(s, s, s);
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            return canvas;
        }

        private static Image Panel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI Text(Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject("Texto", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            return t;
        }
    }
}
