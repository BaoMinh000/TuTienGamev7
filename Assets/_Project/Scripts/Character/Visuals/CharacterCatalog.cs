using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace TuTien
{
    [Serializable]
    public class CharacterEntry
    {
        [Tooltip("Mã duy nhất, được ghi vào file save. Đừng đổi sau khi đã phát hành.")]
        public string id;
        public string displayName;
        public Gender gender;
        [Tooltip("Prefab hoặc model (FBX). Nên là Humanoid để dùng được bộ animation có sẵn.")]
        public GameObject prefab;
        [TextArea] public string description;
        [Tooltip("Người chơi chọn được")] public bool playable = true;
        [Tooltip("Dùng làm ngoại hình NPC")] public bool npc;
        [Tooltip("Chiều cao mong muốn (mét). 0 = giữ nguyên kích thước prefab.")] public float targetHeight = 1.8f;
        [Tooltip("Xoay thêm nếu model quay sai hướng")] public float yawOffset;
        [Tooltip("Để trống = dùng Animator Controller tự dựng theo giới tính")] public RuntimeAnimatorController animatorOverride;
    }

    /// <summary>Danh mục ngoại hình. Thêm model mới chỉ cần thêm một dòng ở đây, không phải sửa code.</summary>
    [CreateAssetMenu(menuName = "TuTien/Danh mục nhân vật", fileName = "CharacterCatalog")]
    public class CharacterCatalog : ScriptableObject
    {
        public const string ResourceName = "CharacterCatalog";
        public List<CharacterEntry> entries = new List<CharacterEntry>();

        public static CharacterCatalog Active { get; private set; }

        /// <summary>Nạp từ Resources; nếu chưa có thì dựng tạm trong bộ nhớ từ danh sách prefab gán ở WorldBootstrap.</summary>
        public static CharacterCatalog LoadOrBuild(GameObject[] playerPrefabs, GameObject[] npcPrefabs)
        {
            var asset = Resources.Load<CharacterCatalog>(ResourceName);
            if (asset != null && asset.entries.Exists(e => e != null && e.prefab != null))
            {
                return Active = asset;
            }

            var c = CreateInstance<CharacterCatalog>();
            if (playerPrefabs != null)
            {
                for (int i = 0; i < playerPrefabs.Length; i++)
                {
                    var p = playerPrefabs[i];
                    if (p == null) continue;
                    var entry = EntryFor(p, true, false);
                    if (c.entries.Exists(existing => existing.id == entry.id))
                    {
                        entry.id = $"{p.name}_{i}";
                    }
                    c.entries.Add(entry);
                }
            }

            if (npcPrefabs != null)
            {
                for (int i = 0; i < npcPrefabs.Length; i++)
                {
                    var p = npcPrefabs[i];
                    if (p == null) continue;
                    var entry = EntryFor(p, true, true);
                    if (c.entries.Exists(existing => existing.id == entry.id))
                    {
                        entry.id = $"{p.name}_npc_{i}";
                    }
                    c.entries.Add(entry);
                }
            }

            return Active = c;
        }

        [Obsolete("Dùng overload nhận GameObject[] playerPrefabs để hỗ trợ nhiều model player.")]
        public static CharacterCatalog LoadOrBuild(GameObject playerPrefab, GameObject[] npcPrefabs)
        {
            return LoadOrBuild(playerPrefab != null ? new[] { playerPrefab } : Array.Empty<GameObject>(), npcPrefabs);
        }

        public static CharacterEntry EntryFor(GameObject prefab, bool playable, bool npc)
        {
            var g = GuessGender(prefab.name);
            return new CharacterEntry
            {
                id = prefab.name + (npc ? "_npc" : ""),
                displayName = (g == Gender.Nu ? "Nữ tu " : "Nam tu ") + prefab.name,
                gender = g,
                prefab = prefab,
                playable = playable,
                npc = npc
            };
        }

        /// <summary>Đoán Nam/Nữ theo tên prefab. Không đoán "Khác": muốn dùng thì đặt tay trong catalog.</summary>
        public static Gender GuessGender(string name)
        {
            return Regex.IsMatch(name ?? "", @"female|humanf|(^|[_\- ])(f|nu)($|[_\- @])", RegexOptions.IgnoreCase) ? Gender.Nu : Gender.Nam;
        }

        /// <summary>
        /// Các lựa chọn cho một giới tính. Model giới tính "Khác" dùng được cho mọi giới tính;
        /// chọn giới tính "Khác" thì hiện tất cả model.
        /// </summary>
        public List<CharacterEntry> Playable(Gender g)
        {
            return entries.FindAll(e => e != null && e.prefab != null && e.playable && !e.npc
                && (g == Gender.Khac || e.gender == g || e.gender == Gender.Khac));
        }

        /// <summary>Có model người chơi đúng giới tính này không (không tính model "Khác" dùng chung).</summary>
        public bool HasGender(Gender g)
        {
            return entries.Exists(e => e != null && e.prefab != null && e.playable && !e.npc && e.gender == g);
        }

        /// <summary>Tìm theo id; không thấy thì lấy nhân vật đầu tiên đúng giới tính (ưu tiên !npc).</summary>
        public CharacterEntry Resolve(string id, Gender gender)
        {
            var exactPlayer = entries.Find(e => e != null && e.prefab != null && e.playable && !e.npc && e.id == id);
            if (exactPlayer != null) return exactPlayer;

            var sameGenderPlayer = entries.Find(e => e != null && e.prefab != null && e.playable && !e.npc && e.gender == gender);
            if (sameGenderPlayer != null) return sameGenderPlayer;

            var usablePlayer = Playable(gender);
            if (usablePlayer.Count > 0) return usablePlayer[0];

            var anyPlayer = entries.Find(e => e != null && e.prefab != null && e.playable && !e.npc);
            if (anyPlayer != null) return anyPlayer;

            var exactAny = entries.Find(e => e != null && e.prefab != null && e.playable && e.id == id);
            if (exactAny != null) return exactAny;

            var sameGenderAny = entries.Find(e => e != null && e.prefab != null && e.playable && e.gender == gender);
            if (sameGenderAny != null) return sameGenderAny;

            return entries.Find(e => e != null && e.prefab != null && e.playable);
        }

        public CharacterEntry PickNpc(int hash)
        {
            var list = entries.FindAll(e => e != null && e.prefab != null && e.npc);
            return list.Count == 0 ? null : list[(hash & 0x7fffffff) % list.Count];
        }
    }
}