using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    public enum AttackKind { Basic, Cast, Area }

    /// <summary>Object nào tự di chuyển thì báo tốc độ hiện tại để chạy animation.</summary>
    public interface IMovementSource { float CurrentSpeed { get; } }

    /// <summary>
    /// Nối animation cho MỌI nhân vật (người chơi, NPC, quái): tự nghe sự kiện đánh/trúng đòn/chết/tu luyện.
    /// Không có Animator thì dùng hiệu ứng thủ tục (nảy người khi đánh, đổ xuống khi chết).
    /// Tham số nào controller không có thì bỏ qua, không log cảnh báo.
    /// </summary>
    public class CharacterAnimationController : MonoBehaviour
    {
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Jump = Animator.StringToHash("Jump");
        static readonly int IsGrounded = Animator.StringToHash("IsGrounded");
        static readonly int Attack = Animator.StringToHash("Attack");
        static readonly int Cast = Animator.StringToHash("Cast");
        static readonly int CastArea = Animator.StringToHash("CastArea");
        static readonly int Hit = Animator.StringToHash("Hit");
        static readonly int Dead = Animator.StringToHash("Dead");
        static readonly int Meditate = Animator.StringToHash("Meditate");

        const float SpeedDamp = 0.1f;

        Animator animator;
        readonly HashSet<int> pars = new HashSet<int>();
        bool parsRead, wired, wasDead, grounded = true;
        CharacterCombat combat;
        CharacterProgression progression;
        IMovementSource mover;
        float busyUntil, nextHit, punch, fall, sitWeight;
        Vector3 punchBaseScale;

        /// <summary>Gọi mỗi khi gắn hoặc đổi model.</summary>
        public void Bind(GameObject model, Gender gender, RuntimeAnimatorController overrideController = null)
        {
            pars.Clear(); parsRead = false; wasDead = false; sitWeight = 0f;
            animator = model != null ? model.GetComponentInChildren<Animator>() : null;
            if (animator == null) return;

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var ctrl = overrideController;
            if (ctrl == null && animator.isHuman)
                ctrl = Resources.Load<RuntimeAnimatorController>("Animators/TuTien_Human_" + (gender == Gender.Nu ? "F" : "M"));
            if (ctrl != null) animator.runtimeAnimatorController = ctrl;
            if (animator.runtimeAnimatorController == null)
            {
                Debug.LogWarning("[Animation] " + name + ": model không có Animator Controller, dùng hiệu ứng thủ tục. Chạy menu Tu Tien > 4 để dựng controller.");
                animator = null;
            }
        }

        public void SetPreviewMode(bool on)
        {
            if (animator != null) animator.updateMode = on ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal;
        }

        void Start() { Wire(); }

        void Wire()
        {
            if (wired) return;
            wired = true;
            mover = GetComponent<IMovementSource>();
            progression = GetComponent<CharacterProgression>();
            combat = GetComponent<CharacterCombat>();
            if (combat == null) return;
            combat.OnAttack += PlayAttack;
            combat.OnReceivedHit += PlayHit;
        }

        void OnDestroy()
        {
            if (combat == null) return;
            combat.OnAttack -= PlayAttack;
            combat.OnReceivedHit -= PlayHit;
        }

        bool Ready
        {
            get
            {
                if (animator == null || !animator.isActiveAndEnabled) return false;
                if (!parsRead && animator.isInitialized)
                {
                    foreach (var p in animator.parameters) pars.Add(p.nameHash);
                    parsRead = true;
                }
                return parsRead;
            }
        }

        void Trigger(int hash) { if (Ready && pars.Contains(hash)) animator.SetTrigger(hash); }
        void SetBool(int hash, bool v) { if (Ready && pars.Contains(hash)) animator.SetBool(hash, v); }

        public void TriggerJump() { Trigger(Jump); }
        public void SetGrounded(bool value) { grounded = value; SetBool(IsGrounded, value); }

        void PlayAttack(AttackKind kind)
        {
            busyUntil = Time.time + 0.5f;
            if (animator != null) Trigger(kind == AttackKind.Area ? CastArea : kind == AttackKind.Cast ? Cast : Attack);
            else if (punch <= 0f) { punchBaseScale = transform.localScale; punch = 0.2f; }
        }

        void PlayHit(CharacterCombat attacker, DamageResult result)
        {
            // Không để đòn trúng liên tục cắt ngang động tác đánh
            if (result.dodged || Time.time < nextHit || Time.time < busyUntil) return;
            nextHit = Time.time + 0.7f;
            Trigger(Hit);
        }

        void Update()
        {
            Wire();
            bool dead = combat != null && combat.Health != null && combat.Health.IsDead;
            bool sitting = !dead && progression != null && progression.isCultivating;
            sitWeight = Mathf.MoveTowards(sitWeight, sitting ? 1f : 0f, Time.deltaTime * 3f);

            if (Ready)
            {
                if (dead != wasDead) { SetBool(Dead, dead); wasDead = dead; }
                SetBool(Meditate, sitting);
                SetBool(IsGrounded, grounded);
                if (pars.Contains(Speed)) animator.SetFloat(Speed, dead || mover == null ? 0f : mover.CurrentSpeed, SpeedDamp, Time.deltaTime);
            }
            else if (animator == null) Procedural(dead);
        }

        void Procedural(bool dead)
        {
            if (punch > 0f)
            {
                punch -= Time.deltaTime;
                float k = punch > 0f ? 1f + Mathf.Sin(punch / 0.2f * Mathf.PI) * 0.18f : 1f;
                transform.localScale = punchBaseScale * k;
            }
            if (dead && fall < 90f)
            {
                float step = Mathf.Min(90f - fall, 360f * Time.deltaTime);
                fall += step;
                transform.Rotate(0f, 0f, step, Space.Self);
            }
            else if (!dead && fall > 0f)
            {
                transform.Rotate(0f, 0f, -fall, Space.Self);
                fall = 0f;
            }
        }

        // ---------- Tư thế ngồi thiền (khi controller chưa có clip Meditate) ----------
        void LateUpdate()
        {
            if (sitWeight <= 0f || animator == null || !animator.isHuman || pars.Contains(Meditate)) return;

            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips == null) return;
            var p = hips.position;
            p.y = Mathf.Lerp(p.y, transform.position.y + 0.18f * transform.lossyScale.y, sitWeight);
            hips.position = p;

            for (int side = -1; side <= 1; side += 2)
            {
                bool left = side < 0;
                Aim(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg, left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg, new Vector3(side * 0.7f, -0.12f, 0.7f));
                Aim(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg, left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot, new Vector3(-side * 0.9f, -0.05f, -0.4f));
                Aim(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm, left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, new Vector3(side * 0.3f, -0.95f, 0.1f));
                Aim(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm, left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand, new Vector3(-side * 0.4f, -0.3f, 0.85f));
            }
        }

        void Aim(HumanBodyBones boneId, HumanBodyBones childId, Vector3 localDir)
        {
            var bone = animator.GetBoneTransform(boneId);
            var child = animator.GetBoneTransform(childId);
            if (bone == null || child == null) return;
            var delta = Quaternion.FromToRotation(child.position - bone.position, transform.TransformDirection(localDir.normalized));
            bone.rotation = Quaternion.Slerp(Quaternion.identity, delta, sitWeight) * bone.rotation;
        }
    }
}
