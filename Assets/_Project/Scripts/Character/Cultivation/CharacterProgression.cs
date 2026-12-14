using System;
using UnityEngine;

namespace TuTien
{
    /// <summary>Quản lý EXP, cảnh giới, đột phá.</summary>
    public class CharacterProgression : MonoBehaviour
    {
        public CanhGioiData[] chain;
        public int tierIndex;
        public double exp;
        public double lifetimeExp;
        public bool isCultivating;
        public float zoneMultiplier = 1f;
        public float expBonusPercent;
        public float pity;
        public float danDuocBonus;
        public float tamMaTimer;
        public float baseExpPerSecond = 3f;
        public float tamMaDuration = 60f;
        public float expLossOnFail = 0.4f;
        public float speedCheat = 1f;
        public float danDoc;
        public float congPhapExpBonus;
        public bool tribulationActive;

        CharacterStats stats;
        HealthSystem health;
        public CharacterLinhCan LinhCan { get; private set; }
        public event Action OnChanged;

        void Awake()
        {
            stats = GetComponent<CharacterStats>();
            health = GetComponent<HealthSystem>();
            LinhCan = GetComponent<CharacterLinhCan>();
        }

        public void Init(CanhGioiData[] c, int tier)
        {
            if (stats == null) Awake();
            chain = c;
            tierIndex = Mathf.Clamp(tier, 0, c.Length - 1);
            exp = 0;
            ApplyRealm();
        }

        public CanhGioiData Current { get { return chain != null && chain.Length > 0 ? chain[Mathf.Clamp(tierIndex, 0, chain.Length - 1)] : null; } }
        public CanhGioiData Next { get { return chain != null && tierIndex + 1 < chain.Length ? chain[tierIndex + 1] : null; } }

        public double ExpRequired
        {
            get
            {
                if (Current == null) return 0;
                bool fast = LinhCan != null && LinhCan.data != null && LinhCan.data.coDotPhaNhanh;
                return Current.expYeuCau * (fast ? 0.8 : 1.0);
            }
        }

        public bool IsFull { get { return exp >= ExpRequired - 0.0001; } }
        public bool CanBreakthrough { get { return Next != null && IsFull && !tribulationActive; } }
        public bool IsAtPeak { get { return Next == null && IsFull && !tribulationActive; } }
        public bool IsMajorBreakthrough { get { return Next != null && Next.daiCanhGioi != Current.daiCanhGioi; } }
        public float SuccessChance { get { return CultivationSystem.SuccessChance(this); } }
        public float ExpPerSecond { get { return CultivationSystem.ExpPerSecond(this); } }

        void Update()
        {
            if (tamMaTimer > 0f) tamMaTimer -= Time.deltaTime;
            if (danDoc > 0f) danDoc = Mathf.Max(0f, danDoc - 0.08f * Time.deltaTime);
            if (isCultivating && !tribulationActive && Next != null && !IsFull)
                AddExp(ExpPerSecond * Time.deltaTime);
        }

        public void AddExp(double amount)
        {
            if (Next == null || amount <= 0) return;
            double gain = Math.Min(amount, ExpRequired - exp);
            if (gain <= 0) return;
            exp += gain; lifetimeExp += gain;
            if (OnChanged != null) OnChanged();
        }

        public void AddDanDoc(float v)
        {
            if (v > 0f && danDoc + v >= 95f)
            {
                var h = GetComponent<HealthSystem>();
                if (h != null) h.TakeDamage(h.MaxHP * 0.2f);
                EventBus.Log("<color=#ff8866>Đan độc công tâm! Thể lực tổn hại.</color>");
            }
            danDoc = Mathf.Clamp(danDoc + v, 0f, 100f);
            if (v > 0f && danDoc >= 70f) EventBus.Log("<color=#ffb060>Đan độc tích lũy cao (" + Mathf.RoundToInt(danDoc) + "), hãy dùng Giải Độc Đan.</color>");
        }

        public BreakthroughOutcome AttemptBreakthrough() { return BreakthroughSystem.Attempt(this); }

        public void Advance()
        {
            tierIndex = Mathf.Min(tierIndex + 1, chain.Length - 1);
            exp = 0; pity = 0f; danDuocBonus = 0f;
            ApplyRealm();
            if (health != null) health.FillAll();
            EventBus.RaiseBreakthrough(this);
            EventBus.Log(string.Format("<b>{0}</b> đột phá thành công: {1}!", NameOf(), Current.TenDayDu));
            if (OnChanged != null) OnChanged();
        }

        public void HandleFail(bool tribulation)
        {
            pity += CultivationSystem.PityPerFail;
            danDuocBonus = 0f;
            double loss = tribulation ? 0.6 : expLossOnFail;
            exp *= (1.0 - loss);
            tamMaTimer = tamMaDuration;
            EventBus.RaiseBreakthroughFailed(this);
            EventBus.Log(string.Format("{0} đột phá thất bại{1}, nhiễm Tâm Ma nhẹ.", NameOf(), tribulation ? " (thiên kiếp)" : ""));
            if (OnChanged != null) OnChanged();
        }

        /// <summary>Dùng cho Luân hồi: chuyển tổng EXP thành cảnh giới trong cùng đại cảnh giới đầu tiên.</summary>
        public void SetFromTotalExp(double total)
        {
            tierIndex = 0;
            exp = 0;
            while (tierIndex + 1 < chain.Length && chain[tierIndex + 1].daiCanhGioi == chain[0].daiCanhGioi && total >= chain[tierIndex].expYeuCau)
            {
                total -= chain[tierIndex].expYeuCau;
                tierIndex++;
            }
            exp = Math.Min(total, chain[tierIndex].expYeuCau * 0.99);
            ApplyRealm();
            if (health != null) health.FillAll();
        }

        public void ApplyRealm()
        {
            if (stats == null) Awake();
            stats.RemoveAllFromSource(this);
            var c = Current;
            if (c == null) return;
            stats.SetBase(StatType.MaxLinhLuc, c.linhLucToiDa);
            stats.SetBase(StatType.HoiLinhLuc, c.hoiLinhLuc);
            stats.AddModifier(StatType.MaxHP, new StatModifier(c.bonusHP, ModifierType.Flat, this));
            stats.AddModifier(StatType.Cong, new StatModifier(c.bonusCong, ModifierType.Flat, this));
            if (health != null) health.RefreshMax();
            if (OnChanged != null) OnChanged();
        }

        string NameOf()
        {
            var cb = GetComponent<CharacterCombat>();
            return cb != null ? cb.displayName : name;
        }
    }
}
