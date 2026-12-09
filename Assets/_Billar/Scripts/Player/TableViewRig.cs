using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Mueve el Camera Rig de Meta para el modo sentado: detrás de la blanca al apuntar,
    /// o rodeando la mesa en vista libre. Compensa la posición real de la cabeza del jugador.
    /// </summary>
    public sealed class TableViewRig : MonoBehaviour
    {
        public Transform rigRoot;
        public Transform head;
        public TableGeometry table;
        public ComfortOverlay comfort;

        [Header("Apuntado")]
        public float aimDistance = 0.78f;
        public float aimEyeAboveBall = 0.34f;

        [Header("Vista libre")]
        public float freeDistance = 2.1f;
        public float freeEyeAboveFelt = 0.85f;
        public float orbitSpeed = 55f;

        public bool FreeView { get; private set; }
        public float FreeYaw { get; private set; }

        private void Awake()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
        }

        public static float YawOf(Vector3 dir) => Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        public static Vector3 DirOf(float yaw) => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        /// <summary>Coloca la cabeza del jugador detrás de un punto, mirando hacia yaw.</summary>
        public void PlaceBehind(Vector3 pivot, float yaw, bool blink = true)
        {
            FreeView = false;
            Vector3 eye = pivot - DirOf(yaw) * aimDistance + Vector3.up * aimEyeAboveBall;
            MoveHeadTo(eye, yaw, blink);
        }

        /// <summary>Gira el rig alrededor del pivote (la blanca) al cambiar el apuntado.</summary>
        public void Orbit(Vector3 pivot, float deltaYaw)
        {
            if (Mathf.Abs(deltaYaw) < 1e-4f) return;
            rigRoot.RotateAround(pivot, Vector3.up, deltaYaw);
            comfort?.ReportRotation(Mathf.Abs(deltaYaw) / Mathf.Max(Time.deltaTime, 1e-4f));
        }

        /// <summary>Vista libre: de pie junto a la mesa mirando al centro.</summary>
        public void EnterFreeView(float yawAroundTable, bool blink = true)
        {
            FreeView = true;
            FreeYaw = yawAroundTable;
            ApplyFree(blink);
        }

        /// <summary>Vista libre desde el lado de la mesa más cercano a la cabeza actual.</summary>
        public void EnterFreeViewFromCurrent()
        {
            Vector3 fromCenter = head.position - table.Center;
            fromCenter.y = 0;
            float yaw = fromCenter.sqrMagnitude > 0.01f ? YawOf(-fromCenter) : 0f;
            EnterFreeView(yaw);
        }

        /// <summary>Actualiza la vista libre con el joystick (x = rodear, y = acercar/alejar).</summary>
        public void UpdateFreeView(Vector2 stick)
        {
            if (!FreeView) return;
            float dz = Mathf.Abs(stick.x) > 0.15f ? stick.x : 0f;
            float dy = Mathf.Abs(stick.y) > 0.3f ? stick.y : 0f;
            if (dz == 0f && dy == 0f) return;
            float delta = -dz * orbitSpeed * Time.deltaTime;
            FreeYaw += delta;
            freeDistance = Mathf.Clamp(freeDistance - dy * 1.2f * Time.deltaTime, 1.2f, 3.2f);
            ApplyFree(false);
            if (dz != 0f) comfort?.ReportRotation(Mathf.Abs(delta) / Mathf.Max(Time.deltaTime, 1e-4f));
        }

        private void ApplyFree(bool blink)
        {
            Vector3 lookDir = DirOf(FreeYaw);
            Vector3 eye = table.Center - lookDir * freeDistance + Vector3.up * freeEyeAboveFelt;
            MoveHeadTo(eye, FreeYaw, blink);
        }

        private void MoveHeadTo(Vector3 eyeWorld, float yaw, bool blink)
        {
            if (rigRoot == null || head == null) return;
            float headYaw = head.eulerAngles.y;
            rigRoot.RotateAround(head.position, Vector3.up, Mathf.DeltaAngle(headYaw, yaw));
            rigRoot.position += eyeWorld - head.position;
            if (blink) comfort?.Blink();
        }
    }
}
