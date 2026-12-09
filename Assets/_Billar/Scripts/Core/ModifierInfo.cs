namespace Billar
{
    /// <summary>Nombres y compatibilidades de las rarezas (para la partida rápida y el modo caos).</summary>
    public static class ModifierInfo
    {
        public static string Name(ModifierKind k)
        {
            switch (k)
            {
                case ModifierKind.Armadillo: return "Armadillo";
                case ModifierKind.Pinball: return "Pinball";
                case ModifierKind.IcyFelt: return "Paño helado";
                case ModifierKind.FrozenBalls: return "Bolas congeladas";
                case ModifierKind.MoonPockets: return "Troneras lunares";
                case ModifierKind.Chaos: return "Caos";
                default: return k.ToString();
            }
        }

        /// <summary>¿Se puede usar esta rareza con esta mesa? (Pinball necesita topes.)</summary>
        public static bool CompatibleWith(ModifierKind k, TableDefinition table)
        {
            if (table == null) return true;
            return k != ModifierKind.Pinball || table.bumpers;
        }

        public static string VenueName(Venue v)
        {
            switch (v)
            {
                case Venue.BarNoche: return "Bar de noche";
                case Venue.BarArtico: return "Bar ártico";
                case Venue.BarAurora: return "Aurora boreal";
                case Venue.BarFinal: return "Bar destrozado";
                default: return "El Bar";
            }
        }
    }
}
