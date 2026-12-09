using System;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Un desafío: bolas ya colocadas y un objetivo de 1 a pocos tiros. Estrellas por tiros usados:
    /// ★★★ en «par» tiros o menos, ★★ con uno más, ★ con dos más (o hasta <see cref="maxShots"/>).
    /// Las posiciones son coordenadas locales de la mesa (x a lo largo, y = z de Unity a lo ancho).
    /// </summary>
    [CreateAssetMenu(menuName = "Billar/Desafío", fileName = "Desafio")]
    public sealed class ChallengeDefinition : ScriptableObject
    {
        [Serializable]
        public struct BallSpot
        {
            public int number;
            public Vector2 pos;
            public BallSpot(int n, float x, float y) { number = n; pos = new Vector2(x, y); }
        }

        public string id = "desafio";
        public string title = "Desafío";
        [TextArea] public string description;

        [Header("Mesa")]
        public Venue venue = Venue.Bar;
        public TableDefinition table;
        public ModifierKind[] modifiers = new ModifierKind[0];

        [Header("Bolas")]
        public Vector2 cue;
        public BallSpot[] balls = new BallSpot[0];

        [Header("Objetivo")]
        [Tooltip("Hay que meter todas estas bolas")]
        public int[] targets = new int[0];
        [Tooltip("Tronera obligatoria para las bolas objetivo (-1 = cualquiera)")]
        public int pocket = -1;
        [Tooltip("Meterlas en el orden de la lista")]
        public bool inOrder;
        [Tooltip("Primera bola que debe tocar la blanca (-1 = cualquiera)")]
        public int firstContact = -1;
        [Tooltip("Bandas u obstáculos que debe tocar cada bola objetivo antes de entrar")]
        public int minCushions;
        [Tooltip("Toques de tope de pinball en el tiro que mete una bola objetivo")]
        public int minBumpers;
        [Tooltip("Alguna bola debe usar un portal (troneras dormidas de la mesa estrella)")]
        public bool needPortal;
        [Tooltip("Alguna bola debe pasar por esta zona (p. ej. el túnel del molino)")]
        public bool needZone;
        public Vector2 zoneCenter;
        public Vector2 zoneHalf = new Vector2(0.1f, 0.05f);
        public string zoneName = "el túnel";

        [Header("Tiros")]
        [Min(1)] public int par = 1;
        [Tooltip("Tiros máximos (0 = par + 2)")]
        public int maxShots;

        public int MaxShots => maxShots > 0 ? maxShots : par + 2;

        public bool InZone(Vector2 local) =>
            Mathf.Abs(local.x - zoneCenter.x) <= zoneHalf.x && Mathf.Abs(local.y - zoneCenter.y) <= zoneHalf.y;

        public int StarsFor(int shots) => shots <= par ? 3 : shots <= par + 1 ? 2 : 1;
    }
}
