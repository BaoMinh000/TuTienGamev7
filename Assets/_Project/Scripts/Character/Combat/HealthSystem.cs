using System;
using UnityEngine;

namespace TuTien
{
    /// <summary>Quản lý Máu, Linh lực và tử vong.</summary>
    [RequireComponent(typeof(CharacterStats))]
    public class HealthSystem : MonoBehaviour
    {
        public float CurrentHP { get; private set; }
        public float CurrentLinhLuc { get; private set; }
        public bool IsDead { get; private set; }
        public bool autoRegen;
        public float hpRegenPercentPerSec = 0.01f;

        CharacterStats stats;
        public event Action<float> OnDamaged;
        public event Action OnDeath;
        public event Action OnChanged;

        public float MaxHP { get { return Mathf.Max(1f, stats.Value(StatType.MaxHP)); } }
        public float MaxLinhLuc { get { return Mathf.Max(1f, stats.Value(StatType.MaxLinhLuc)); } }

        void Awake() { stats = GetComponent<CharacterStats>(); }

        public void FillAll()
        {
            IsDead = false;
            CurrentHP = MaxHP;
            CurrentLinhLuc = MaxLinhLuc;
            Notify();
        }

        public void RefreshMax()
        {
            CurrentHP = Mathf.Min(CurrentHP, MaxHP);
            CurrentLinhLuc = Mathf.Min(CurrentLinhLuc, MaxLinhLuc);
            Notify();
        }

        public void SetValues(float hp, float ll)
        {
            CurrentHP = Mathf.Clamp(hp, 0, MaxHP);
            CurrentLinhLuc = Mathf.Clamp(ll, 0, MaxLinhLuc);
            IsDead = CurrentHP <= 0;
            Notify();
        }

        void Update()
        {
            if (IsDead) return;
            float dt = Time.deltaTime;
            if (CurrentLinhLuc < MaxLinhLuc) CurrentLinhLuc = Mathf.Min(MaxLinhLuc, CurrentLinhLuc + stats.Value(StatType.HoiLinhLuc) * dt);
            if (autoRegen && CurrentHP < MaxHP) CurrentHP = Mathf.Min(MaxHP, CurrentHP + MaxHP * hpRegenPercentPerSec * dt);
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0f) return;
            CurrentHP = Mathf.Max(0f, CurrentHP - amount);
            if (OnDamaged != null) OnDamaged(amount);
            Notify();
            if (CurrentHP <= 0f) { IsDead = true; if (OnDeath != null) OnDeath(); }
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
            Notify();
        }

        public bool UseLinhLuc(float amount)
        {
            if (CurrentLinhLuc < amount) return false;
            CurrentLinhLuc -= amount;
            return true;
        }

        public void Revive(float percent)
        {
            IsDead = false;
            CurrentHP = Mathf.Max(1f, MaxHP * percent);
            CurrentLinhLuc = MaxLinhLuc * 0.5f;
            Notify();
        }

        void Notify() { if (OnChanged != null) OnChanged(); }
    }
}
