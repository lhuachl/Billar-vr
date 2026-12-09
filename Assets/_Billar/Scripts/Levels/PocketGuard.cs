using System;
using UnityEngine;

namespace Billar
{
    /// <summary>
    /// Mientras dura, ninguna tronera se traga bolas: la que entraría vuelve a un sitio libre de la mesa.
    /// Lo usan las escenas que mueven bolas fuera de un tiro (coches teledirigidos, la embestida), para que
    /// la partida no se decida sin que nadie haya tirado. Guarda el interceptor anterior (troneras lunares)
    /// y lo devuelve al terminar.
    /// </summary>
    public sealed class PocketGuard : IDisposable
    {
        private readonly Func<Ball, int, bool> previous;
        private readonly Func<Ball, int, bool> mine;
        private bool disposed;

        public PocketGuard(BallSet balls, Action<Ball> onSaved = null)
        {
            previous = Ball.PocketInterceptor;
            mine = (ball, pocket) =>
            {
                balls.Respot(ball);
                onSaved?.Invoke(ball);
                return true;
            };
            Ball.PocketInterceptor = mine;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            // Si otra rareza ha cambiado el interceptor entretanto, se respeta el suyo.
            if (Ball.PocketInterceptor == mine) Ball.PocketInterceptor = previous;
        }
    }
}
