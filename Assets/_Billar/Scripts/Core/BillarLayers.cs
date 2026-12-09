using UnityEngine;

namespace Billar
{
    /// <summary>Capas de física del juego. "Obstaculos" la crea el builder (topes, molino, faro, troncos...).</summary>
    public static class BillarLayers
    {
        public const string ObstacleName = "Obstaculos";

        private static int obstacleMask = -1;

        /// <summary>Máscara de la capa de obstáculos (0 si la capa no existe).</summary>
        public static int ObstacleMask
        {
            get
            {
                if (obstacleMask < 0)
                {
                    int layer = LayerMask.NameToLayer(ObstacleName);
                    obstacleMask = layer >= 0 ? 1 << layer : 0;
                }
                return obstacleMask;
            }
        }

        /// <summary>¿Hay un obstáculo entre a y b para una bola de radio r?</summary>
        public static bool ObstacleBetween(Vector3 a, Vector3 b, float r)
        {
            int mask = ObstacleMask;
            if (mask == 0) return false;
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return false;
            return Physics.SphereCast(a, r, d / len, out _, len, mask, QueryTriggerInteraction.Ignore);
        }
    }
}
