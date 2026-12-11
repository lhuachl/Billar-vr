using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Carta de lotería de un nivel de la campaña (prefab UI_MenuPrincipal). El MenuNavigator la eleva e inclina
    /// al enfocarla; al aceptarla se da la vuelta y enseña el reverso azul con el número antes de cargar el nivel.
    /// </summary>
    public sealed class LoteriaCard : MonoBehaviour
    {
        public RectTransform flip;         // lo que gira (contiene el frente y el reverso)
        public RectTransform shadow;       // sombra suave: sube con la carta y se estrecha al girar
        public GameObject front, back;
        public TMP_Text number, title, stars, backNumber;
        public float flipSeconds = 0.45f;

        public void Set(int n, string levelTitle, int starCount)
        {
            if (number != null) number.text = n.ToString();
            if (backNumber != null) backNumber.text = n.ToString();
            if (title != null) title.text = levelTitle.ToUpperInvariant();
            if (stars != null) stars.text = UiGlyphs.Stars(starCount);
        }

        /// <summary>Da la vuelta a la carta (tiempo sin escalar) y luego llama a <paramref name="done"/>.</summary>
        public void FlipThen(Action done) => StartCoroutine(FlipRoutine(done));

        private IEnumerator FlipRoutine(Action done)
        {
            float t = 0f;
            bool swapped = false;
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.unscaledDeltaTime / flipSeconds);
                float e = 1f - Mathf.Pow(1f - t, 3f);   // ease-out
                float angle = 180f * e;
                if (!swapped && angle >= 90f)
                {
                    swapped = true;
                    front.SetActive(false);
                    back.SetActive(true);
                }
                flip.localRotation = Quaternion.Euler(0f, angle, 0f);
                if (shadow != null) shadow.localScale = new Vector3(Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad)), 1f, 1f);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.25f);
            done?.Invoke();
        }
    }
}
