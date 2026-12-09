using System;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Datos de una mesa (generados por el builder desde Modelos3D/Mesas/&lt;Mesa&gt;/&lt;Mesa&gt;_geometria.json,
    /// o desde las medidas de la mesa normal). Todas las posiciones están en el espacio local de la mesa (x, z),
    /// con el origen en el suelo y en el centro.
    /// </summary>
    [CreateAssetMenu(menuName = "Billar/Mesa", fileName = "Mesa")]
    public sealed class TableDefinition : ScriptableObject
    {
        public enum Shape { Rectangle, Circle, Polygon }

        [Serializable]
        public struct Pocket
        {
            public Vector2 center;
            public float radius;
            [Tooltip("Dirección hacia fuera de la mesa (calculada a partir del contorno)")]
            public Vector2 outward;
            [Tooltip("Ángulo máximo de entrada respecto a 'outward' (grados), para la IA")]
            public float entryLimit;
        }

        [Serializable]
        public struct Ellipse
        {
            public Vector2 center;
            public Vector2 semiAxes;
            public bool Contains(Vector2 p)
            {
                Vector2 d = p - center;
                return (d.x * d.x) / (semiAxes.x * semiAxes.x) + (d.y * d.y) / (semiAxes.y * semiAxes.y) <= 1f;
            }
        }

        public string displayName = "Mesa";
        public GameObject model;
        [Tooltip("Prefab de la mesa con sus colisiones (lo genera el builder)")]
        public GameObject prefab;

        [Header("Superficie de juego (local)")]
        public float feltHeight = 0.785f;
        public Shape shape = Shape.Rectangle;
        public float halfLength = 1.1175f;
        public float halfWidth = 0.5588f;
        public float radius = 1.07f;
        [Tooltip("Contorno de la zona de juego (nariz de las bandas) en orden antihorario visto desde arriba")]
        public Vector2[] contour = new Vector2[0];

        [Header("Troneras")]
        public Pocket[] pockets = new Pocket[0];

        [Header("Puntos de la mesa")]
        public Vector2 headSpot = new Vector2(-0.55875f, 0f);
        public Vector2 footSpot = new Vector2(0.55875f, 0f);
        [Tooltip("Dirección del triángulo: del vértice hacia la última fila")]
        public Vector2 rackDirection = Vector2.right;

        [Header("Rasgos")]
        [Tooltip("Tiene topes de goma (la rareza Pinball solo funciona con topes)")]
        public bool bumpers;

        [Header("Circuito")]
        [Tooltip("Bucle cerrado por el centro de la pista (local, x/z) que siguen los coches teledirigidos")]
        public Vector2[] raceLine = new Vector2[0];

        [Header("Zonas estampadas (minigolf)")]
        public Ellipse[] water = new Ellipse[0];
        public Ellipse[] sand = new Ellipse[0];

        [Header("Paño")]
        [Tooltip("Deceleración por rodadura (m/s²)")]
        public float rollDecel = 0.16f;
        [Tooltip("Multiplicador de la deceleración en la arena")]
        public float sandDecelFactor = 9f;
    }
}
