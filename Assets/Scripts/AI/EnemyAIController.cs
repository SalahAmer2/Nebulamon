using Nebulamon.Combat;
using Nebulamon.Data;
using Nebulamon.Player;
using UnityEngine;

namespace Nebulamon.AI
{
    public sealed class EnemyAIController : MonoBehaviour
    {
        private const float AttackStyleReactionWindow = 0.45f;
        private const float ShortRangeCommitWindow = 0.32f;
        private const float StationaryRangedSpamDodgeCooldown = 0.2f;
        private const float RetreatRefreshInterval = 0.34f;
        private const float RetreatFireballChaseLineThreshold = 0.68f;
        private const float RetreatFireballLateralThreshold = 0.52f;
        private const float RetreatDashChaseAlignmentThreshold = 0.82f;
        private const float RetreatDashLateralThreshold = 0.28f;
        private const float RetreatDashPredictionSlack = 0.08f;
        private const float RetreatFireballPredictionSlack = 0.18f;

        private enum CombatPlan { CloseRange, LongRange }

        [SerializeField] private MonsterStats monsterStats;
        [SerializeField] private MovementController movementController;
        [SerializeField] private CombatController combatController;
        [SerializeField] private PlayerController playerController;
        [SerializeField] [Min(0.5f)] private float chaseRange = 16.25f;
        [SerializeField] [Min(0.5f)] private float disengageRange = 22f;
        [SerializeField] [Min(0f)] private float fireballComfortRange = 4.7f;
        [SerializeField] [Min(0f)] private float strafeRangePadding = 3.05f;
        [SerializeField] [Min(0.2f)] private float dodgeDistance = 1.15f;
        [SerializeField] [Min(0.05f)] private float dodgeDuration = 0.14f;
        [SerializeField] [Min(0f)] private float dodgeEnergyCost = 10f;
        [SerializeField] [Min(0.1f)] private float dodgeCooldown = 1.55f;
        [SerializeField] [Range(0f, 1f)] private float dodgeChanceWhenPressured = 0.035f;
        [SerializeField] [Min(0f)] private float rangedStrategyMinDistance = 3f;
        [SerializeField] [Min(1f)] private float reservedMeleeChainCount = 1.8f;
        [SerializeField] [Min(0f)] private float closeRangeFireballSpareEnergy = 2f;
        [SerializeField] [Min(0f)] private float exhaustedEnergyThreshold = 0.5f;
        [SerializeField] [Min(0f)] private float recoveryEnergyThreshold = 18f;
        [SerializeField] [Min(0.5f)] private float lowEnergyRetreatRangeMultiplier = 2.45f;
        [SerializeField] [Min(0.2f)] private float retreatProbeDistance = 1.25f;
        [SerializeField] [Min(0f)] private float corneredMovementThreshold = 0.04f;
        [SerializeField] [Min(0.05f)] private float corneredStuckDuration = 0.22f;
        [SerializeField] [Min(0.1f)] private float openingAssessmentDuration = 0.72f;
        [SerializeField] [Min(0.1f)] private float openingFireballInterval = 0.82f;
        [SerializeField] [Min(0.1f)] private float hitAndRunRetreatDuration = 0.48f;
        [SerializeField] [Min(0.5f)] private float retreatPassThroughRange = 2.3f;
        [SerializeField] [Min(0f)] private float retreatAttackLineAvoidanceWeight = 1.4f;
        [SerializeField] [Min(0.1f)] private float retreatMeleeFollowThroughDistance = 1.05f;
        [SerializeField] [Min(0.05f)] private float retreatMeleeFollowThroughDuration = 0.18f;

        private float nextDodgeTime;
        private float nextDecisionTime;
        private float engagementStartTime = float.NegativeInfinity;
        private float nextAssessmentFireballTime;
        private float retreatUntilTime;
        private float lastHandledAttackTime = float.NegativeInfinity;
        private float nextRetreatRefreshTime;
        private float nextOrbitFlipTime;
        private float stuckTimer;
        private float orbitDirectionSign = 1f;
        private Vector2 previousPosition;
        private Vector2 cachedRetreatDirection;
        private Vector2 queuedRetreatDirection;
        private bool hasPreviousPosition;
        private bool recoveringEnergy;
        private float queuedRetreatDurationMultiplier;
        private float queuedRetreatHoldTime;
        private MonsterStats cachedTargetStats;
        private MonsterStats currentTarget;
        private MonsterStats passThroughTarget;
        private CombatController cachedTargetCombatController;
        private CombatActionType queuedRetreatActionType;
        private readonly RaycastHit2D[] retreatProbeHits = new RaycastHit2D[8];
        private readonly Vector2[] retreatCandidates = new Vector2[8];

        private void Awake()
        {
            monsterStats ??= GetComponent<MonsterStats>();
            movementController ??= GetComponent<MovementController>();
            combatController ??= GetComponent<CombatController>();
            playerController ??= FindFirstObjectByType<PlayerController>();
            previousPosition = transform.position;
            hasPreviousPosition = true;
            orbitDirectionSign = Random.value > 0.5f ? 1f : -1f;
        }

        private void OnDisable() => ResetTransientState();
        private void LateUpdate() { previousPosition = transform.position; hasPreviousPosition = true; }

        private void Update()
        {
            if (monsterStats == null || !monsterStats.IsAlive || playerController == null) { ResetTransientState(); movementController?.SetMoveInput(Vector2.zero); combatController?.SetBasicAttackCooldownMultiplier(1f); return; }
            MonsterStats target = playerController.ActiveMonsterStats;
            if (target == null || !target.IsAlive) { ResetTransientState(); movementController?.SetMoveInput(Vector2.zero); combatController?.SetBasicAttackCooldownMultiplier(1f); return; }
            CacheTarget(target); UpdateEngagement(target);

            Vector2 toTarget = target.transform.position - transform.position;
            float distance = toTarget.magnitude;
            bool targetLong = IsTargetUsingLongRange(distance);
            bool targetShort = IsTargetUsingShortRange(distance);
            bool targetPressuring = IsTargetPressuring(toTarget, distance);
            bool targetHasRangeEnergy = TargetCanSustainLongRange();
            bool evadeOnly = ShouldEvadeStationaryLongRangeSpam(distance, targetLong, targetHasRangeEnergy);
            bool targetLongExhausted = cachedTargetCombatController != null && targetLong && !targetHasRangeEnergy;
            bool assessing = IsAssessing(distance, targetLong, targetShort);

            UpdateRecoveryState(toTarget, distance);
            CombatPlan plan = DeterminePlan(distance, targetPressuring, targetLong, targetShort, assessing, targetLongExhausted);
            UpdateRetreatState();
            combatController?.SetBasicAttackCooldownMultiplier(1f);

            if (distance > disengageRange) { ResetTransientState(); movementController?.SetMoveInput(Vector2.zero); return; }
            if (toTarget.sqrMagnitude > 0.001f) movementController?.FaceDirection(toTarget);
            if (combatController != null && combatController.IsAttacking) { UpdatePassThroughTarget(target, false); movementController?.SetMoveInput(Vector2.zero, false); return; }

            bool retreating = recoveringEnergy || Time.time < retreatUntilTime;
            bool allowPassThrough = retreating && combatController != null && distance <= Mathf.Max(retreatPassThroughRange, combatController.GetAttackRange() * 2.1f);
            UpdatePassThroughTarget(target, allowPassThrough);

            if (evadeOnly)
            {
                if (CanDodgeSpam(distance) && TryDodge(toTarget, StationaryRangedSpamDodgeCooldown)) { nextDecisionTime = Time.time + 0.02f; return; }
                MaintainRetreat(target, toTarget, distance, true, false);
                return;
            }

            if (retreating)
            {
                if (targetPressuring && TryRetreatDashMelee(target, toTarget, distance))
                {
                    movementController?.SetMoveInput(Vector2.zero, false);
                    return;
                }

                if (targetPressuring && TryRetreatFireballPunish(target, toTarget, distance))
                {
                    movementController?.SetMoveInput(Vector2.zero, false);
                    return;
                }

                MaintainRetreat(target, toTarget, distance, plan == CombatPlan.LongRange || combatController.LastActionType == CombatActionType.Fireball, true);
                return;
            }
            if (ShouldDodge(distance, targetPressuring, plan, targetLong) && TryDodge(toTarget)) { if (targetLong) TryImmediateRangedCounter(target, distance, plan); nextDecisionTime = Time.time + (targetLong ? 0.04f : 0.12f); return; }
            if (Time.time < nextDecisionTime) { MaintainPositioning(target, toTarget, distance, targetPressuring, plan, assessing); return; }

            nextDecisionTime = Time.time + (targetPressuring || plan == CombatPlan.CloseRange ? 0.02f : 0.05f);
            if (TryUseBestAttack(target, distance, targetPressuring, plan, assessing)) { movementController?.SetMoveInput(Vector2.zero, false); return; }
            MaintainPositioning(target, toTarget, distance, targetPressuring, plan, assessing);
        }

        private void CacheTarget(MonsterStats target) { if (cachedTargetStats == target && cachedTargetCombatController != null) return; cachedTargetStats = target; cachedTargetCombatController = target != null ? target.GetComponent<CombatController>() : null; }
        private void UpdateEngagement(MonsterStats target) { if (currentTarget == target) return; currentTarget = target; engagementStartTime = Time.time; nextAssessmentFireballTime = Time.time + 0.35f; retreatUntilTime = 0f; lastHandledAttackTime = float.NegativeInfinity; cachedRetreatDirection = Vector2.zero; nextRetreatRefreshTime = 0f; nextOrbitFlipTime = 0f; stuckTimer = 0f; orbitDirectionSign = Random.value > 0.5f ? 1f : -1f; ClearQueuedRetreatAfterAttack(); UpdatePassThroughTarget(null, false); }

        private bool IsAssessing(float distance, bool targetLong, bool targetShort)
        {
            if (combatController == null || targetLong || targetShort) return false;
            if (cachedTargetCombatController != null && cachedTargetCombatController.LastActionType != CombatActionType.None && cachedTargetCombatController.LastActionStartedTime >= engagementStartTime - 0.05f) return false;
            return Time.time - engagementStartTime <= openingAssessmentDuration && distance > combatController.GetAttackRange() * 1.55f;
        }

        private CombatPlan DeterminePlan(float distance, bool targetPressuring, bool targetLong, bool targetShort, bool assessing, bool targetLongExhausted)
        {
            if (combatController == null || monsterStats == null) return CombatPlan.CloseRange;
            float meleeRange = combatController.GetAttackRange();
            float meleeCost = combatController.GetBasicAttackEnergyCost();
            float fireballRange = combatController.GetFireballRange();
            float fireballCost = combatController.GetFireballEnergyCost();
            bool canFireball = fireballRange > 0f && fireballCost > 0f && monsterStats.HasEnoughEnergy(fireballCost);
            float rangedCommitBuffer = GetRangedCommitBuffer();
            if (targetShort || targetPressuring || distance <= Mathf.Max(meleeRange * 2.25f, rangedStrategyMinDistance * 0.95f) || !canFireball || targetLongExhausted) return CombatPlan.CloseRange;
            if (assessing) return CombatPlan.LongRange;
            if (targetLong && distance >= Mathf.Max(meleeRange * 1.15f, rangedStrategyMinDistance * 0.72f)) return CombatPlan.LongRange;
            if (distance >= Mathf.Max(rangedStrategyMinDistance * 0.9f, meleeRange * 1.85f) && monsterStats.CurrentEnergy >= fireballCost + rangedCommitBuffer) return CombatPlan.LongRange;
            if (distance >= fireballRange * 0.64f) return CombatPlan.LongRange;
            return monsterStats.CurrentEnergy >= fireballCost + (rangedCommitBuffer * 0.5f) && distance >= meleeRange * 1.9f ? CombatPlan.LongRange : CombatPlan.CloseRange;
        }

        private bool TryUseBestAttack(MonsterStats target, float distance, bool targetPressuring, CombatPlan plan, bool assessing)
        {
            if (combatController == null || monsterStats == null || recoveringEnergy) return false;
            float meleeRange = combatController.GetAttackRange();
            float reliableMeleeDistance = GetReliableDashMeleeDistance(targetPressuring);
            float fireballRange = combatController.GetFireballRange();
            float fireballCost = combatController.GetFireballEnergyCost();
            float comfortableFireballMinRange = GetComfortableFireballMinRange();
            float comfortableFireballMaxRange = GetComfortableFireballMaxRange();
            if (plan == CombatPlan.CloseRange)
            {
                if (distance <= reliableMeleeDistance && combatController.TryAttack(target)) return true;
                bool usefulFireball = fireballRange > 0f &&
                                      distance >= comfortableFireballMinRange &&
                                      distance <= comfortableFireballMaxRange &&
                                      !targetPressuring &&
                                      monsterStats.CurrentEnergy >= fireballCost + Mathf.Min(GetRangedCommitBuffer(), 10f) + closeRangeFireballSpareEnergy;
                return usefulFireball && combatController.TryFireballAttack(target);
            }

            bool fireballWindow = fireballRange > 0f &&
                                  distance >= comfortableFireballMinRange &&
                                  distance <= comfortableFireballMaxRange;
            if (assessing) fireballWindow = fireballWindow && distance >= Mathf.Max(fireballComfortRange + 0.35f, comfortableFireballMinRange) && Time.time >= nextAssessmentFireballTime;
            if (fireballWindow && combatController.TryFireballAttack(target)) { if (assessing) nextAssessmentFireballTime = Time.time + openingFireballInterval; return true; }
            return distance <= GetReliableDashMeleeDistance(false) && combatController.TryAttack(target);
        }

        private void MaintainPositioning(MonsterStats target, Vector2 toTarget, float distance, bool targetPressuring, CombatPlan plan, bool assessing)
        {
            if (movementController == null || combatController == null) return;
            float meleeRange = combatController.GetAttackRange();
            float fireballRange = combatController.GetFireballRange();
            Vector2 dir = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : Vector2.zero;
            Vector2 orbit = Orbit(dir);
            if (plan == CombatPlan.CloseRange || fireballRange <= 0f || !monsterStats.HasEnoughEnergy(combatController.GetFireballEnergyCost()))
            {
                float reliableMeleeDistance = GetReliableDashMeleeDistance(targetPressuring);
                bool canAffordMelee = monsterStats.HasEnoughEnergy(combatController.GetBasicAttackEnergyCost());
                bool recentlyUsedMelee = combatController.LastActionType == CombatActionType.BasicAttack &&
                                         Time.time - combatController.LastActionStartedTime <= hitAndRunRetreatDuration * 1.5f;

                if (!canAffordMelee || distance <= meleeRange * 1.08f || recentlyUsedMelee)
                {
                    MaintainRetreat(target, toTarget, distance, true, true);
                    return;
                }

                if (combatController.IsBasicAttackOnCooldown)
                {
                    if (monsterStats.HasEnoughEnergy(combatController.GetFireballEnergyCost()) &&
                        distance >= Mathf.Max(meleeRange * 1.85f, fireballComfortRange * 0.78f)) 
                    {
                        movementController.SetMoveInput((orbit * 1.08f + dir * 0.34f).normalized, false);
                        return;
                    }

                    MaintainRetreat(target, toTarget, distance, true, true);
                    return;
                }

                if (distance > reliableMeleeDistance * 1.5f)
                {
                    movementController.SetMoveInput((dir * 0.95f + orbit * 0.35f).normalized);
                    return;
                }

                movementController.SetMoveInput((dir * 0.84f + orbit * 0.48f).normalized, false);
                return;
            }

            float preferred = Mathf.Clamp(assessing ? fireballComfortRange + 0.85f : fireballComfortRange, meleeRange + 0.8f, fireballRange - 0.18f);
            if (distance < preferred - 0.15f || IsStalled()) { MaintainRetreat(target, toTarget, distance, true, false); return; }
            if (distance <= fireballRange + strafeRangePadding)
            {
                float forward = distance > preferred + 0.35f ? 0.76f : 0.28f;
                if (assessing) forward *= 0.7f;
                if (targetPressuring) forward *= 0.85f;
                movementController.SetMoveInput((orbit * (assessing ? 1.55f : 1.28f) + dir * forward).normalized, false);
                return;
            }

            if (distance <= chaseRange * 1.2f)
            {
                movementController.SetMoveInput((dir * 0.86f + orbit * 0.58f).normalized, false);
                return;
            }

            movementController.SetMoveInput(Vector2.zero, false);
        }

        private void MaintainRetreat(MonsterStats target, Vector2 toTarget, float distance, bool wide, bool allowPassThrough)
        {
            if (movementController == null) return;
            movementController.SetMoveInput(ResolveRetreatDirection(target, toTarget, distance, wide, allowPassThrough), false);
        }

        private bool TryRetreatDashMelee(MonsterStats target, Vector2 toTarget, float distance)
        {
            if (combatController == null || monsterStats == null || target == null)
            {
                return false;
            }

            float meleeRange = combatController.GetAttackRange();
            float maxStartDistance = meleeRange * 1.04f;
            if (distance > maxStartDistance ||
                !monsterStats.HasEnoughEnergy(combatController.GetBasicAttackEnergyCost()) ||
                !TryGetRetreatDashPunishDirection(target, toTarget, out Vector2 attackDirection))
            {
                return false;
            }

            combatController.QueueActionFollowThrough(CombatActionType.BasicAttack, attackDirection, retreatMeleeFollowThroughDistance, retreatMeleeFollowThroughDuration);
            QueueRetreatAfterAttack(
                CombatActionType.BasicAttack,
                attackDirection,
                retreatMeleeFollowThroughDuration + 0.42f,
                2.4f);
            if (combatController.TryAttack(target, attackDirection))
            {
                return true;
            }

            ClearQueuedRetreatAfterAttack();
            combatController.ClearQueuedFollowThrough();
            return false;
        }

        private bool TryRetreatFireballPunish(MonsterStats target, Vector2 toTarget, float distance)
        {
            if (combatController == null || monsterStats == null || target == null)
            {
                return false;
            }

            float meleeRange = combatController.GetAttackRange();
            float fireballRange = combatController.GetFireballRange();
            float comfortableFireballMinRange = GetComfortableFireballMinRange();
            float maxPunishDistance = GetComfortableFireballMaxRange();
            if (fireballRange <= 0f ||
                distance <= Mathf.Max(meleeRange * 1.08f, comfortableFireballMinRange) ||
                distance > maxPunishDistance ||
                !monsterStats.HasEnoughEnergy(combatController.GetFireballEnergyCost()) ||
                !TryGetRetreatFireballPunishDirection(target, toTarget, out Vector2 attackDirection))
            {
                return false;
            }

            Vector2 escapeDirection = (Orbit(attackDirection) * 0.88f + (-attackDirection * 0.52f)).normalized;
            QueueRetreatAfterAttack(
                CombatActionType.Fireball,
                escapeDirection,
                0.7f,
                1.55f);

            if (combatController.TryFireballAttack(target, attackDirection))
            {
                return true;
            }

            ClearQueuedRetreatAfterAttack();
            return false;
        }

        private float GetMeleeReserve()
        {
            float meleeCost = combatController != null ? combatController.GetBasicAttackEnergyCost() : 0f;
            return meleeCost * Mathf.Max(0.35f, reservedMeleeChainCount * 0.32f);
        }

        private float GetReliableDashMeleeDistance(bool targetPressuring)
        {
            if (combatController == null)
            {
                return 0f;
            }

            float meleeRange = combatController.GetAttackRange();
            float dashDistance = combatController.GetAttackDashDistance();
            float dashContribution = dashDistance * (targetPressuring ? 0.42f : 0.34f);
            return Mathf.Max(meleeRange * 1.05f, meleeRange + dashContribution);
        }

        private float GetComfortableFireballMinRange()
        {
            if (combatController == null)
            {
                return 0f;
            }

            float meleeRange = combatController.GetAttackRange();
            float fireballRange = combatController.GetFireballRange();
            float minRange = Mathf.Max(meleeRange * 1.45f, Mathf.Max(rangedStrategyMinDistance * 0.95f, fireballComfortRange * 0.82f));
            return Mathf.Min(minRange, fireballRange * 0.78f);
        }

        private float GetComfortableFireballMaxRange()
        {
            if (combatController == null)
            {
                return 0f;
            }

            float fireballRange = combatController.GetFireballRange();
            float preferredMax = Mathf.Min(fireballRange * 0.86f, fireballComfortRange + 1.35f);
            return Mathf.Max(GetComfortableFireballMinRange() + 0.35f, preferredMax);
        }

        private float GetRangedCommitBuffer()
        {
            float meleeCost = combatController != null ? combatController.GetBasicAttackEnergyCost() : 0f;
            return Mathf.Min(12f, Mathf.Max(6f, meleeCost * 0.25f));
        }

        private float RecoveryExitEnergy()
        {
            float melee = combatController != null ? combatController.GetBasicAttackEnergyCost() : 0f;
            float fireball = combatController != null ? combatController.GetFireballEnergyCost() : 0f;
            float meleeReengage = melee + Mathf.Min(10f, Mathf.Max(4f, melee * 0.2f));
            float fireballReengage = fireball > 0f
                ? fireball + Mathf.Min(8f, Mathf.Max(4f, fireball * 0.12f))
                : float.MaxValue;
            return Mathf.Max(recoveryEnergyThreshold, Mathf.Min(meleeReengage, fireballReengage));
        }
        private void UpdateRecoveryState(Vector2 toTarget, float distance) { if (monsterStats == null || combatController == null) { recoveringEnergy = false; return; } if (recoveringEnergy) { if (monsterStats.CurrentEnergy >= RecoveryExitEnergy()) recoveringEnergy = false; return; } if (distance <= combatController.GetAttackRange() * lowEnergyRetreatRangeMultiplier && monsterStats.CurrentEnergy <= exhaustedEnergyThreshold && HasRetreatPath(toTarget, distance, true)) { recoveringEnergy = true; cachedRetreatDirection = Vector2.zero; nextRetreatRefreshTime = 0f; stuckTimer = 0f; } }
        private void UpdateRetreatState()
        {
            if (combatController == null ||
                combatController.LastActionType == CombatActionType.None ||
                combatController.LastActionStartedTime <= lastHandledAttackTime + 0.0001f)
            {
                return;
            }

            lastHandledAttackTime = combatController.LastActionStartedTime;
            float retreatDuration = hitAndRunRetreatDuration * (combatController.LastActionType == CombatActionType.BasicAttack ? 1.9f : 0.95f);
            if (queuedRetreatActionType == combatController.LastActionType)
            {
                retreatDuration = Mathf.Max(retreatDuration, hitAndRunRetreatDuration * Mathf.Max(1f, queuedRetreatDurationMultiplier));
                cachedRetreatDirection = queuedRetreatDirection;
                nextRetreatRefreshTime = Time.time + Mathf.Max(RetreatRefreshInterval, queuedRetreatHoldTime);
                ClearQueuedRetreatAfterAttack();
            }
            else
            {
                cachedRetreatDirection = Vector2.zero;
                nextRetreatRefreshTime = 0f;
            }

            retreatUntilTime = Time.time + retreatDuration;
            stuckTimer = 0f;
        }

        private bool HasRetreatPath(Vector2 toTarget, float distance, bool allowPassThrough) => ChooseRetreatDirection(cachedTargetStats, toTarget, distance, true, allowPassThrough, out float clearance).sqrMagnitude > 0.001f && clearance >= 0.45f;
        private Vector2 ResolveRetreatDirection(MonsterStats target, Vector2 toTarget, float distance, bool wide, bool allowPassThrough) { if (cachedRetreatDirection.sqrMagnitude <= 0.001f || Time.time >= nextRetreatRefreshTime || IsStalled()) { cachedRetreatDirection = ChooseRetreatDirection(target, toTarget, distance, wide, allowPassThrough, out _); nextRetreatRefreshTime = Time.time + RetreatRefreshInterval; stuckTimer = 0f; } return cachedRetreatDirection.sqrMagnitude > 0.001f ? cachedRetreatDirection : (toTarget.sqrMagnitude > 0.001f ? -toTarget.normalized : Vector2.left); }
        private Vector2 ChooseRetreatDirection(MonsterStats target, Vector2 toTarget, float distance, bool wide, bool allowPassThrough, out float bestClearance)
        {
            Vector2 dir = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : Vector2.right;
            Vector2 orbit = Orbit(dir);
            Vector2 back = -dir;
            Vector2 targetLook = TargetAttackDirection(target, dir);
            Vector2 oppositeOrbit = -orbit;
            retreatCandidates[0] = (back + orbit).normalized;
            retreatCandidates[1] = back;
            retreatCandidates[2] = orbit;
            retreatCandidates[3] = (back + (orbit * 0.4f)).normalized;
            retreatCandidates[4] = (back + oppositeOrbit).normalized;
            retreatCandidates[5] = (dir + orbit * 1.15f).normalized;
            retreatCandidates[6] = (-targetLook + orbit * 0.6f).normalized;
            retreatCandidates[7] = oppositeOrbit;
            float probe = Mathf.Max(retreatProbeDistance, Mathf.Min(distance + 0.4f, fireballComfortRange + 0.8f));
            Vector2 currentMove = movementController != null && movementController.MoveInput.sqrMagnitude > 0.001f ? movementController.MoveInput.normalized : Vector2.zero;
            float bestScore = float.NegativeInfinity; bestClearance = 0f; Vector2 best = back;
            for (int i = 0; i < retreatCandidates.Length; i++)
            {
                Vector2 c = retreatCandidates[i]; if (c.sqrMagnitude <= 0.001f) continue;
                float clearance = ClearanceScore(c, probe, target, allowPassThrough);
                Vector2 future = (-toTarget) + (c * Mathf.Max(probe, 1f));
                float lineSafety = targetLook.sqrMagnitude > 0.001f && future.sqrMagnitude > 0.001f ? Mathf.InverseLerp(1f, -1f, Vector2.Dot(future.normalized, targetLook.normalized)) : 0.5f;
                float orbitAlignment = Mathf.Max(0f, Vector2.Dot(c, orbit));
                float sameMoveBonus = currentMove.sqrMagnitude > 0.001f ? Mathf.Max(0f, Vector2.Dot(c, currentMove)) * 0.75f : 0f;
                float reversePenalty = currentMove.sqrMagnitude > 0.001f ? Mathf.Max(0f, -Vector2.Dot(c, currentMove)) * 1.2f : 0f;
                float score = clearance * 2.8f + lineSafety * retreatAttackLineAvoidanceWeight + Mathf.Max(0f, Vector2.Dot(c, back)) * 0.7f + (wide ? orbitAlignment * 0.6f : 0f) + sameMoveBonus - reversePenalty - (allowPassThrough ? 0f : Mathf.Max(0f, Vector2.Dot(c, dir)) * 0.65f);
                if (clearance < 0.15f) score -= 4f;
                if (score > bestScore) { bestScore = score; bestClearance = clearance; best = c; }
            }
            return best.normalized;
        }

        private float ClearanceScore(Vector2 dir, float probe, MonsterStats target, bool allowPassThrough)
        {
            if (dir.sqrMagnitude <= 0.001f) return 0f;
            int hitCount = Physics2D.RaycastNonAlloc(transform.position, dir.normalized, retreatProbeHits, probe);
            float nearest = probe;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = retreatProbeHits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                Transform t = hit.collider.transform;
                if (t == transform || t.IsChildOf(transform)) continue;
                if (allowPassThrough && target != null && (t == target.transform || t.IsChildOf(target.transform))) continue;
                nearest = Mathf.Min(nearest, Mathf.Max(0f, hit.distance));
            }
            return Mathf.Clamp01(nearest / probe);
        }

        private Vector2 TargetAttackDirection(MonsterStats target, Vector2 fallback) { MovementController m = target != null ? target.GetComponent<MovementController>() : null; return m != null && m.AimDirection.sqrMagnitude > 0.001f ? m.AimDirection.normalized : fallback; }
        private Vector2 Orbit(Vector2 dir) { Vector2 orbit = dir.sqrMagnitude > 0.001f ? new Vector2(-dir.y, dir.x).normalized : Vector2.right; return orbit * orbitDirectionSign; }
        private bool IsStalled()
        {
            if (!hasPreviousPosition || movementController == null || movementController.MoveInput.sqrMagnitude <= 0.001f) { stuckTimer = Mathf.Max(0f, stuckTimer - Time.deltaTime * 4f); return false; }
            if (((Vector2)transform.position - previousPosition).magnitude <= corneredMovementThreshold) stuckTimer += Time.deltaTime; else stuckTimer = Mathf.Max(0f, stuckTimer - Time.deltaTime * 3f);
            bool stalled = stuckTimer >= corneredStuckDuration;
            if (stalled && Time.time >= nextOrbitFlipTime)
            {
                orbitDirectionSign *= -1f;
                nextOrbitFlipTime = Time.time + 0.9f;
                cachedRetreatDirection = Vector2.zero;
                nextRetreatRefreshTime = 0f;
            }

            return stalled;
        }

        private bool IsTargetOnRetreatFireballLine(Vector2 toTarget)
        {
            if (cachedTargetStats == null)
            {
                return false;
            }

            MovementController targetMovement = cachedTargetStats.GetComponent<MovementController>();
            if (targetMovement == null || !targetMovement.IsMoving || toTarget.sqrMagnitude <= 0.001f)
            {
                return false;
            }

            Vector2 attackDirection = toTarget.normalized;
            Vector2 targetMoveDirection = targetMovement.MoveInput.normalized;
            float chaseAlignment = Vector2.Dot(targetMoveDirection, -attackDirection);
            float lateralAmount = Mathf.Abs(Vector2.Dot(targetMoveDirection, Orbit(attackDirection)));
            return chaseAlignment >= RetreatFireballChaseLineThreshold && lateralAmount <= RetreatFireballLateralThreshold;
        }

        private bool TryGetRetreatDashPunishDirection(MonsterStats target, Vector2 toTarget, out Vector2 attackDirection)
        {
            attackDirection = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : movementController != null ? movementController.LookDirection : Vector2.right;
            if (combatController == null || monsterStats == null || monsterStats.Definition == null || target == null)
            {
                return false;
            }

            BasicAttackData attack = monsterStats.Definition.BasicAttack;
            if (attack == null || toTarget.sqrMagnitude <= 0.001f)
            {
                return false;
            }

            Vector2 targetVelocity = GetPredictedTargetVelocity(target);
            Vector2 currentDirection = toTarget.normalized;
            if (targetVelocity.sqrMagnitude > 0.001f)
            {
                Vector2 targetMoveDirection = targetVelocity.normalized;
                float chaseAlignment = Vector2.Dot(targetMoveDirection, -currentDirection);
                float lateralAmount = Mathf.Abs(Vector2.Dot(targetMoveDirection, Orbit(currentDirection)));
                if (chaseAlignment < RetreatDashChaseAlignmentThreshold || lateralAmount > RetreatDashLateralThreshold)
                {
                    return false;
                }
            }

            float impactTime = attack.Windup;
            float dashDuration = combatController.GetAttackDashDuration();
            float dashProgress = dashDuration > 0.001f ? Mathf.Clamp01(impactTime / dashDuration) : 1f;
            Vector2 predictedTarget = (Vector2)target.transform.position + (targetVelocity * impactTime);
            attackDirection = (predictedTarget - (Vector2)transform.position).sqrMagnitude > 0.001f
                ? (predictedTarget - (Vector2)transform.position).normalized
                : currentDirection;
            Vector2 predictedSelf = (Vector2)transform.position + (attackDirection * combatController.GetAttackDashDistance() * dashProgress);
            return Vector2.Distance(predictedSelf, predictedTarget) <= attack.Range + RetreatDashPredictionSlack;
        }

        private bool TryGetRetreatFireballPunishDirection(MonsterStats target, Vector2 toTarget, out Vector2 attackDirection)
        {
            attackDirection = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : movementController != null ? movementController.LookDirection : Vector2.right;
            if (combatController == null || monsterStats == null || monsterStats.Definition == null || target == null)
            {
                return false;
            }

            FireballAttackData fireball = monsterStats.Definition.FireballAttack;
            if (fireball == null || !fireball.IsConfigured || !IsTargetOnRetreatFireballLine(toTarget) || toTarget.sqrMagnitude <= 0.001f)
            {
                return false;
            }

            Vector2 targetVelocity = GetPredictedTargetVelocity(target);
            Vector2 shooterPosition = transform.position;
            Vector2 currentDirection = toTarget.normalized;
            Vector2 predictedTargetAtLaunch = (Vector2)target.transform.position + (targetVelocity * fireball.Windup);
            attackDirection = (predictedTargetAtLaunch - shooterPosition).sqrMagnitude > 0.001f
                ? (predictedTargetAtLaunch - shooterPosition).normalized
                : currentDirection;

            Vector2 spawnPosition = shooterPosition + (attackDirection * combatController.GetFireballSpawnOffset());
            Vector2 relativeAtLaunch = predictedTargetAtLaunch - spawnPosition;
            float forwardAtLaunch = Vector2.Dot(relativeAtLaunch, attackDirection);
            if (forwardAtLaunch <= 0.08f || forwardAtLaunch > fireball.Range)
            {
                return false;
            }

            float travelTime = forwardAtLaunch / fireball.ProjectileSpeed;
            Vector2 predictedTargetAtImpact = predictedTargetAtLaunch + (targetVelocity * travelTime);
            Vector2 relativeAtImpact = predictedTargetAtImpact - spawnPosition;
            float forwardAtImpact = Vector2.Dot(relativeAtImpact, attackDirection);
            float lateralAtImpact = Mathf.Abs(Vector2.Dot(relativeAtImpact, Orbit(attackDirection)));
            float allowableLateral = (fireball.ProjectileRadius * 1.75f) + RetreatFireballPredictionSlack;
            return forwardAtImpact > 0.08f &&
                   forwardAtImpact <= fireball.Range &&
                   lateralAtImpact <= allowableLateral;
        }

        private Vector2 GetPredictedTargetVelocity(MonsterStats target)
        {
            if (target == null || target.Definition == null)
            {
                return Vector2.zero;
            }

            CombatController targetCombat = target == cachedTargetStats ? cachedTargetCombatController : target.GetComponent<CombatController>();
            if (targetCombat != null && targetCombat.IsAttacking)
            {
                return Vector2.zero;
            }

            MovementController targetMovement = target.GetComponent<MovementController>();
            if (targetMovement == null || !targetMovement.IsMoving)
            {
                return Vector2.zero;
            }

            return targetMovement.MoveInput.normalized * target.Definition.MoveSpeed;
        }

        private void QueueRetreatAfterAttack(CombatActionType actionType, Vector2 direction, float holdTime, float durationMultiplier)
        {
            queuedRetreatActionType = actionType;
            queuedRetreatDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.zero;
            queuedRetreatHoldTime = Mathf.Max(0f, holdTime);
            queuedRetreatDurationMultiplier = Mathf.Max(1f, durationMultiplier);
        }

        private void ClearQueuedRetreatAfterAttack()
        {
            queuedRetreatActionType = CombatActionType.None;
            queuedRetreatDirection = Vector2.zero;
            queuedRetreatHoldTime = 0f;
            queuedRetreatDurationMultiplier = 0f;
        }

        private bool ShouldDodge(float distance, bool targetPressuring, CombatPlan plan, bool targetLong)
        {
            if (monsterStats == null || movementController == null || cachedTargetCombatController == null || combatController == null || Time.time < nextDodgeTime || distance > chaseRange || !monsterStats.HasEnoughEnergy(dodgeEnergyCost) || recoveringEnergy) return false;
            if (targetLong && distance >= combatController.GetAttackRange() * 1.1f && cachedTargetCombatController.IsAttacking && monsterStats.HasEnoughEnergy(dodgeEnergyCost + Mathf.Min(combatController.GetFireballEnergyCost(), 6f))) return true;
            if (plan == CombatPlan.CloseRange && distance <= combatController.GetAttackRange() * 2.1f) return false;
            if (monsterStats.CurrentEnergy < dodgeEnergyCost + Mathf.Min(GetMeleeReserve(), combatController.GetBasicAttackEnergyCost() * 2f) || !cachedTargetCombatController.IsAttacking) return false;
            return Random.value <= (targetPressuring ? dodgeChanceWhenPressured * 0.12f : dodgeChanceWhenPressured * 0.75f);
        }

        private bool TryImmediateRangedCounter(MonsterStats target, float distance, CombatPlan plan) { if (combatController == null || monsterStats == null || recoveringEnergy || plan != CombatPlan.LongRange) return false; float fireballRange = combatController.GetFireballRange(); return fireballRange > 0f && distance >= GetComfortableFireballMinRange() && distance <= GetComfortableFireballMaxRange() && combatController.TryFireballAttack(target); }
        private bool TargetCanSustainLongRange() { float cost = cachedTargetCombatController != null ? cachedTargetCombatController.GetFireballEnergyCost() : 0f; return cachedTargetStats != null && cost > 0f && cachedTargetStats.HasEnoughEnergy(cost); }
        private bool ShouldEvadeStationaryLongRangeSpam(float distance, bool targetLong, bool targetHasEnergy) { if (cachedTargetStats == null || combatController == null || recoveringEnergy) return false; MovementController targetMove = cachedTargetStats.GetComponent<MovementController>(); return (targetMove == null || !targetMove.IsMoving) && targetLong && targetHasEnergy && distance >= Mathf.Max(combatController.GetAttackRange() * 1.45f, rangedStrategyMinDistance * 0.8f); }
        private bool CanDodgeSpam(float distance) => monsterStats != null && combatController != null && Time.time >= nextDodgeTime && monsterStats.HasEnoughEnergy(dodgeEnergyCost) && distance >= combatController.GetAttackRange() * 1.15f;
        private bool IsTargetUsingLongRange(float distance) => cachedTargetCombatController != null && combatController != null && (cachedTargetCombatController.CurrentActionType == CombatActionType.Fireball || (cachedTargetCombatController.LastActionType == CombatActionType.Fireball && Time.time - cachedTargetCombatController.LastActionStartedTime <= AttackStyleReactionWindow && distance >= Mathf.Max(combatController.GetAttackRange() * 1.15f, rangedStrategyMinDistance * 0.7f)));
        private bool IsTargetUsingShortRange(float distance) => cachedTargetCombatController != null && combatController != null && (cachedTargetCombatController.CurrentActionType == CombatActionType.BasicAttack || (cachedTargetCombatController.LastActionType == CombatActionType.BasicAttack && Time.time - cachedTargetCombatController.LastActionStartedTime <= ShortRangeCommitWindow && distance <= combatController.GetAttackRange() * 3f));
        private bool IsTargetPressuring(Vector2 toTarget, float distance) { if (distance > chaseRange || cachedTargetStats == null) return false; MovementController targetMove = cachedTargetStats.GetComponent<MovementController>(); return targetMove != null && targetMove.IsMoving && Vector2.Dot(targetMove.MoveInput.normalized, (-toTarget).normalized) >= 0.4f; }
        private bool TryDodge(Vector2 toTarget, float cooldownOverride = -1f) { if (monsterStats == null || movementController == null || toTarget.sqrMagnitude <= 0.001f || !monsterStats.TrySpendEnergy(dodgeEnergyCost)) return false; Vector2 lateral = new Vector2(-toTarget.y, toTarget.x).normalized; if (Random.value > 0.5f) lateral *= -1f; movementController.ApplyExternalMotion((lateral + (-toTarget.normalized * 0.35f)).normalized, dodgeDistance, dodgeDuration, true, false); nextDodgeTime = Time.time + (cooldownOverride >= 0f ? cooldownOverride : dodgeCooldown); return true; }

        private void UpdatePassThroughTarget(MonsterStats target, bool enabled)
        {
            if (monsterStats == null) { passThroughTarget = null; return; }
            if (passThroughTarget != null && (passThroughTarget != target || !enabled)) { monsterStats.SetPassThroughOpponent(passThroughTarget, false); passThroughTarget = null; }
            if (!enabled || target == null || passThroughTarget == target) return;
            monsterStats.SetPassThroughOpponent(target, true);
            passThroughTarget = target;
        }

        private void ResetTransientState()
        {
            recoveringEnergy = false;
            retreatUntilTime = 0f;
            lastHandledAttackTime = float.NegativeInfinity;
            cachedRetreatDirection = Vector2.zero;
            nextRetreatRefreshTime = 0f;
            nextOrbitFlipTime = 0f;
            stuckTimer = 0f;
            ClearQueuedRetreatAfterAttack();
            UpdatePassThroughTarget(null, false);
        }
    }
}
