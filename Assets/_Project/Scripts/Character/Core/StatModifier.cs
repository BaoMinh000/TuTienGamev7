namespace TuTien
{
    public class StatModifier
    {
        public readonly float Value;
        public readonly ModifierType Type;
        public readonly int Order;
        public readonly object Source;

        public StatModifier(float value, ModifierType type, object source = null)
        {
            Value = value; Type = type; Order = (int)type; Source = source;
        }
    }
}
