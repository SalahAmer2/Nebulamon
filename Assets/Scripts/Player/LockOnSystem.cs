using Nebulamon.Combat;
using UnityEngine;

namespace Nebulamon.Player
{
    public sealed class LockOnSystem : MonoBehaviour
    {
        private const int MaxTargets = 32;

        [SerializeField] private MonsterStats owner;
        [SerializeField] [Min(0.5f)] private float lockRange = 8f;
        [SerializeField] private LayerMask targetLayers = ~0;
        [SerializeField] private bool clearTargetWhenOutOfRange = true;
        [SerializeField] private bool autoLockSingleTarget = true;

        private readonly Collider2D[] targetResults = new Collider2D[MaxTargets];

        public MonsterStats CurrentTarget { get; private set; }
        public bool HasTarget => CurrentTarget != null;

        private void Awake()
        {
            if (owner == null)
            {
                owner = GetComponent<MonsterStats>();
            }
        }

        private void Update()
        {
            if (CurrentTarget == null)
            {
                TryAutoAcquireSingleTarget();
                return;
            }

            bool targetInvalid = owner == null || !CurrentTarget.IsAlive || CurrentTarget.Team == owner.Team;
            bool targetOutOfRange = clearTargetWhenOutOfRange &&
                                    ((Vector2)(CurrentTarget.transform.position - transform.position)).sqrMagnitude > lockRange * lockRange;

            if (targetInvalid || targetOutOfRange)
            {
                ClearTarget();
                TryAutoAcquireSingleTarget();
            }
        }

        public void ToggleNearestTarget()
        {
            if (CurrentTarget != null)
            {
                ClearTarget();
                return;
            }

            CurrentTarget = FindNearestTarget();
        }

        public void SetTarget(MonsterStats newTarget)
        {
            CurrentTarget = IsValidTarget(newTarget) ? newTarget : null;
        }

        public void ClearTarget()
        {
            CurrentTarget = null;
        }

        public void TryAutoAcquireSingleTarget()
        {
            if (!autoLockSingleTarget || CurrentTarget != null)
            {
                return;
            }

            MonsterStats nearestTarget = null;
            int validTargetCount = CountValidTargetsInRange(ref nearestTarget);
            if (validTargetCount == 1)
            {
                CurrentTarget = nearestTarget;
            }
        }

        private MonsterStats FindNearestTarget()
        {
            MonsterStats nearestTarget = null;
            CountValidTargetsInRange(ref nearestTarget);
            return nearestTarget;
        }

        private int CountValidTargetsInRange(ref MonsterStats nearestTarget)
        {
            int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, lockRange, targetResults, targetLayers);
            MonsterStats bestTarget = null;
            float bestDistance = float.MaxValue;
            int validTargetCount = 0;

            for (int index = 0; index < hitCount; index++)
            {
                Collider2D result = targetResults[index];
                if (result == null)
                {
                    continue;
                }

                MonsterStats candidate = result.GetComponentInParent<MonsterStats>();
                if (!IsValidTarget(candidate))
                {
                    continue;
                }

                validTargetCount++;

                float distance = ((Vector2)(candidate.transform.position - transform.position)).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestTarget = candidate;
                }
            }

            nearestTarget = bestTarget;
            return validTargetCount;
        }

        private bool IsValidTarget(MonsterStats candidate)
        {
            return candidate != null &&
                   owner != null &&
                   candidate != owner &&
                   candidate.IsAlive &&
                   candidate.Team != owner.Team;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, lockRange);

            if (CurrentTarget == null)
            {
                return;
            }

            Gizmos.DrawLine(transform.position, CurrentTarget.transform.position);
        }
    }
}
