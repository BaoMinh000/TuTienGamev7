using System;
using System.Collections.Generic;

namespace TuTien
{
    /// <summary>Một chỉ số có giá trị gốc và danh sách modifier (Flat, PercentAdd, PercentMult).</summary>
    public class CharacterStat
    {
        float baseValue;
        float cached;
        bool dirty = true;
        readonly List<StatModifier> mods = new List<StatModifier>();
        public event Action Changed;

        public CharacterStat(float b) { baseValue = b; }

        public float BaseValue
        {
            get { return baseValue; }
            set { baseValue = value; dirty = true; if (Changed != null) Changed(); }
        }

        public float Value
        {
            get { if (dirty) { cached = Calc(); dirty = false; } return cached; }
        }

        public void AddModifier(StatModifier m)
        {
            mods.Add(m);
            mods.Sort((a, b) => a.Order.CompareTo(b.Order));
            dirty = true; if (Changed != null) Changed();
        }

        public bool RemoveModifier(StatModifier m)
        {
            if (mods.Remove(m)) { dirty = true; if (Changed != null) Changed(); return true; }
            return false;
        }

        public bool RemoveAllModifiersFromSource(object source)
        {
            bool removed = false;
            for (int i = mods.Count - 1; i >= 0; i--)
                if (mods[i].Source == source) { mods.RemoveAt(i); removed = true; }
            if (removed) { dirty = true; if (Changed != null) Changed(); }
            return removed;
        }

        /// <summary>Phần đóng góp của từng nguồn (cộng lại bằng Value - BaseValue). Cùng thứ tự tính với Calc.</summary>
        public void Breakdown(Action<object, float> add)
        {
            float final = baseValue;
            int i = 0;
            while (i < mods.Count)
            {
                var m = mods[i];
                if (m.Type == ModifierType.Flat) { add(m.Source, m.Value); final += m.Value; i++; }
                else if (m.Type == ModifierType.PercentAdd)
                {
                    float start = final, sum = 0f;
                    for (; i < mods.Count && mods[i].Type == ModifierType.PercentAdd; i++) { add(mods[i].Source, start * mods[i].Value); sum += mods[i].Value; }
                    final = start * (1f + sum);
                }
                else { add(m.Source, final * m.Value); final *= 1f + m.Value; i++; }
            }
        }

        float Calc()
        {
            float final = baseValue;
            float sumAdd = 0f;
            for (int i = 0; i < mods.Count; i++)
            {
                var m = mods[i];
                if (m.Type == ModifierType.Flat) final += m.Value;
                else if (m.Type == ModifierType.PercentAdd)
                {
                    sumAdd += m.Value;
                    if (i + 1 >= mods.Count || mods[i + 1].Type != ModifierType.PercentAdd) { final *= 1f + sumAdd; sumAdd = 0f; }
                }
                else final *= 1f + m.Value;
            }
            return (float)Math.Round(final, 4);
        }
    }
}
