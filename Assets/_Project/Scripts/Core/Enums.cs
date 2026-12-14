namespace TuTien
{
    public enum NguHanh { None, Kim, Moc, Thuy, Hoa, Tho, Loi, Thien, Bang, Phong }
    public enum DaiCanhGioi { LuyenKhi, TrucCo, KimDan, NguyenAnh, HoaThan }
    public enum DoHiem { Common, Uncommon, Rare, Epic, Legendary }
    public enum ItemType { Weapon, Head, Body, Legs, Ring, Gem, Boots, Pill, Material, Treasure, Misc }
    public enum StatType { MaxHP, MaxLinhLuc, HoiLinhLuc, Cong, Thu, Toc, CritRate, CritDamage, MayMan, NeTranh, KhangThienKiep }
    public enum ModifierType { Flat = 100, PercentAdd = 200, PercentMult = 300 }
    public enum NPCState { Idle, Cultivate, Gather, Hunt, Fight, Flee, Travel, Socialize, Retreat, Breakthrough }
    public enum FactionAlignment { Chinh, Ta, TrungLap }
    public enum EquipSlot { None, Dau, Ao, Quan, VuKhi, Nhan1, Nhan2, Ngoc, Giay }
    public enum LinhThuRole { ThuCuoi, ChienDau, HoTro, PhongThu }
    public enum PhamCap { PhamThu, LinhThu, TienThu }
    public enum MemoryType { Attacked, Helped, Gift, Betrayal, WitnessedKill, KilledFriend, Trade, Talked }
    public enum BreakthroughOutcome { NotReady, Failed, Success, TribulationStarted }
    public enum BuildingType { LinhTuyen, DanPhong, KhoLuong, VoDuong }
    public enum Team { Player, Npc, Monster }
    public enum QuestType { KillMonsters, Collect, ReachTier, ClearBiCanh }
    /// <summary>Giá trị số được ghi vào file save: chỉ thêm ở cuối, không đổi thứ tự.</summary>
    public enum Gender { Nam, Nu, Khac }

    public static class GenderExtensions
    {
        public static string Label(this Gender g)
        {
            return g == Gender.Nu ? "Nữ" : g == Gender.Khac ? "Khác" : "Nam";
        }
    }
}
