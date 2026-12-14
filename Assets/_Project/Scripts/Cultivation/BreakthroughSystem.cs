using UnityEngine;

namespace TuTien
{
    public static class BreakthroughSystem
    {
        public static BreakthroughOutcome Attempt(CharacterProgression p)
        {
            if (p == null || !p.CanBreakthrough) return BreakthroughOutcome.NotReady;
            if (Random.value > p.SuccessChance)
            {
                p.HandleFail(false);
                return BreakthroughOutcome.Failed;
            }
            if (p.IsMajorBreakthrough)
            {
                p.tribulationActive = true;
                // Tâm Ma (nếu xuất hiện) rồi mới tới Thiên Kiếp
                TamMaSystem.Instance.Begin(p, okTamMa =>
                {
                    if (!okTamMa) { p.tribulationActive = false; p.HandleFail(true); return; }
                    ThienKiepSystem.Instance.Begin(p, ok =>
                    {
                        p.tribulationActive = false;
                        if (ok) p.Advance(); else p.HandleFail(true);
                    });
                });
                return BreakthroughOutcome.TribulationStarted;
            }
            p.Advance();
            return BreakthroughOutcome.Success;
        }
    }
}
