using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Catálogo del juego (lo rellena el builder): niveles de la campaña, mesas, rivales y prefabs de las rarezas.
    /// Lo usan el menú (para listar) y el MatchBootstrap (para montar la partida).
    /// </summary>
    [CreateAssetMenu(menuName = "Billar/Catálogo", fileName = "GameAssets")]
    public sealed class GameAssets : ScriptableObject
    {
        public LevelDefinition[] campaign = new LevelDefinition[0];
        public TableDefinition[] tables = new TableDefinition[0];
        public RivalProfile[] rivals = new RivalProfile[0];

        [Header("Rarezas")]
        public GameObject armadilloWalker;
        public GameObject armadilloBall;
        public GameObject iceBlock;
        public GameObject portalEffect;
        [Tooltip("Coche teledirigido (Gran Final): el modelo con su colisión; la rareza le pone el color")]
        public GameObject rcCar;
        [Tooltip("Mando de los coches teledirigidos (en la mano de Kanjo)")]
        public GameObject rcRemote;

        [Header("Desafíos")]
        public ChallengeDefinition[] challenges = new ChallengeDefinition[0];
        public Material markerMaterial;
    }
}
