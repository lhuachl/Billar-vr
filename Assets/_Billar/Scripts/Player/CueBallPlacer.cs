using System;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Bola en mano del jugador: mueves una blanca fantasma con el joystick (relativo a hacia donde miras)
    /// y la colocas con el gatillo. Verde = sitio válido, roja = se solapa, está fuera o dentro de un obstáculo.
    /// Solo cuenta una pulsación nueva: si el gatillo ya estaba apretado al empezar, hay que soltarlo antes.
    /// </summary>
    public sealed class CueBallPlacer : MonoBehaviour
    {
        public BallSet balls;
        public TableViewRig view;
        public Renderer ghost;
        public Color validColor = new Color(0.3f, 1f, 0.4f, 0.55f);
        public Color invalidColor = new Color(1f, 0.25f, 0.2f, 0.55f);
        public float moveSpeed = 0.55f;

        public bool Active { get; private set; }
        private Action onPlaced;
        private Vector3 position;
        private MaterialPropertyBlock mpb;
        private bool needsRelease;
        private int inputFrom;

        /// <param name="start">Dónde aparece la blanca fantasma (por defecto, el punto de cabeza).</param>
        public void Begin(Action placed, Vector3? start = null)
        {
            onPlaced = placed;
            Active = true;
            needsRelease = true;
            inputFrom = Time.frameCount + 1;
            mpb ??= new MaterialPropertyBlock();
            balls.Cue.Park();
            var table = balls.table;
            position = start ?? table.HeadSpot;
            if (!balls.IsPositionFree(position, balls.Cue)) position = balls.FindFreeSpot(balls.Cue) ?? table.HeadSpot;
            ghost.gameObject.SetActive(true);
            view.EnterFreeView(TableViewRig.YawOf(table.LongAxis));
            Refresh();
        }

        private void Update()
        {
            if (!Active) return;
            if (Time.timeScale == 0f) { needsRelease = true; inputFrom = Time.frameCount + 2; return; }
            if (needsRelease && !BillarInput.TriggerHeld) needsRelease = false;

            Vector2 move = BillarInput.LeftStick;
            if (move.sqrMagnitude < 0.02f) move = BillarInput.RightStick;
            if (move.sqrMagnitude > 0.02f)
            {
                float yaw = view.head.eulerAngles.y;
                Vector3 fwd = TableViewRig.DirOf(yaw);
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                Vector3 next = position + (right * move.x + fwd * move.y) * moveSpeed * Time.deltaTime;
                // Solo se mueve si sigue dentro del contorno de la mesa (sirve para cualquier forma).
                var table = balls.table;
                var local = table.WorldToLocal2D(next);
                if (table.IsInsidePlayArea(local, 0.003f)) position = table.LocalToBallWorld(local);
            }

            bool valid = Refresh();
            if (valid && !needsRelease && Time.frameCount >= inputFrom && BillarInput.TriggerPressed)
            {
                Active = false;
                ghost.gameObject.SetActive(false);
                balls.Cue.PlaceAt(position);
                onPlaced?.Invoke();
            }
        }

        private bool Refresh()
        {
            ghost.transform.position = position;
            bool valid = balls.IsPositionFree(position, balls.Cue);
            mpb.SetColor("_BaseColor", valid ? validColor : invalidColor);
            mpb.SetColor("_Color", valid ? validColor : invalidColor);
            ghost.SetPropertyBlock(mpb);
            return valid;
        }

        public void Cancel()
        {
            Active = false;
            if (ghost) ghost.gameObject.SetActive(false);
        }
    }
}
