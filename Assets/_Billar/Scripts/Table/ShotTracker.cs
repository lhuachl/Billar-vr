using UnityEngine;

namespace Billar
{
    /// <summary>Registra los eventos de un tiro (primer contacto, bandas, troneras) para las reglas.</summary>
    public sealed class ShotTracker : MonoBehaviour
    {
        public static ShotTracker Instance { get; private set; }

        public bool Recording { get; private set; }
        private ShotRecord record = new ShotRecord();

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>El tiro que se está registrando (para quien quiera anotar algo más).</summary>
        public ShotRecord Current => record;

        public void BeginShot()
        {
            record = new ShotRecord();
            Recording = true;
        }

        public ShotRecord EndShot()
        {
            Recording = false;
            return record;
        }

        public void ReportBallContact(Ball a, Ball b)
        {
            if (!Recording || record.firstContact >= 0) return;
            if (a.IsCue) record.firstContact = b.number;
            else if (b.IsCue) record.firstContact = a.number;
        }

        public void ReportCushion(Ball ball)
        {
            if (!Recording || record.firstContact < 0) return;
            record.cushionAfterContact = true;
            record.cushionsOf[ball.number] = record.CushionsOf(ball.number) + 1;
        }

        public void ReportPocketed(Ball ball, int pocket)
        {
            if (!Recording) return;
            if (ball.IsCue) record.cueBallScratched = true;
            else if (!record.pocketed.Contains(ball.number)) record.pocketed.Add(ball.number);
            record.pocketOf[ball.number] = pocket;
        }

        public void ReportOffTable(Ball ball)
        {
            if (!Recording) return;
            if (ball.IsCue) record.cueBallScratched = true;
            else if (!record.offTable.Contains(ball.number)) record.offTable.Add(ball.number);
        }
    }
}
