using System;
using TMPro;
using UnityEngine;

namespace Billar
{
    /// <summary>Créditos que suben despacio delante del jugador. Gatillo o B para volver.</summary>
    public sealed class CreditsRoll : MonoBehaviour
    {
        public RectTransform content;
        public TMP_Text text;
        public float speed = 60f;          // píxeles de canvas por segundo
        public float distance = 0.95f;

        private Action onClose;
        private float startY, endY, openedAt;

        [TextArea(10, 40)]
        public string body =
            "<size=140%><color=#FFD27A>BILLAR</color></size>\n<i>El Torneo Bizarro</i>\n\n\n" +
            "<color=#FFD27A>Campeón</color>\nTú\n\n" +
            "<color=#FFD27A>Rivales</color>\nTex el Vaquero\nTex Golfista\nDon Pingüino\nKanjo «Night 01»\n\n" +
            "<color=#FFD27A>Con la participación de</color>\nEl Armadillo (blanca)\nEl Oso del Polo (comentarista)\nUn deportivo sin marca\nUna pared que ya no está\n\n" +
            "<color=#FFD27A>Mesas</color>\nClásica · Club inglés (circular)\nMística (estrella) · Minigolf\n\n" +
            "<color=#FFD27A>Modelos</color>\nHechos en Blender\n\n" +
            "<color=#FFD27A>Motor</color>\nUnity · Meta Quest 3\n\n" +
            "<color=#FFD27A>Música de fondo</color>\n«El problema»\n\n" +
            "<color=#FFD27A>Ambiente de bar</color>\nColombian billar pool bar\nusbmed · Freesound #636450\n\n" +
            "<color=#FFD27A>Efectos y temas de la gramola</color>\nSintetizados por código\n\n\n" +
            "Gracias por jugar.\n\n<size=80%>Ningún armadillo, pingüino u oso\nsufrió daños durante el torneo.\nLa pared sí.</size>";


        public void Show(Transform head, Action closed)
        {
            onClose = closed;
            text.text = body;
            text.ForceMeshUpdate();
            float h = text.preferredHeight;
            var size = content.sizeDelta;
            content.sizeDelta = new Vector2(size.x, h);
            var parent = (RectTransform)content.parent;
            startY = -parent.rect.height * 0.5f - h * 0.5f;
            endY = parent.rect.height * 0.5f + h * 0.5f;
            content.anchoredPosition = new Vector2(0, startY);
            if (head != null)
            {
                Vector3 fwd = head.forward;
                fwd.y = 0;
                if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
                fwd.Normalize();
                transform.SetPositionAndRotation(head.position + fwd * distance, Quaternion.LookRotation(fwd));
            }
            openedAt = Time.unscaledTime;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            var p = content.anchoredPosition;
            p.y += speed * Time.unscaledDeltaTime;
            content.anchoredPosition = p;
            bool skip = Time.unscaledTime - openedAt > 0.5f && (BillarInput.ConfirmDown || BillarInput.ButtonBDown);
            if (p.y > endY || skip) Close();
        }

        private void Close()
        {
            gameObject.SetActive(false);
            onClose?.Invoke();
        }
    }
}
