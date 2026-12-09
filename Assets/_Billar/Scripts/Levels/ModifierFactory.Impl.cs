using UnityEngine;

namespace Billar
{
    /// <summary>Crea las rarezas de Scripts/Levels para el MatchBootstrap (y las del modo caos).</summary>
    public static partial class ModifierFactory
    {
        static partial void CreateImpl(ModifierKind kind, GameObject host, MatchBootstrap match, ref LevelModifier result)
        {
            result = Build(kind, host, match);
        }

        private static LevelModifier Build(ModifierKind kind, GameObject host, MatchBootstrap match)
        {
            var table = match.Table;
            var toast = match.turns != null ? match.turns.toast : null;
            switch (kind)
            {
                case ModifierKind.Pinball:
                {
                    var m = host.AddComponent<PinballBumpers>();
                    m.Init(table);
                    return m;
                }
                case ModifierKind.IcyFelt:
                {
                    var m = host.AddComponent<IcyFelt>();
                    m.Init(table);
                    return m;
                }
                case ModifierKind.FrozenBalls:
                {
                    var m = host.AddComponent<FrozenBalls>();
                    m.Init(match.balls, toast, match.assets != null ? match.assets.iceBlock : null);
                    m.iceMaterial = RailMaterial(table);
                    return m;
                }
                case ModifierKind.MoonPockets:
                {
                    var m = host.AddComponent<MoonPockets>();
                    m.Init(table, match.balls, match.boards);
                    return m;
                }
                case ModifierKind.Nitro:
                {
                    var m = host.AddComponent<NitroBoost>();
                    m.Init(match.turns != null ? match.turns.strike : null, match.balls, match.assets != null ? match.assets.markerMaterial : null);
                    return m;
                }
                case ModifierKind.Drift:
                {
                    var m = host.AddComponent<DriftFelt>();
                    m.Init(match.balls);
                    return m;
                }
                case ModifierKind.RcCars:
                {
                    if (!ModifierInfo.CompatibleWith(kind, table != null ? table.definition : null)) return null;
                    var m = host.AddComponent<RcCars>();
                    m.Init(table, match.balls, toast, match.assets != null ? match.assets.rcCar : null,
                           match.assets != null ? match.assets.rcRemote : null, match.Rival);
                    return m;
                }
                case ModifierKind.Chaos:
                {
                    var chaos = host.AddComponent<ChaosMode>();
                    var list = new System.Collections.Generic.List<LevelModifier>();
                    foreach (var k in ChaosPool)
                    {
                        if (!ModifierInfo.CompatibleWith(k, table != null ? table.definition : null)) continue;
                        var child = new GameObject("Caos_" + k);
                        child.transform.SetParent(host.transform, false);
                        var m = Build(k, child, match);
                        if (m is FrozenBalls fb) { fb.everyTurns = 1; fb.durationTurns = 2; }
                        if (m != null) list.Add(m);
                    }
                    chaos.Init(list, toast, match.boards);
                    return chaos;
                }
                default:
                    return null;
            }
        }

        /// <summary>Rarezas que puede sacar el caos (las incompatibles con la mesa se saltan).</summary>
        public static readonly ModifierKind[] ChaosPool =
            { ModifierKind.IcyFelt, ModifierKind.FrozenBalls, ModifierKind.MoonPockets, ModifierKind.Pinball, ModifierKind.Nitro, ModifierKind.Drift };

        /// <summary>Material físico de las bandas de la mesa (el hielo rebota igual).</summary>
        private static PhysicsMaterial RailMaterial(TableGeometry table)
        {
            if (table == null) return null;
            foreach (var c in table.GetComponentsInChildren<Cushion>(true))
            {
                var col = c.GetComponent<Collider>();
                if (col != null && col.sharedMaterial != null) return col.sharedMaterial;
            }
            return null;
        }
    }
}
