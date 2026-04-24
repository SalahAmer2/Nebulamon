using System.Collections;
using Nebulamon.Data;
using Nebulamon.Player;
using UnityEngine;

namespace Nebulamon.Combat
{
    public enum CombatActionType
    {
        None = 0,
        BasicAttack = 1,
        Fireball = 2
    }

    public sealed class CombatController : MonoBehaviour
    {
        private const int MaxHitResults = 16;

        [SerializeField] private MonsterStats monsterStats;
        [SerializeField] private MovementController movementController;
        [SerializeField] private Transform attackOrigin;
        [SerializeField] private LayerMask targetLayers = ~0;
        [SerializeField] [Min(0f)] private float attackDashDistance = 0.95f;
        [SerializeField] [Min(0.01f)] private float attackDashDuration = 0.12f;
        [SerializeField] [Min(0f)] private float knockbackDistance = 0.48f;
        [SerializeField] [Min(0.01f)] private float knockbackDuration = 0.34f;
        [SerializeField] [Min(0f)] private float fireballSpawnOffset = 0.6f;

        private readonly Collider2D[] hitResults = new Collider2D[MaxHitResults];
        private Coroutine actionRoutine;
        private float basicAttackCooldownRemaining;
        private float basicAttackCooldownMultiplier = 1f;
        private CombatActionType currentActionType;
        private CombatActionType queuedFollowThroughActionType;
        private Vector2 queuedFollowThroughDirection;
        private float queuedFollowThroughDistance;
        private float queuedFollowThroughDuration;

        public bool IsAttacking { get; private set; }
        public bool IsBasicAttackOnCooldown => basicAttackCooldownRemaining > 0f;
        public CombatActionType CurrentActionType => IsAttacking ? currentActionType : CombatActionType.None;
        public CombatActionType LastActionType { get; private set; } = CombatActionType.None;
        public float LastActionStartedTime { get; private set; } = float.NegativeInfinity;

        private void Update()
        {
            basicAttackCooldownRemaining = Mathf.Max(0f, basicAttackCooldownRemaining - Time.deltaTime);
        }

        private void Awake()
        {
            if (monsterStats == null)
            {
                monsterStats = GetComponent<MonsterStats>();
            }

            if (movementController == null)
            {
                movementController = GetComponent<MovementController>();
            }
        }

        private void OnDisable()
        {
            if (actionRoutine != null)
            {
                StopCoroutine(actionRoutine);
            }

            actionRoutine = null;
            IsAttacking = false;
            basicAttackCooldownMultiplier = 1f;
            currentActionType = CombatActionType.None;
            ClearQueuedFollowThrough();
        }

        public bool TryAttack(MonsterStats preferredTarget)
        {
            return TryAttack(preferredTarget, null);
        }

        public bool TryAttack(MonsterStats preferredTarget, Vector2? aimDirectionOverride)
        {
            BasicAttackData attack = monsterStats != null && monsterStats.Definition != null ? monsterStats.Definition.BasicAttack : null;
            if (!CanStartAction(attack != null ? attack.EnergyCost : 0f) || attack == null || IsBasicAttackOnCooldown)
            {
                return false;
            }

            actionRoutine = StartCoroutine(PerformBasicAttack(preferredTarget, attack, aimDirectionOverride));
            return true;
        }

        public bool TryFireballAttack(MonsterStats preferredTarget)
        {
            return TryFireballAttack(preferredTarget, null);
        }

        public bool TryFireballAttack(MonsterStats preferredTarget, Vector2? aimDirectionOverride)
        {
            FireballAttackData fireballAttack = monsterStats != null && monsterStats.Definition != null ? monsterStats.Definition.FireballAttack : null;
            if (!CanStartAction(fireballAttack != null ? fireballAttack.EnergyCost : 0f) ||
                fireballAttack == null ||
                !fireballAttack.IsConfigured)
            {
                return false;
            }

            actionRoutine = StartCoroutine(PerformFireballAttack(preferredTarget, fireballAttack, aimDirectionOverride));
            return true;
        }

        public float GetAttackRange()
        {
            BasicAttackData attack = monsterStats != null && monsterStats.Definition != null ? monsterStats.Definition.BasicAttack : null;
            return attack != null ? attack.Range : 0f;
        }

        public float GetFireballRange()
        {
            FireballAttackData fireballAttack = monsterStats != null && monsterStats.Definition != null ? monsterStats.Definition.FireballAttack : null;
            return fireballAttack != null && fireballAttack.IsConfigured ? fireballAttack.Range : 0f;
        }

        public float GetBasicAttackEnergyCost()
        {
            BasicAttackData attack = monsterStats != null && monsterStats.Definition != null ? monsterStats.Definition.BasicAttack : null;
            return attack != null ? attack.EnergyCost : 0f;
        }

        public float GetFireballEnergyCost()
        {
            FireballAttackData fireballAttack = monsterStats != null && monsterStats.Definition != null ? monsterStats.Definition.FireballAttack : null;
            return fireballAttack != null ? fireballAttack.EnergyCost : 0f;
        }

        public float GetAttackDashDistance() => attackDashDistance;
        public float GetAttackDashDuration() => attackDashDuration;
        public float GetFireballSpawnOffset() => fireballSpawnOffset;

        public void SetBasicAttackCooldownMultiplier(float multiplier)
        {
            basicAttackCooldownMultiplier = Mathf.Max(0f, multiplier);
            if (basicAttackCooldownMultiplier <= 0f)
            {
                basicAttackCooldownRemaining = 0f;
            }
        }

        public void QueueActionFollowThrough(CombatActionType actionType, Vector2 direction, float distance, float duration)
        {
            if (direction.sqrMagnitude <= 0.001f || distance <= 0f || duration <= 0f)
            {
                ClearQueuedFollowThrough();
                return;
            }

            queuedFollowThroughActionType = actionType;
            queuedFollowThroughDirection = direction.normalized;
            queuedFollowThroughDistance = distance;
            queuedFollowThroughDuration = duration;
        }

        public void ClearQueuedFollowThrough()
        {
            queuedFollowThroughActionType = CombatActionType.None;
            queuedFollowThroughDirection = Vector2.zero;
            queuedFollowThroughDistance = 0f;
            queuedFollowThroughDuration = 0f;
        }

        private IEnumerator PerformBasicAttack(MonsterStats preferredTarget, BasicAttackData attack, Vector2? aimDirectionOverride)
        {
            if (!BeginAction(attack.EnergyCost, CombatActionType.BasicAttack))
            {
                yield break;
            }

            MonsterStats snapTarget = IsTargetValid(preferredTarget) ? preferredTarget : FindBestTargetInRange();
            Vector2 attackDirection = ResolveActionDirection(snapTarget, aimDirectionOverride);
            if (movementController != null)
            {
                movementController.FaceDirection(attackDirection);
            }

            if (movementController != null && attackDashDistance > 0f && attackDashDuration > 0f)
            {
                movementController.ApplyExternalMotion(attackDirection, attackDashDistance, attackDashDuration, suppressInput: true, updateFacing: false);
            }

            if (attack.Windup > 0f)
            {
                yield return new WaitForSeconds(attack.Windup);
            }

            MonsterStats resolvedTarget = ResolveAttackTarget(preferredTarget);
            if (resolvedTarget != null)
            {
                resolvedTarget.ReceiveDamage(attack.Damage, monsterStats);
                Vector2 hitDirection = (resolvedTarget.transform.position - transform.position);
                if (hitDirection.sqrMagnitude <= 0.001f)
                {
                    hitDirection = attackDirection;
                }

                resolvedTarget.ApplyKnockback(hitDirection, knockbackDistance, knockbackDuration);
            }

            basicAttackCooldownRemaining = attack.Cooldown * basicAttackCooldownMultiplier;
            EndAction();
        }

        private IEnumerator PerformFireballAttack(MonsterStats preferredTarget, FireballAttackData fireballAttack, Vector2? aimDirectionOverride)
        {
            if (!BeginAction(fireballAttack.EnergyCost, CombatActionType.Fireball))
            {
                yield break;
            }

            MonsterStats snapTarget = IsTargetValid(preferredTarget) ? preferredTarget : null;
            Vector2 fireDirection = ResolveActionDirection(snapTarget, aimDirectionOverride);
            if (movementController != null)
            {
                movementController.FaceDirection(fireDirection);
            }

            if (fireballAttack.Windup > 0f)
            {
                yield return new WaitForSeconds(fireballAttack.Windup);
            }

            Vector2 spawnOrigin = attackOrigin != null ? attackOrigin.position : transform.position;
            Vector2 spawnPosition = spawnOrigin + (fireDirection * fireballSpawnOffset);
            CombatProjectile.Spawn(monsterStats, spawnPosition, fireDirection, fireballAttack);
            EndAction();
        }

        private bool CanStartAction(float energyCost)
        {
            return monsterStats != null &&
                   monsterStats.Definition != null &&
                   monsterStats.IsAlive &&
                   !IsAttacking &&
                   monsterStats.HasEnoughEnergy(energyCost);
        }

        private bool BeginAction(float energyCost, CombatActionType actionType)
        {
            if (!CanStartAction(energyCost) || !monsterStats.TrySpendEnergy(energyCost))
            {
                actionRoutine = null;
                IsAttacking = false;
                currentActionType = CombatActionType.None;
                return false;
            }

            IsAttacking = true;
            currentActionType = actionType;
            LastActionType = actionType;
            LastActionStartedTime = Time.time;
            return true;
        }

        private void EndAction()
        {
            CombatActionType completedActionType = currentActionType;
            IsAttacking = false;
            actionRoutine = null;
            currentActionType = CombatActionType.None;

            if (movementController != null &&
                queuedFollowThroughActionType == completedActionType &&
                queuedFollowThroughDirection.sqrMagnitude > 0.001f &&
                queuedFollowThroughDistance > 0f &&
                queuedFollowThroughDuration > 0f)
            {
                movementController.ApplyExternalMotion(
                    queuedFollowThroughDirection,
                    queuedFollowThroughDistance,
                    queuedFollowThroughDuration,
                    suppressInput: false,
                    updateFacing: false);
            }

            ClearQueuedFollowThrough();
        }

        private MonsterStats ResolveAttackTarget(MonsterStats preferredTarget)
        {
            return IsTargetInHitArea(preferredTarget) ? preferredTarget : FindBestTargetInRange();
        }

        private MonsterStats FindBestTargetInRange()
        {
            GetAttackHitArea(out Vector2 hitCenter, out float hitRadius);
            int hitCount = Physics2D.OverlapCircleNonAlloc(hitCenter, hitRadius, hitResults, targetLayers);

            MonsterStats bestTarget = null;
            float bestDistance = float.MaxValue;

            for (int index = 0; index < hitCount; index++)
            {
                Collider2D result = hitResults[index];
                if (result == null)
                {
                    continue;
                }

                MonsterStats candidate = result.GetComponentInParent<MonsterStats>();
                if (!IsTargetValid(candidate))
                {
                    continue;
                }

                float distance = ((Vector2)candidate.transform.position - hitCenter).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestTarget = candidate;
                }
            }

            return bestTarget;
        }

        private bool IsTargetInHitArea(MonsterStats target)
        {
            if (!IsTargetValid(target))
            {
                return false;
            }

            GetAttackHitArea(out Vector2 hitCenter, out float hitRadius);
            return ((Vector2)target.transform.position - hitCenter).sqrMagnitude <= hitRadius * hitRadius;
        }

        private void GetAttackHitArea(out Vector2 hitCenter, out float hitRadius)
        {
            float attackRange = GetAttackRange();
            Vector2 lookDirection = GetCurrentAttackDirection();
            Vector2 origin = attackOrigin != null ? attackOrigin.position : transform.position;

            // A forward offset circle reads better than a full radius around the actor for quick top-down melee.
            hitRadius = Mathf.Max(0.25f, attackRange * 0.55f);
            hitCenter = origin + (lookDirection * Mathf.Max(0.1f, attackRange - hitRadius));
        }

        private Vector2 ResolveActionDirection(MonsterStats preferredTarget, Vector2? aimDirectionOverride)
        {
            if (aimDirectionOverride.HasValue && aimDirectionOverride.Value.sqrMagnitude > 0.001f)
            {
                return aimDirectionOverride.Value.normalized;
            }

            if (IsTargetValid(preferredTarget))
            {
                Vector2 targetDirection = preferredTarget.transform.position - transform.position;
                if (targetDirection.sqrMagnitude > 0.001f)
                {
                    return targetDirection.normalized;
                }
            }

            return GetCurrentAttackDirection();
        }

        private Vector2 GetCurrentAttackDirection()
        {
            return movementController != null && movementController.AimDirection.sqrMagnitude > 0.001f
                ? movementController.AimDirection
                : Vector2.up;
        }

        private bool IsTargetValid(MonsterStats candidate)
        {
            return candidate != null &&
                   candidate != monsterStats &&
                   candidate.IsAlive &&
                   !candidate.IsInKnockback &&
                   monsterStats != null &&
                   candidate.Team != monsterStats.Team;
        }

        private void OnDrawGizmosSelected()
        {
            if (monsterStats == null || monsterStats.Definition == null)
            {
                return;
            }

            GetAttackHitArea(out Vector2 hitCenter, out float hitRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(hitCenter, hitRadius);

            float fireballRange = GetFireballRange();
            if (fireballRange <= 0f)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.5f, 0.12f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, fireballRange);
        }
    }
}
