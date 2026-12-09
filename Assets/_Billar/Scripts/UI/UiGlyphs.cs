namespace Billar
{
    /// <summary>
    /// Iconos dentro del texto (sprites del TMP_SpriteAsset «Estrellas», sacado de Art/UI/Sprites/iconos.png):
    /// nunca caracteres Unicode sueltos como icono.
    /// </summary>
    public static class UiGlyphs
    {
        public const string Star = "<sprite name=\"estrella\">";
        public const string EmptyStar = "<sprite name=\"estrella_vacia\">";
        private const string Left = "<sprite name=\"flecha_izq\">";
        private const string Right = "<sprite name=\"flecha_der\">";

        /// <summary>Tres estrellas: <paramref name="stars"/> llenas y el resto vacías.</summary>
        public static string Stars(int stars)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < 3; i++) sb.Append(i < stars ? Star : EmptyStar);
            return sb.ToString();
        }

        /// <summary>Valor que se cambia con el joystick: «Mesa:  ◂ Clásica ▸» con flechas dibujadas.</summary>
        public static string Choice(string label, string value) => $"{label}  {Left} {value} {Right}";
    }
}
