using System;
using UnityEngine;

namespace TuTien
{
    [Serializable]
    public class GameState
    {
        public string playerName = "Vô Danh";
        public string characterId = "";
        public Gender gender = Gender.Nam;
        public bool characterCreated;
        public int daoVan;
        public int luanHoiCount;
        public double keptExp;
        public float congDuc;
        public float nghiepLuc;
        public int phiThang;
    }

    public class GameManager : Singleton<GameManager>
    {
        public GameState state = new GameState();
        public bool playerDead;
        public bool showEnding;

        void OnEnable() { EventBus.OnKilled += HandleKilled; }
        void OnDisable() { EventBus.OnKilled -= HandleKilled; }

        void HandleKilled(CharacterCombat victim, CharacterCombat killer)
        {
            if (victim != null && victim.team == Team.Player && !playerDead)
            {
                playerDead = true;
                EventBus.Log("<color=#ff6666>Ngươi đã thân tử đạo tiêu...</color>");
                EventBus.RaisePlayerDied();
            }
        }

        public void Reincarnate()
        {
            var p = PlayerController.Instance;
            if (p == null) return;
            LuanHoiSystem.Reincarnate(p.gameObject);
            playerDead = false;
        }

        public void Ascend()
        {
            state.phiThang++;
            state.daoVan += 50;
            showEnding = true;
            EventBus.Log("<color=#ffe680>Phi thăng thành công! Một kiếp tu hành viên mãn.</color>");
        }

        public void RestartAfterAscend()
        {
            showEnding = false;
            Reincarnate();
        }

        public void AddKarma(float congDuc, float nghiep)
        {
            state.congDuc = Mathf.Clamp(state.congDuc + congDuc, 0f, 500f);
            state.nghiepLuc = Mathf.Clamp(state.nghiepLuc + nghiep, 0f, 500f);
        }

        /// <summary>Nghiệp lực làm thiên kiếp nặng hơn; Công đức làm nhẹ đi.</summary>
        public float TribulationKarmaMultiplier()
        {
            return Mathf.Clamp(1f + state.nghiepLuc / 200f - state.congDuc / 400f, 0.5f, 2.5f);
        }
    }
}
