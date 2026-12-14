using System;
using System.Collections.Generic;

namespace TuTien
{
    /// <summary>Kênh sự kiện toàn cục: các hệ thống giao tiếp qua đây để không phụ thuộc chéo.</summary>
    public static class EventBus
    {
        public static event Action<CharacterCombat, CharacterCombat> OnKilled;            // nạn nhân, kẻ giết
        public static event Action<CharacterCombat, CharacterCombat, float> OnDamaged;     // nạn nhân, kẻ đánh, sát thương
        public static event Action<CharacterProgression> OnBreakthrough;
        public static event Action<CharacterProgression> OnBreakthroughFailed;
        public static event Action<ItemData, int> OnItemAdded;
        public static event Action<string> OnLog;
        public static event Action OnNewDay;
        public static event Action OnPlayerDied;
        public static event Action OnBiCanhCleared;

        public static readonly List<string> LogLines = new List<string>();

        public static void RaiseKilled(CharacterCombat victim, CharacterCombat killer) { if (OnKilled != null) OnKilled(victim, killer); }
        public static void RaiseDamaged(CharacterCombat v, CharacterCombat a, float d) { if (OnDamaged != null) OnDamaged(v, a, d); }
        public static void RaiseBreakthrough(CharacterProgression p) { if (OnBreakthrough != null) OnBreakthrough(p); }
        public static void RaiseBreakthroughFailed(CharacterProgression p) { if (OnBreakthroughFailed != null) OnBreakthroughFailed(p); }
        public static void RaiseItemAdded(ItemData i, int n) { if (OnItemAdded != null) OnItemAdded(i, n); }
        public static void RaiseNewDay() { if (OnNewDay != null) OnNewDay(); }
        public static void RaiseBiCanhCleared() { if (OnBiCanhCleared != null) OnBiCanhCleared(); }
        public static void RaisePlayerDied() { if (OnPlayerDied != null) OnPlayerDied(); }

        public static void Log(string msg)
        {
            LogLines.Add(msg);
            if (LogLines.Count > 40) LogLines.RemoveAt(0);
            if (OnLog != null) OnLog(msg);
        }

        public static void ClearAll()
        {
            OnKilled = null; OnDamaged = null; OnBreakthrough = null; OnBreakthroughFailed = null;
            OnItemAdded = null; OnLog = null; OnNewDay = null; OnPlayerDied = null; OnBiCanhCleared = null;
            LogLines.Clear();
        }
    }
}
