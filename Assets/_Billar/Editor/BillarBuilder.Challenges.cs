using System;
using UnityEditor;
using UnityEngine;
using S = Billar.ChallengeDefinition.BallSpot;

namespace Billar.EditorTools
{
    /// <summary>
    /// Los desafíos (Data/Desafios): bolas colocadas a mano en coordenadas locales de cada mesa.
    /// Mesas: [0] normal 2.24×1.12 · [1] circular r≈1.08 con topes · [2] estrella · [3] minigolf 2.8×1.4 ·
    /// [4] circuito (estadio 2.9×1.5, isla central |x|≤0.85, |z|≤0.15; rectas en z = ±0.45).
    /// </summary>
    public static partial class BillarBuilder
    {
        private const string ChallengeDir = Root + "/Data/Desafios";

        private static ChallengeDefinition[] BuildChallenges(TableDefinition[] t)
        {
            EnsureFolder(ChallengeDir);
            TableDefinition normal = t[0], circ = t[1], star = t[2], golf = t[3], track = t[4];
            var none = new ModifierKind[0];
            var list = new System.Collections.Generic.List<ChallengeDefinition>
            {
                // ---------------- Mesa clásica
                Ch("calentamiento", "Calentamiento", "Mete la 1. Fácil... ¿no?", Venue.Bar, normal, none,
                    new Vector2(-0.5f, 0f), new[] { new S(1, 0.6f, 0.3f) }, new[] { 1 }, c => c.par = 1),
                Ch("tronera_marcada", "Tronera marcada", "Mete la 3 en la tronera que brilla.", Venue.Bar, normal, none,
                    new Vector2(0.5f, -0.1f), new[] { new S(3, 0f, 0.35f), new S(12, -0.6f, -0.3f) }, new[] { 3 }, c => { c.pocket = 3; c.par = 1; }),
                Ch("por_la_banda", "Por la banda", "Mete la 5 haciendo que toque al menos una banda antes de entrar.", Venue.Bar, normal, none,
                    new Vector2(-0.4f, 0f), new[] { new S(5, 0.3f, -0.3f) }, new[] { 5 }, c => { c.minCushions = 1; c.par = 1; }),
                Ch("combinacion", "Combinación", "Toca primero la 2 para que ella meta la 8 en la tronera que brilla.", Venue.Bar, normal, none,
                    new Vector2(-0.4f, -0.1f), new[] { new S(2, 0.586f, 0.185f), new S(8, 0.75f, 0.3f) }, new[] { 8 },
                    c => { c.firstContact = 2; c.pocket = 5; c.par = 1; }),
                Ch("en_orden", "En orden", "Mete la 9, luego la 10 y luego la 11. En ese orden.", Venue.Bar, normal, none,
                    new Vector2(-0.3f, -0.1f), new[] { new S(9, 0.5f, -0.3f), new S(10, 0.7f, 0.35f), new S(11, -0.6f, 0.3f) }, new[] { 9, 10, 11 },
                    c => { c.inOrder = true; c.par = 3; }),
                Ch("sin_la_ocho", "Ni rozar la 8", "Mete la 6 y la 7. Si cae la 8, se acabó.", Venue.Bar, normal, none,
                    new Vector2(-0.6f, 0f), new[] { new S(6, 0.2f, -0.35f), new S(7, 0.85f, 0.1f), new S(8, 0.55f, -0.15f) }, new[] { 6, 7 },
                    c => c.par = 2),

                // ---------------- Paño helado
                Ch("patinaje", "Patinaje artístico", "El paño casi no frena: mete la 4 sin que la blanca la siga.", Venue.BarArtico, normal, new[] { ModifierKind.IcyFelt },
                    new Vector2(-0.9f, 0.3f), new[] { new S(4, 0.9f, -0.4f) }, new[] { 4 }, c => c.par = 1),
                Ch("hielo_doble", "Doble en el hielo", "Mete la 13 por una banda en el paño helado.", Venue.BarArtico, normal, new[] { ModifierKind.IcyFelt },
                    new Vector2(-0.7f, -0.2f), new[] { new S(13, 0.4f, 0.25f) }, new[] { 13 }, c => { c.minCushions = 1; c.par = 2; }),

                // ---------------- Circular con topes de pinball
                Ch("rebote_loco", "Rebote loco", "Mete la 6 en un tiro en el que alguna bola toque un tope.", Venue.BarNoche, circ, new[] { ModifierKind.Pinball },
                    new Vector2(-0.45f, 0.1f), new[] { new S(6, 0.3f, -0.42f) }, new[] { 6 }, c => { c.minBumpers = 1; c.par = 2; }),
                Ch("triple_tope", "Multibola", "Toca 3 topes y mete la 5 en el mismo tiro.", Venue.BarNoche, circ, new[] { ModifierKind.Pinball },
                    new Vector2(-0.75f, 0f), new[] { new S(5, 0.3f, 0.35f), new S(14, -0.25f, -0.35f) }, new[] { 5 }, c => { c.minBumpers = 3; c.par = 3; }),
                Ch("mesa_redonda", "Mesa redonda", "Mete la 12 y la 13 en la mesa del club inglés.", Venue.BarNoche, circ, new[] { ModifierKind.Pinball },
                    new Vector2(-0.6f, -0.3f), new[] { new S(12, -0.3f, 0.3f), new S(13, 0.4f, -0.2f) }, new[] { 12, 13 }, c => c.par = 2),

                // ---------------- Estrella con lunas
                Ch("tronera_despierta", "Tronera despierta", "Solo las troneras encendidas se tragan bolas. Mete la 7.", Venue.BarAurora, star, new[] { ModifierKind.MoonPockets },
                    new Vector2(0f, -0.3f), new[] { new S(7, 0f, 0.25f) }, new[] { 7 }, c => c.par = 2),
                Ch("viaje_astral", "Viaje astral", "Haz que una bola cruce un portal (una tronera dormida) y mete la 14.", Venue.BarAurora, star, new[] { ModifierKind.MoonPockets },
                    new Vector2(-0.2f, -0.35f), new[] { new S(14, 0.25f, 0.2f), new S(3, -0.3f, 0.3f) }, new[] { 14 }, c => { c.needPortal = true; c.par = 3; }),
                Ch("cinco_puntas", "Cinco puntas", "Mete la 1 y la 2 en la mesa mística.", Venue.BarAurora, star, new[] { ModifierKind.MoonPockets },
                    new Vector2(0f, -0.45f), new[] { new S(1, -0.3f, 0.1f), new S(2, 0.3f, 0.2f) }, new[] { 1, 2 }, c => c.par = 3),

                // ---------------- Minigolf
                Ch("el_tunel", "El túnel del molino", "Haz pasar una bola por el túnel del molino y mete la 9.", Venue.Bar, golf, none,
                    new Vector2(-0.7f, -0.06f), new[] { new S(9, 0.6f, 0.1f) }, new[] { 9 },
                    c => { c.needZone = true; c.zoneCenter = Vector2.zero; c.zoneHalf = new Vector2(0.12f, 0.05f); c.zoneName = "el túnel del molino"; c.par = 2; }),
                Ch("hoyo_en_uno", "Hoyo en uno", "Mete la 8 en la tronera que brilla al primer tiro, esquivando las rocas.", Venue.Bar, golf, none,
                    new Vector2(0.2f, 0f), new[] { new S(8, 0.9f, 0.45f) }, new[] { 8 }, c => { c.pocket = 0; c.par = 1; c.maxShots = 1; }),
                Ch("tronco", "Golpe de tronco", "Mete la 11 haciendo que rebote antes en una banda o un obstáculo.", Venue.Bar, golf, none,
                    new Vector2(-0.6f, -0.1f), new[] { new S(11, -1.0f, 0.48f) }, new[] { 11 }, c => { c.minCushions = 1; c.par = 2; }),

                // ---------------- Circuito nocturno
                Ch("chicane", "Chicane", "La 4 está en la otra recta: rodea la isla por la curva y métela.", Venue.BarNoche, track, none,
                    new Vector2(0.5f, 0.45f), new[] { new S(4, -0.45f, -0.5f) }, new[] { 4 }, c => { c.minCushions = 1; c.par = 2; }),
                Ch("nitro_recta", "Nitro en la recta", "Con nitro la blanca sale disparada. Mete la 9 sin pasarte.", Venue.BarNoche, track, new[] { ModifierKind.Nitro },
                    new Vector2(-0.7f, -0.45f), new[] { new S(9, 0.25f, -0.55f), new S(1, 0.6f, -0.3f) }, new[] { 9 }, c => c.par = 1),
            };
            return list.ToArray();
        }

        private static ChallengeDefinition Ch(string id, string title, string desc, Venue venue, TableDefinition table, ModifierKind[] mods,
                                              Vector2 cue, S[] balls, int[] targets, Action<ChallengeDefinition> setup)
        {
            string path = $"{ChallengeDir}/{id}.asset";
            var c = AssetDatabase.LoadAssetAtPath<ChallengeDefinition>(path);
            if (c == null)
            {
                c = ScriptableObject.CreateInstance<ChallengeDefinition>();
                AssetDatabase.CreateAsset(c, path);
            }
            c.id = id; c.title = title; c.description = desc;
            c.venue = venue; c.table = table; c.modifiers = mods;
            c.cue = cue; c.balls = balls; c.targets = targets;
            c.pocket = -1; c.inOrder = false; c.firstContact = -1; c.minCushions = 0; c.minBumpers = 0;
            c.needPortal = false; c.needZone = false; c.par = 1; c.maxShots = 0;
            setup(c);
            EditorUtility.SetDirty(c);
            return c;
        }
    }
}
