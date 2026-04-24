using Nebulamon.Combat;
using Nebulamon.Player;
using UnityEngine;

namespace Nebulamon.Visuals
{
    public sealed class MonsterAnimatorDriver : MonoBehaviour
    {
        private static readonly int LookXHash = Animator.StringToHash("LookX");
        private static readonly int LookYHash = Animator.StringToHash("LookY");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int IsAttackingHash = Animator.StringToHash("IsAttacking");
        private static readonly int AttackTypeHash = Animator.StringToHash("AttackType");
        private static readonly int HealthRatioHash = Animator.StringToHash("HealthRatio");
        private static readonly int EnergyRatioHash = Animator.StringToHash("EnergyRatio");
        private static readonly int IsDefeatedHash = Animator.StringToHash("IsDefeated");

        [SerializeField] private MovementController movementController;
        [SerializeField] private CombatController combatController;
        [SerializeField] private MonsterStats monsterStats;
        [SerializeField] private Animator animatorOverride;

        private Animator cachedAnimator;

        public static MonsterAnimatorDriver EnsureOnActor(GameObject actorObject)
        {
            if (actorObject == null)
            {
                return null;
            }

            MonsterAnimatorDriver driver = actorObject.GetComponent<MonsterAnimatorDriver>();
            if (driver == null)
            {
                driver = actorObject.AddComponent<MonsterAnimatorDriver>();
            }

            driver.AutoBindReferences();
            return driver;
        }

        private void Awake()
        {
            AutoBindReferences();
        }

        private void LateUpdate()
        {
            Animator animator = ResolveAnimator();
            if (animator == null)
            {
                return;
            }

            Vector2 lookDirection = movementController != null && movementController.LookDirection.sqrMagnitude > 0.001f
                ? movementController.LookDirection
                : Vector2.down;
            Vector2 moveInput = movementController != null ? movementController.MoveInput : Vector2.zero;
            bool isMoving = movementController != null && movementController.IsMoving;
            CombatActionType currentActionType = combatController != null ? combatController.CurrentActionType : CombatActionType.None;
            bool isAttacking = combatController != null && combatController.IsAttacking && currentActionType != CombatActionType.Fireball;
            int attackType = currentActionType == CombatActionType.Fireball ? 0 : (int)currentActionType;

            animator.SetFloat(LookXHash, lookDirection.x);
            animator.SetFloat(LookYHash, lookDirection.y);
            animator.SetFloat(MoveXHash, moveInput.x);
            animator.SetFloat(MoveYHash, moveInput.y);
            animator.SetFloat(SpeedHash, moveInput.magnitude);
            animator.SetBool(IsMovingHash, isMoving);
            animator.SetBool(IsAttackingHash, isAttacking);
            animator.SetInteger(AttackTypeHash, attackType);

            float healthRatio = monsterStats != null && monsterStats.MaxHealth > 0
                ? (float)monsterStats.CurrentHealth / monsterStats.MaxHealth
                : 0f;
            float energyRatio = monsterStats != null && monsterStats.MaxEnergy > 0f
                ? monsterStats.CurrentEnergy / monsterStats.MaxEnergy
                : 0f;
            bool isDefeated = monsterStats != null && !monsterStats.IsAlive;

            animator.SetFloat(HealthRatioHash, healthRatio);
            animator.SetFloat(EnergyRatioHash, energyRatio);
            animator.SetBool(IsDefeatedHash, isDefeated);
        }

        private void AutoBindReferences()
        {
            movementController ??= GetComponent<MovementController>();
            combatController ??= GetComponent<CombatController>();
            monsterStats ??= GetComponent<MonsterStats>();
        }

        private Animator ResolveAnimator()
        {
            if (animatorOverride != null)
            {
                cachedAnimator = animatorOverride;
                return cachedAnimator;
            }

            Transform visualRoot = movementController != null ? movementController.VisualRoot : transform;
            if (visualRoot == null)
            {
                visualRoot = transform;
            }

            if (cachedAnimator != null)
            {
                Transform animatorTransform = cachedAnimator.transform;
                if (animatorTransform == visualRoot || animatorTransform.IsChildOf(visualRoot))
                {
                    return cachedAnimator;
                }
            }

            cachedAnimator = visualRoot.GetComponent<Animator>();
            if (cachedAnimator == null)
            {
                cachedAnimator = visualRoot.GetComponentInChildren<Animator>(true);
            }

            if (cachedAnimator == null && visualRoot != transform)
            {
                cachedAnimator = GetComponent<Animator>();
                if (cachedAnimator == null)
                {
                    cachedAnimator = GetComponentInChildren<Animator>(true);
                }
            }

            return cachedAnimator;
        }
    }
}
