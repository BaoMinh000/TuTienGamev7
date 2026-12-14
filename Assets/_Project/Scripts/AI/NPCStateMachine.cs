using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// State Machine + Utility score: mỗi giây chấm điểm các trạng thái (Nghỉ ngơi, Tu luyện, Tìm tài nguyên, Săn quái, Chiến đấu...)
    /// và chuyển sang trạng thái điểm cao nhất (có hysteresis chống nhảy qua lại).
    /// </summary>
    public class NPCStateMachine
    {
        readonly NPCController o;
        public NPCState Current { get; private set; }
        float stateTime, decideTimer, actionTimer;
        ResourceNode node;
        NPCController socialTarget;
        float socialTimer;
        Vector3 fleeFrom;

        public NPCStateMachine(NPCController owner) { o = owner; Current = NPCState.Idle; decideTimer = Random.value; }

        public void Tick(float dt)
        {
            stateTime += dt;
            decideTimer -= dt;
            if (decideTimer <= 0f) { decideTimer = 1f; Decide(); }
            Execute(dt);
        }

        float HpFrac { get { return o.Health.CurrentHP / o.Health.MaxHP; } }

        CharacterCombat FindHostileNear(float radius)
        {
            var p = PlayerController.Instance;
            if (p != null && p.Combat.IsAlive && o.IsHostileToPlayer &&
                Vector3.Distance(NPCController.Flat(p.transform.position), NPCController.Flat(o.transform.position)) < (o.isHunter ? 80f : radius))
                return p.Combat;
            return null;
        }

        EnemyAI FindMonster(float radius)
        {
            EnemyAI best = null; float bd = radius * radius;
            foreach (var m in EnemyAI.All)
            {
                if (m.Combat == null || !m.Combat.IsAlive) continue;
                float d = (NPCController.Flat(m.transform.position) - NPCController.Flat(o.transform.position)).sqrMagnitude;
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }

        float Score(NPCState s)
        {
            var prog = o.Progression;
            switch (s)
            {
                case NPCState.Flee:
                    return (HpFrac < 0.3f && o.target != null && o.target.IsAlive) ? 2.5f : 0f;
                case NPCState.Fight:
                    return (o.target != null && o.target.IsAlive && Vector3.Distance(o.transform.position, o.target.transform.position) < 15f) ? 2f : 0f;
                case NPCState.Breakthrough:
                    return prog.CanBreakthrough ? 1.8f : 0f;
                case NPCState.Retreat:
                    return prog.tamMaTimer > 0f && !prog.IsFull ? 1.1f : 0f;
                case NPCState.Cultivate:
                    return prog.IsFull ? 0f : o.needs.tuLuyen * 1.0f + (o.disciple.Has("Hiếu học") ? 0.15f : 0f);
                case NPCState.Gather:
                    return ResourceNode.Nearest(o.transform.position, 60f) != null ? o.needs.taiNguyen * 0.9f : 0f;
                case NPCState.Hunt:
                {
                    if (HpFrac < 0.5f) return 0f;
                    float w = 0.35f + (o.disciple.Has("Nóng nảy") ? 0.25f : 0f) - (o.disciple.Has("Cẩn thận") ? 0.15f : 0f);
                    return FindMonster(40f) != null ? w + o.needs.danhVong * 0.4f : 0f;
                }
                case NPCState.Socialize:
                    return o.needs.xaHoi * 0.6f;
                case NPCState.Travel:
                    return 0.12f;
                default:
                    return 0.1f;
            }
        }

        static readonly NPCState[] Candidates =
        {
            NPCState.Flee, NPCState.Fight, NPCState.Breakthrough, NPCState.Retreat, NPCState.Cultivate,
            NPCState.Gather, NPCState.Hunt, NPCState.Socialize, NPCState.Travel, NPCState.Idle
        };

        void Decide()
        {
            // Phát hiện kẻ thù (hunter / bị ghét)
            if (o.target == null || !o.target.IsAlive) o.target = FindHostileNear(18f);

            NPCState best = Current; float bestScore = -1f;
            foreach (var s in Candidates)
            {
                float sc = Score(s);
                if (s == Current) sc *= 1.25f;                // hysteresis
                sc += Random.value * 0.05f;                   // chút ngẫu nhiên
                if (sc > bestScore) { bestScore = sc; best = s; }
            }
            bool urgent = best == NPCState.Flee || best == NPCState.Fight || best == NPCState.Breakthrough;
            if (best != Current && (stateTime > 3f || urgent)) Enter(best);
        }

        void Enter(NPCState s)
        {
            Exit(Current);
            Current = s; stateTime = 0f; actionTimer = 0f; node = null;
            switch (s)
            {
                case NPCState.Flee:
                    fleeFrom = o.target != null ? o.target.transform.position : o.transform.position;
                    break;
                case NPCState.Hunt:
                    var m = FindMonster(40f);
                    o.target = m != null ? m.Combat : null;
                    break;
            }
        }

        void Exit(NPCState s)
        {
            if (s == NPCState.Cultivate || s == NPCState.Retreat) o.Progression.isCultivating = false;
        }

        void Execute(float dt)
        {
            actionTimer -= dt;
            switch (Current)
            {
                case NPCState.Idle: DoIdle(); break;
                case NPCState.Cultivate:
                case NPCState.Retreat:
                    o.StopMoving();
                    o.Progression.isCultivating = true;
                    o.needs.tuLuyen = Mathf.Max(0f, o.needs.tuLuyen - 0.02f * dt);
                    // NPC cũng hưởng linh khí khu vực
                    o.Progression.zoneMultiplier = RegionManager.HasInstance ? RegionManager.Instance.LinhKhiAt(o.transform.position) : 1f;
                    break;
                case NPCState.Gather: DoGather(dt); break;
                case NPCState.Hunt:
                case NPCState.Fight: DoChaseAttack(); break;
                case NPCState.Flee: DoFlee(); break;
                case NPCState.Socialize: DoSocial(dt); break;
                case NPCState.Travel: DoTravel(); break;
                case NPCState.Breakthrough:
                    o.StopMoving();
                    if (!o.Progression.tribulationActive)
                    {
                        o.Progression.AttemptBreakthrough();
                        Enter(NPCState.Idle);
                    }
                    break;
            }
        }

        void DoIdle()
        {
            if (actionTimer <= 0f)
            {
                actionTimer = Random.Range(3f, 7f);
                Vector2 r = Random.insideUnitCircle * 6f;
                o.MoveTo(o.home + new Vector3(r.x, 0, r.y), 0.5f);
            }
        }

        void DoTravel()
        {
            if (actionTimer <= 0f || !o.IsMoving)
            {
                if (stateTime > 1f && !o.IsMoving) { Enter(NPCState.Idle); return; }
                Vector2 r = Random.insideUnitCircle * 40f;
                o.MoveTo(o.home + new Vector3(r.x, 0, r.y), 1f);
                actionTimer = 15f;
            }
        }

        void DoGather(float dt)
        {
            if (node == null || !node.Available) node = ResourceNode.Nearest(o.transform.position, 60f);
            if (node == null) { Enter(NPCState.Idle); return; }
            float d = Vector3.Distance(NPCController.Flat(node.transform.position), NPCController.Flat(o.transform.position));
            if (d > 1.6f) { o.MoveTo(node.transform.position, 1.2f); actionTimer = 1.5f; }
            else
            {
                o.StopMoving();
                if (actionTimer <= 0f)
                {
                    node.Harvest(o.Combat);
                    o.needs.taiNguyen = 0f;
                    node = null;
                    Enter(NPCState.Idle);
                }
            }
        }

        void DoChaseAttack()
        {
            var t = o.target;
            if (t == null || !t.IsAlive) { o.target = null; Enter(NPCState.Idle); return; }
            if (Current == NPCState.Fight && o.IsHostileToPlayer == false && t.team == Team.Player) { o.target = null; Enter(NPCState.Idle); return; }
            float d = Vector3.Distance(NPCController.Flat(t.transform.position), NPCController.Flat(o.transform.position));
            if (d > 2.2f) o.MoveTo(t.transform.position, 1.8f); else o.StopMoving();
            o.Combat.TryAutoAttack(t);
            if (Current == NPCState.Hunt) o.needs.danhVong = Mathf.Max(0f, o.needs.danhVong - 0.002f);
        }

        void DoFlee()
        {
            Vector3 away = (o.transform.position - fleeFrom); away.y = 0;
            if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
            o.MoveTo(o.transform.position + away.normalized * 12f, 0.5f);
            if (stateTime > 6f || HpFrac > 0.5f) { o.target = null; Enter(NPCState.Retreat); }
        }

        void DoSocial(float dt)
        {
            if (socialTarget == null || socialTarget.Combat == null || !socialTarget.Combat.IsAlive)
            {
                socialTarget = null;
                float bd = float.MaxValue;
                foreach (var n in NPCController.All)
                {
                    if (n == o || n.Combat == null || !n.Combat.IsAlive || n.isHunter) continue;
                    float d = (n.transform.position - o.transform.position).sqrMagnitude;
                    if (d < bd) { bd = d; socialTarget = n; }
                }
                socialTimer = 0f;
                if (socialTarget == null) { Enter(NPCState.Idle); return; }
            }
            float dist = Vector3.Distance(NPCController.Flat(socialTarget.transform.position), NPCController.Flat(o.transform.position));
            if (dist > 2.5f) { o.MoveTo(socialTarget.transform.position, 2f); socialTimer = 0f; return; }
            o.StopMoving();
            socialTimer += dt;
            if (socialTimer > 3f)
            {
                // Tán gẫu: trao đổi tin đồn
                o.memory.ShareWith(socialTarget.memory, 0.6f);
                socialTarget.memory.ShareWith(o.memory, 0.6f);
                o.needs.xaHoi = 0f; socialTarget.needs.xaHoi = 0f;
                socialTarget = null;
                Enter(NPCState.Idle);
            }
        }
    }
}
