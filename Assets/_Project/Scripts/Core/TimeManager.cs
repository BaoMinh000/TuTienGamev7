using UnityEngine;

namespace TuTien
{
    /// <summary>Thời gian trong game: 1 ngày game = secondsPerDay giây thật.</summary>
    public class TimeManager : Singleton<TimeManager>
    {
        public float secondsPerDay = 240f;
        public double totalSeconds;
        public float speedMultiplier = 1f;
        int lastDay;

        public int Day { get { return (int)(totalSeconds / secondsPerDay) + 1; } }
        public float Hour { get { return (float)((totalSeconds % secondsPerDay) / secondsPerDay * 24.0); } }

        void Update()
        {
            totalSeconds += Time.deltaTime * speedMultiplier;
            int d = Day;
            if (d != lastDay)
            {
                if (lastDay != 0) EventBus.RaiseNewDay();
                lastDay = d;
            }
        }

        public void SetTime(double seconds) { totalSeconds = seconds; lastDay = Day; }
    }
}
