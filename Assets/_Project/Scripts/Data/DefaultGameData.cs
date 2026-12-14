using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>Toàn bộ dữ liệu mặc định (bảng số liệu trong tài liệu thiết kế). Editor có thể lưu thành asset.</summary>
    public static class DefaultGameData
    {
        static T Make<T>(string name) where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            o.name = name;
            return o;
        }

        public static GameDatabase CreateDatabase()
        {
            var db = ScriptableObject.CreateInstance<GameDatabase>();
            db.name = "GameDatabase";
            db.canhGioi = BuildCanhGioi();
            db.linhCan = BuildLinhCan();
            db.skills = BuildSkills();
            db.items = BuildItems();
            db.linhThu = BuildLinhThu();
            db.factions = BuildFactions();
            db.regions = BuildRegions();
            db.congPhap = BuildCongPhap();
            return db;
        }

        // ---------------- Cảnh giới ----------------
        static CanhGioiData CG(string id, DaiCanhGioi dai, int order, string danh, long exp, float rate,
            float hp, float cong, float ll, float hoi, float kiepDmg, int kiepDot, int thoNguyen)
        {
            var c = Make<CanhGioiData>(id);
            c.id = id; c.daiCanhGioi = dai; c.thuTu = order; c.danhHieu = danh; c.expYeuCau = exp; c.tiLeDotPha = rate;
            c.bonusHP = hp; c.bonusCong = cong; c.linhLucToiDa = ll; c.hoiLinhLuc = hoi;
            c.thienKiepDamage = kiepDmg; c.thienKiepSoDot = kiepDot; c.thoNguyen = thoNguyen;
            return c;
        }

        static CanhGioiData[] BuildCanhGioi()
        {
            var l = new List<CanhGioiData>();
            // Luyện Khí (số liệu gốc)
            long[] exp = { 100, 200, 350, 550, 800, 1100, 1500, 2000, 2600, 3500 };
            float[] rate = { 1.0f, 0.95f, 0.90f, 0.85f, 0.80f, 0.75f, 0.70f, 0.65f, 0.60f, 0.50f };
            float[] hp = { 20, 45, 75, 115, 165, 225, 300, 400, 550, 750 };
            float[] cong = { 5, 12, 20, 30, 45, 65, 90, 120, 160, 210 };
            float[] ll = { 100, 150, 220, 300, 400, 550, 750, 1000, 1300, 1700 };
            float[] hoi = { 1, 1.5f, 2, 3, 4, 5.5f, 7, 10, 13, 17 };
            for (int i = 0; i < 10; i++)
                l.Add(CG("LuyenKhi_T" + (i + 1), DaiCanhGioi.LuyenKhi, i, "Tầng " + (i + 1), exp[i], rate[i], hp[i], cong[i], ll[i], hoi[i], 20, 3, 120));
            // Trúc Cơ (số liệu gốc, Trung kỳ chỉnh 0.35)
            l.Add(CG("TrucCo_So", DaiCanhGioi.TrucCo, 10, "Sơ Kỳ", 10000, 0.40f, 2000, 500, 5000, 50, 150, 5, 250));
            l.Add(CG("TrucCo_Trung", DaiCanhGioi.TrucCo, 11, "Trung Kỳ", 25000, 0.35f, 4500, 1200, 12000, 120, 150, 5, 250));
            l.Add(CG("TrucCo_Hau", DaiCanhGioi.TrucCo, 12, "Hậu Kỳ", 60000, 0.30f, 10000, 2800, 30000, 300, 150, 5, 250));
            // Kim Đan, Nguyên Anh (đề xuất mới, cần cân bằng lại khi test)
            l.Add(CG("KimDan_So", DaiCanhGioi.KimDan, 13, "Sơ Kỳ", 150000, 0.30f, 25000, 7000, 80000, 700, 500, 7, 500));
            l.Add(CG("KimDan_Trung", DaiCanhGioi.KimDan, 14, "Trung Kỳ", 350000, 0.28f, 50000, 14000, 180000, 1500, 500, 7, 500));
            l.Add(CG("KimDan_Hau", DaiCanhGioi.KimDan, 15, "Hậu Kỳ", 800000, 0.25f, 100000, 30000, 400000, 3200, 500, 7, 500));
            l.Add(CG("NguyenAnh_So", DaiCanhGioi.NguyenAnh, 16, "Sơ Kỳ", 2000000, 0.20f, 200000, 60000, 900000, 7000, 2000, 9, 1000));
            l.Add(CG("NguyenAnh_Trung", DaiCanhGioi.NguyenAnh, 17, "Trung Kỳ", 5000000, 0.18f, 400000, 120000, 2000000, 15000, 2000, 9, 1000));
            l.Add(CG("NguyenAnh_Hau", DaiCanhGioi.NguyenAnh, 18, "Hậu Kỳ", 12000000, 0.15f, 800000, 250000, 5000000, 32000, 2000, 9, 1000));
            // Hóa Thần (đề xuất mới). Hậu kỳ đỉnh: Phi Thăng, kiếp nạn lớn nhất.
            l.Add(CG("HoaThan_So", DaiCanhGioi.HoaThan, 19, "Sơ Kỳ", 30000000, 0.12f, 1600000, 550000, 12000000, 70000, 6000, 12, 2000));
            l.Add(CG("HoaThan_Trung", DaiCanhGioi.HoaThan, 20, "Trung Kỳ", 70000000, 0.10f, 3200000, 1100000, 28000000, 150000, 6000, 12, 2000));
            l.Add(CG("HoaThan_Hau", DaiCanhGioi.HoaThan, 21, "Hậu Kỳ", 160000000, 0.08f, 6500000, 2400000, 70000000, 330000, 6000, 12, 2000));
            return l.ToArray();
        }

        // ---------------- Linh căn ----------------
        static LinhCanData LC(string id, string ten, NguHanh type, DoHiem rar, float toc, float dotPha, float cong, float thu, float hp,
            float critR, float critD, float tile, Color mau, bool autoRegen = false, float khangKiep = 0f, bool dotPhaNhanh = false, string mota = "")
        {
            var d = Make<LinhCanData>(id);
            d.id = id; d.tenLinhCan = ten; d.type = type; d.rarity = rar; d.tocDoTuLuyenMultiplier = toc; d.bonusTiLeDotPha = dotPha;
            d.bonusCong = cong; d.bonusThu = thu; d.bonusHP = hp; d.bonusCritRate = critR; d.bonusCritDamage = critD;
            d.tiLeXuatHien = tile; d.mau = mau; d.coHoiPhucTuDong = autoRegen; d.khangThienKiep = khangKiep;
            d.coDotPhaNhanh = dotPhaNhanh; d.moTa = mota;
            return d;
        }

        static LinhCanData[] BuildLinhCan()
        {
            return new[]
            {
                LC("tap", "Tạp Linh Căn", NguHanh.None, DoHiem.Common, 0.6f, -0.10f, 2, 2, 5, 0, 0, 0.50f, new Color(0.7f, 0.7f, 0.7f), mota: "Nhiều hành lẫn lộn, tu luyện chậm."),
                LC("moc", "Mộc Linh Căn", NguHanh.Moc, DoHiem.Uncommon, 1.0f, 0.07f, 6, 10, 30, 0, 0, 0.125f, new Color(0.3f, 0.8f, 0.3f), autoRegen: true, mota: "Sinh cơ dồi dào, tự hồi phục."),
                LC("tho", "Thổ Linh Căn", NguHanh.Tho, DoHiem.Uncommon, 0.9f, 0.05f, 5, 20, 50, 0, 0, 0.125f, new Color(0.7f, 0.55f, 0.25f), mota: "Phòng thủ vững chắc."),
                LC("kim", "Kim Linh Căn", NguHanh.Kim, DoHiem.Rare, 1.15f, 0.10f, 12, 5, 15, 0.15f, 0.25f, 0.05f, new Color(0.95f, 0.85f, 0.3f), mota: "Sắc bén, tỷ lệ chí mạng cao."),
                LC("thuy", "Thủy Linh Căn", NguHanh.Thuy, DoHiem.Rare, 1.1f, 0.08f, 8, 8, 20, 0.05f, 0.1f, 0.05f, new Color(0.3f, 0.6f, 1f), autoRegen: true, mota: "Linh hoạt, hồi phục tự động."),
                LC("hoa", "Hỏa Linh Căn", NguHanh.Hoa, DoHiem.Rare, 1.2f, 0.10f, 15, 2, 10, 0.10f, 0.20f, 0.05f, new Color(1f, 0.4f, 0.2f), khangKiep: 0.05f, mota: "Công kích mạnh, kháng thiên kiếp nhẹ."),
                LC("loi", "Lôi Linh Căn (Dị)", NguHanh.Loi, DoHiem.Epic, 1.4f, 0.15f, 18, 8, 40, 0.12f, 0.30f, 0.03f, new Color(0.7f, 0.5f, 1f), khangKiep: 0.15f, mota: "Dị linh căn, thân cận thiên kiếp."),
                LC("bang", "Băng Linh Căn (Dị)", NguHanh.Bang, DoHiem.Epic, 1.35f, 0.14f, 14, 12, 50, 0.08f, 0.20f, 0.025f, new Color(0.6f, 0.9f, 1f), autoRegen: true, khangKiep: 0.10f, mota: "Dị linh căn của Thủy, đóng băng kẻ địch."),
                LC("phong", "Phong Linh Căn (Dị)", NguHanh.Phong, DoHiem.Epic, 1.3f, 0.12f, 16, 6, 30, 0.14f, 0.30f, 0.025f, new Color(0.7f, 1f, 0.8f), mota: "Dị linh căn của Mộc, nhanh và sắc bén."),
                LC("thien", "Thiên Linh Căn", NguHanh.Thien, DoHiem.Legendary, 2.0f, 0.30f, 25, 20, 100, 0.20f, 0.50f, 0.02f, new Color(1f, 1f, 1f), autoRegen: true, khangKiep: 0.30f, dotPhaNhanh: true, mota: "Vạn người có một. Đột phá nhanh."),
            };
        }

        // ---------------- Skill ----------------
        static SkillData SK(string id, string ten, NguHanh e, float heSo, float ll, float cd, float range, bool aoe, float radius, Color c)
        {
            var s = Make<SkillData>(id);
            s.id = id; s.tenSkill = ten; s.element = e; s.heSo = heSo; s.linhLucTieuHao = ll; s.hoiChieu = cd;
            s.tamXa = range; s.aoe = aoe; s.banKinh = radius; s.mau = c;
            return s;
        }

        static SkillData[] BuildSkills()
        {
            return new[]
            {
                SK("co_ban", "Quyền Cơ Bản", NguHanh.None, 1.0f, 0, 0.8f, 2.6f, false, 0, Color.white),
                SK("kim_phong_tram", "Kim Phong Trảm", NguHanh.Kim, 1.6f, 20, 3f, 3.5f, false, 0, new Color(1f, 0.9f, 0.4f)),
                SK("moc_thich", "Mộc Thích Thuật", NguHanh.Moc, 1.3f, 15, 2f, 7f, false, 0, new Color(0.4f, 0.9f, 0.3f)),
                SK("thuy_long_ba", "Thủy Long Ba", NguHanh.Thuy, 1.2f, 25, 5f, 7f, true, 4f, new Color(0.3f, 0.6f, 1f)),
                SK("hoa_cau", "Hỏa Cầu Thuật", NguHanh.Hoa, 1.8f, 30, 4f, 9f, false, 0, new Color(1f, 0.45f, 0.2f)),
                SK("tho_thuan_pha", "Thổ Thuẫn Phá", NguHanh.Tho, 1.4f, 20, 3f, 4f, false, 0, new Color(0.7f, 0.55f, 0.25f)),
                SK("loi_kich", "Lôi Kích", NguHanh.Loi, 2.2f, 40, 6f, 9f, false, 0, new Color(0.75f, 0.6f, 1f)),
                SK("bang_tru", "Băng Trụ Thuật", NguHanh.Bang, 1.7f, 28, 4f, 8f, false, 0, new Color(0.7f, 0.95f, 1f)),
                SK("phong_nhan", "Phong Nhận", NguHanh.Phong, 1.5f, 18, 2.5f, 7f, false, 0, new Color(0.75f, 1f, 0.85f)),
                SK("thien_dia_chan", "Thiên Địa Chấn", NguHanh.Thien, 2.0f, 45, 6f, 8f, true, 5f, Color.white),
                SK("tap_khi_pha", "Tạp Khí Phá", NguHanh.None, 1.3f, 15, 2.5f, 5f, false, 0, new Color(0.8f, 0.8f, 0.8f)),
            };
        }

        // ---------------- Item ----------------
        static ItemData IT(string id, string ten, ItemType type, DoHiem r, EquipSlot slot, string mota, long gia, Color c, params StatBonus[] b)
        {
            var i = Make<ItemData>(id);
            i.id = id; i.tenItem = ten; i.type = type; i.doHiem = r; i.slot = slot; i.moTa = mota; i.giaBan = gia; i.mau = c;
            i.bonuses = new List<StatBonus>(b);
            if (slot != EquipSlot.None) i.maxStack = 1;
            return i;
        }

        static ItemData[] BuildItems()
        {
            var list = new List<ItemData>();
            list.Add(IT("kiem_sat", "Kiếm Sắt", ItemType.Weapon, DoHiem.Common, EquipSlot.VuKhi, "Thanh kiếm sắt cho tu sĩ nhập môn.", 80, Color.gray, new StatBonus(StatType.Cong, 8)));
            list.Add(IT("kiem_linh", "Linh Kiếm", ItemType.Weapon, DoHiem.Uncommon, EquipSlot.VuKhi, "Kiếm đúc từ linh thiết.", 400, new Color(0.4f, 0.8f, 1f), new StatBonus(StatType.Cong, 25), new StatBonus(StatType.CritRate, 0.03f)));
            list.Add(IT("mu_vai", "Mũ Vải", ItemType.Head, DoHiem.Common, EquipSlot.Dau, "Mũ vải thô.", 30, Color.gray, new StatBonus(StatType.Thu, 2)));
            list.Add(IT("ao_vai", "Áo Vải", ItemType.Body, DoHiem.Common, EquipSlot.Ao, "Áo vải thô.", 40, Color.gray, new StatBonus(StatType.Thu, 4), new StatBonus(StatType.MaxHP, 20)));
            list.Add(IT("quan_vai", "Quần Vải", ItemType.Legs, DoHiem.Common, EquipSlot.Quan, "Quần vải thô.", 30, Color.gray, new StatBonus(StatType.Thu, 3)));
            list.Add(IT("giay_co", "Giày Cỏ", ItemType.Boots, DoHiem.Common, EquipSlot.Giay, "Giày cỏ nhẹ.", 30, Color.gray, new StatBonus(StatType.Toc, 1), new StatBonus(StatType.NeTranh, 0.02f)));
            list.Add(IT("nhan_linh", "Linh Nhẫn", ItemType.Ring, DoHiem.Uncommon, EquipSlot.Nhan1, "Nhẫn chứa linh khí.", 300, new Color(0.5f, 1f, 0.7f), new StatBonus(StatType.MaxLinhLuc, 80)));
            list.Add(IT("ngoc_may_man", "Ngọc May Mắn", ItemType.Gem, DoHiem.Rare, EquipSlot.Ngoc, "Ngọc tăng vận may.", 600, new Color(1f, 0.8f, 0.9f), new StatBonus(StatType.MayMan, 10)));
            var hoiHuyet = IT("hoi_huyet_dan", "Hồi Huyết Đan", ItemType.Pill, DoHiem.Common, EquipSlot.None, "Hồi 150 sinh lực.", 40, new Color(1f, 0.4f, 0.4f)); hoiHuyet.hoiHP = 150; hoiHuyet.danDoc = 3; list.Add(hoiHuyet);
            var tuKhi = IT("tu_khi_dan", "Tụ Khí Đan", ItemType.Pill, DoHiem.Uncommon, EquipSlot.None, "Tăng 200 tu vi.", 120, new Color(0.5f, 0.8f, 1f)); tuKhi.expThuong = 200; tuKhi.danDoc = 8; list.Add(tuKhi);
            var trucCo = IT("truc_co_dan", "Trúc Cơ Đan", ItemType.Pill, DoHiem.Rare, EquipSlot.None, "Tăng 20% tỷ lệ đột phá lần tới.", 800, new Color(1f, 0.9f, 0.4f)); trucCo.bonusDotPha = 0.2f; trucCo.danDoc = 15; list.Add(trucCo);
            list.Add(IT("yeu_dan", "Yêu Đan", ItemType.Material, DoHiem.Uncommon, EquipSlot.None, "Nội đan của yêu thú.", 25, new Color(1f, 0.7f, 0.3f)));
            list.Add(IT("linh_thao", "Linh Thảo", ItemType.Material, DoHiem.Common, EquipSlot.None, "Thảo dược chứa linh khí.", 10, new Color(0.4f, 1f, 0.5f)));
            var giaiDoc = IT("giai_doc_dan", "Giải Độc Đan", ItemType.Pill, DoHiem.Uncommon, EquipSlot.None, "Giảm 40 đan độc.", 90, new Color(0.6f, 1f, 0.6f)); giaiDoc.giaiDoc = 40; list.Add(giaiDoc);
            list.Add(IT("ngoc_hoa", "Hỏa Linh Ngọc", ItemType.Gem, DoHiem.Uncommon, EquipSlot.None, "Khảm vào trang bị: +6 Công.", 150, new Color(1f, 0.4f, 0.2f), new StatBonus(StatType.Cong, 6)));
            list.Add(IT("ngoc_tho", "Thổ Linh Ngọc", ItemType.Gem, DoHiem.Uncommon, EquipSlot.None, "Khảm vào trang bị: +6 Thủ.", 150, new Color(0.7f, 0.55f, 0.25f), new StatBonus(StatType.Thu, 6)));
            list.Add(IT("ngoc_moc", "Mộc Linh Ngọc", ItemType.Gem, DoHiem.Uncommon, EquipSlot.None, "Khảm vào trang bị: +40 HP.", 150, new Color(0.3f, 0.8f, 0.3f), new StatBonus(StatType.MaxHP, 40)));
            list.Add(IT("ngoc_thuy", "Thủy Linh Ngọc", ItemType.Gem, DoHiem.Uncommon, EquipSlot.None, "Khảm vào trang bị: +60 Linh lực.", 150, new Color(0.3f, 0.6f, 1f), new StatBonus(StatType.MaxLinhLuc, 60)));
            list.Add(IT("ngoc_kim", "Kim Linh Ngọc", ItemType.Gem, DoHiem.Rare, EquipSlot.None, "Khảm vào trang bị: +3% Bạo kích.", 320, new Color(0.95f, 0.85f, 0.3f), new StatBonus(StatType.CritRate, 0.03f)));
            var bt1 = IT("bi_tich_thien_dia", "Bí Tịch: Thiên Địa Quyết", ItemType.Misc, DoHiem.Legendary, EquipSlot.None, "Học công pháp Thiên Địa Quyết.", 5000, new Color(1f, 0.9f, 0.5f)); bt1.congPhapId = "thien_dia_quyet"; bt1.maxStack = 1; list.Add(bt1);
            var bt2 = IT("bi_tich_loi_de", "Bí Tịch: Lôi Đế Quyết", ItemType.Misc, DoHiem.Epic, EquipSlot.None, "Học công pháp Lôi Đế Quyết.", 2500, new Color(0.75f, 0.6f, 1f)); bt2.congPhapId = "loi_de_quyet"; bt2.maxStack = 1; list.Add(bt2);
            return list.ToArray();
        }

        // ---------------- Công pháp ----------------
        static CongPhapData CP(string id, string ten, DoHiem rar, NguHanh e, float expBonus, string skillId, int minTier, long gia, string factionId, string mota, params StatBonus[] b)
        {
            var c = Make<CongPhapData>(id);
            c.id = id; c.tenCongPhap = ten; c.phamCap = rar; c.element = e; c.expBonus = expBonus; c.skillId = skillId;
            c.minTier = minTier; c.giaHoc = gia; c.factionId = factionId; c.moTa = mota; c.bonuses = new List<StatBonus>(b);
            return c;
        }

        static CongPhapData[] BuildCongPhap()
        {
            return new[]
            {
                CP("tho_nap_quyet", "Thổ Nạp Quyết", DoHiem.Common, NguHanh.None, 0.10f, "", 0, 0, "", "Công pháp nhập môn, ai cũng học được."),
                CP("bang_tam_quyet", "Băng Tâm Quyết", DoHiem.Rare, NguHanh.Thuy, 0.25f, "thuy_long_ba", 3, 800, "tuyet_son", "Trấn phái Tuyết Sơn Phái. Tâm tĩnh như băng.", new StatBonus(StatType.Thu, 10)),
                CP("hop_hoan_cong", "Hợp Hoan Công", DoHiem.Rare, NguHanh.Hoa, 0.25f, "hoa_cau", 3, 800, "hop_hoan", "Trấn phái Hợp Hoan Tông. Hỏa khí dồi dào.", new StatBonus(StatType.MaxHP, 60)),
                CP("thanh_moc_cong", "Thanh Mộc Trường Sinh Công", DoHiem.Rare, NguHanh.Moc, 0.25f, "moc_thich", 3, 800, "than_tien", "Trấn phái Thần Tiên Đạo. Sinh cơ bất tận.", new StatBonus(StatType.MaxHP, 100)),
                CP("ma_la_thien_cong", "Ma La Thiên Công", DoHiem.Rare, NguHanh.Kim, 0.30f, "kim_phong_tram", 3, 900, "ma_la", "Trấn phái Ma La Giáo. Sát khí nặng nề.", new StatBonus(StatType.Cong, 12), new StatBonus(StatType.CritDamage, 0.1f)),
                CP("loi_de_quyet", "Lôi Đế Quyết", DoHiem.Epic, NguHanh.Loi, 0.40f, "loi_kich", 8, 3000, "", "Công pháp dẫn lôi. Tìm trong Bí Cảnh.", new StatBonus(StatType.KhangThienKiep, 0.1f), new StatBonus(StatType.Cong, 30)),
                CP("thien_dia_quyet", "Thiên Địa Quyết", DoHiem.Legendary, NguHanh.Thien, 0.60f, "thien_dia_chan", 10, 10000, "", "Công pháp thượng cổ. Chỉ thấy trong Bí Cảnh.", new StatBonus(StatType.MaxHP, 500), new StatBonus(StatType.KhangThienKiep, 0.15f)),
            };
        }

        // ---------------- Linh thú ----------------
        static LinhThuData LT(string id, string ten, PhamCap cap, LinhThuRole role, NguHanh e, float walk, float run, float rot, float jump, int ngo, float hp, Color c, Vector3 size, PrimitiveType shape)
        {
            var t = Make<LinhThuData>(id);
            t.id = id; t.tenLinhThu = ten; t.phamCap = cap; t.vaiTro = role; t.element = e; t.tocDoDi = walk; t.tocDoChay = run;
            t.tocDoXoay = rot; t.doCaoNhay = jump; t.ngoTinh = ngo; t.hp = hp; t.mau = c; t.kichThuoc = size; t.hinhDang = shape;
            return t;
        }

        static LinhThuData[] BuildLinhThu()
        {
            return new[]
            {
                LT("Chicken_001", "Kim Hỏa Linh Kê", PhamCap.PhamThu, LinhThuRole.HoTro, NguHanh.Hoa, 1.5f, 4f, 220, 2f, 1, 50, new Color(1f, 0.6f, 0.2f), new Vector3(0.5f, 0.5f, 0.5f), PrimitiveType.Sphere),
                LT("Deer_001", "Thất Tinh Thụy Lộc", PhamCap.LinhThu, LinhThuRole.ThuCuoi, NguHanh.Moc, 3f, 8f, 140, 5f, 4, 150, new Color(0.8f, 0.6f, 0.4f), new Vector3(0.8f, 0.9f, 1.4f), PrimitiveType.Capsule),
                LT("Dog_001", "Hắc Nguyệt Linh Khuyển", PhamCap.PhamThu, LinhThuRole.ChienDau, NguHanh.Kim, 2.5f, 7f, 200, 6.5f, 2, 120, new Color(0.15f, 0.15f, 0.2f), new Vector3(0.6f, 0.6f, 0.9f), PrimitiveType.Capsule),
                LT("Horse_001", "Xích Tinh Linh Mã", PhamCap.LinhThu, LinhThuRole.ThuCuoi, NguHanh.Hoa, 4f, 12f, 130, 5f, 3, 250, new Color(0.7f, 0.2f, 0.1f), new Vector3(0.9f, 1.1f, 1.8f), PrimitiveType.Capsule),
                LT("Kitty_001", "U Minh Linh Miêu", PhamCap.LinhThu, LinhThuRole.ChienDau, NguHanh.Thuy, 2f, 9f, 250, 8f, 5, 100, new Color(0.4f, 0.2f, 0.6f), new Vector3(0.5f, 0.5f, 0.8f), PrimitiveType.Capsule),
                LT("Penguin_001", "Thiên Băng Linh Điểu", PhamCap.TienThu, LinhThuRole.PhongThu, NguHanh.Thuy, 1f, 3f, 90, 1f, 7, 400, new Color(0.7f, 0.9f, 1f), new Vector3(0.8f, 1f, 0.8f), PrimitiveType.Capsule),
            };
        }

        // ---------------- Môn phái ----------------
        static FactionData FA(string id, string ten, FactionAlignment al, NguHanh e, Color c, string congPhap, string home, params RelationEntry[] rel)
        {
            var f = Make<FactionData>(id);
            f.id = id; f.tenPhai = ten; f.alignment = al; f.nguHanhChuDao = e; f.mau = c; f.congPhapTranPhai = congPhap; f.homeRegionId = home;
            f.quanHeBanDau = new List<RelationEntry>(rel);
            return f;
        }

        static RelationEntry R(string id, int v) { return new RelationEntry { factionId = id, value = v }; }

        static FactionData[] BuildFactions()
        {
            return new[]
            {
                FA("tuyet_son", "Tuyết Sơn Phái", FactionAlignment.Chinh, NguHanh.Thuy, new Color(0.6f, 0.85f, 1f), "Băng Tâm Quyết", "bac_mang_hoang", R("hop_hoan", -60), R("than_tien", 50), R("ma_la", -30)),
                FA("hop_hoan", "Hợp Hoan Tông", FactionAlignment.Ta, NguHanh.Hoa, new Color(0.8f, 0.3f, 0.8f), "Hợp Hoan Công", "nam_cuong_dam_lay", R("tuyet_son", -60), R("ma_la", 30), R("than_tien", -20)),
                FA("than_tien", "Thần Tiên Đạo", FactionAlignment.Chinh, NguHanh.Moc, new Color(0.4f, 0.9f, 0.4f), "Thanh Mộc Trường Sinh Công", "dong_thuong_manh", R("tuyet_son", 50), R("ma_la", -60), R("hop_hoan", -20)),
                FA("ma_la", "Ma La Giáo", FactionAlignment.Ta, NguHanh.Kim, new Color(0.9f, 0.75f, 0.2f), "Ma La Thiên Công", "tay_thach_hoang_mac", R("than_tien", -60), R("hop_hoan", 30), R("tuyet_son", -30)),
            };
        }

        // ---------------- Vùng ----------------
        static RegionData RG(string id, string ten, string canh, float linhKhi, Vector3 center, float radius, int minT, int maxT, NguHanh e, string quai, Color c, int soQuai)
        {
            var r = Make<RegionData>(id);
            r.id = id; r.tenVung = ten; r.canhGioiDeNghi = canh; r.linhKhiMultiplier = linhKhi; r.center = center; r.radius = radius;
            r.minTier = minT; r.maxTier = maxT; r.monsterElement = e; r.monsterName = quai; r.mau = c; r.soLuongQuai = soQuai;
            return r;
        }

        static RegionData[] BuildRegions()
        {
            return new[]
            {
                RG("trung_chau", "Trung Chứng Thần Châu", "Luyện Khí", 1.0f, new Vector3(0, 0, 0), 35, 0, 3, NguHanh.None, "Dã Thú", new Color(0.45f, 0.7f, 0.4f), 8),
                RG("dong_thuong_manh", "Thương Mãnh Đại Lục", "Luyện Khí - Trúc Cơ", 1.4f, new Vector3(80, 0, 0), 35, 2, 7, NguHanh.Moc, "Mộc Yêu", new Color(0.2f, 0.6f, 0.3f), 9),
                RG("bac_mang_hoang", "Mang Hoang Bắc Địa", "Trúc Cơ - Kim Đan", 1.8f, new Vector3(0, 0, 80), 35, 8, 11, NguHanh.Thuy, "Băng Yêu", new Color(0.7f, 0.85f, 1f), 9),
                RG("tay_thach_hoang_mac", "Tây Thạch Hoang Mạc", "Kim Đan", 2.2f, new Vector3(-80, 0, 0), 35, 10, 13, NguHanh.Kim, "Sa Yêu", new Color(0.85f, 0.75f, 0.45f), 9),
                RG("nam_cuong_dam_lay", "Nam Cương Đầm Lầy", "Kim Đan - Nguyên Anh", 3.0f, new Vector3(0, 0, -80), 35, 13, 16, NguHanh.Hoa, "Độc Hỏa Yêu", new Color(0.6f, 0.35f, 0.5f), 9),
            };
        }
    }
}
