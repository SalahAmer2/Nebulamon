using System;
using System.Collections.Generic;
using Nebulamon.Data;
using UnityEngine;

namespace Nebulamon.Combat
{
    public sealed class MonsterStats : MonoBehaviour, IDamageable
    {
        private static readonly HashSet<MonsterStats> RegisteredStats = new HashSet<MonsterStats>();

        [SerializeField] private MonsterDefinition defaultDefinition;
        [SerializeField] private TeamAlignment team = TeamAlignment.Neutral;
        [SerializeField] private bool initializeFromDefaultDefinition = true;
        [SerializeField] [Min(0f)] private float defaultKnockbackDistance = 0.45f;
        [SerializeField] [Min(0.01f)] private float defaultKnockbackDuration = 0.34f;
        [SerializeField] [Min(0.02f)] private float energyRegenTickInterval = 0.1f;

        private MonsterRuntimeState runtimeState;
        private MonsterDefinition boundDefinition;
        private Player.MovementController movementController;
        private float pendingEnergyRegenTime;
        private float knockbackRemainingTime;
        private readonly HashSet<MonsterStats> passThroughOpponents = new HashSet<MonsterStats>();

        public static event Action RegistryChanged;
        public event Action<MonsterStats, int, int> HealthChanged;
        public event Action<MonsterStats, float, float> EnergyChanged;
        public event Action<MonsterStats> Defeated;
        public event Action<MonsterStats, MonsterRuntimeState> RuntimeStateBound;

        public Transform Transform => transform;
        public TeamAlignment Team => team;
        public MonsterDefinition Definition => boundDefinition != null ? boundDefinition : defaultDefinition;
        public MonsterRuntimeState RuntimeState => runtimeState;
        public int CurrentHealth => runtimeState != null ? runtimeState.CurrentHealth : 0;
        public float CurrentEnergy => runtimeState != null ? runtimeState.CurrentEnergy : 0f;
        public int MaxHealth => Definition != null ? Definition.MaxHealth : 0;
        public float MaxEnergy => Definition != null ? Definition.MaxEnergy : 0f;
        public float EnergyRatio => MaxEnergy > 0f ? CurrentEnergy / MaxEnergy : 0f;
        public bool IsAlive => runtimeState != null && !runtimeState.IsDefeated;
        public bool IsInKnockback => knockbackRemainingTime > 0f;

        private void Awake()
        {
            movementController = GetComponent<Player.MovementController>();

            if (initializeFromDefaultDefinition && defaultDefinition != null && runtimeState == null)
            {
                BindRuntimeState(new MonsterRuntimeState(defaultDefinition), defaultDefinition);
            }
        }

        private void OnEnable()
        {
            RegisteredStats.Add(this);
            RefreshRegisteredCollisionIgnores();
            RegistryChanged?.Invoke();
        }

        private void OnDisable()
        {
            ClearPassThroughState();
            RegisteredStats.Remove(this);
            RefreshRegisteredCollisionIgnores();
            RegistryChanged?.Invoke();
        }

        private void OnDestroy()
        {
            ClearPassThroughState();
            RegisteredStats.Remove(this);
            RefreshRegisteredCollisionIgnores();
            RegistryChanged?.Invoke();
        }

        private void Update()
        {
            RegenerateEnergy();
            UpdateKnockbackState();
        }

        public static IReadOnlyCollection<MonsterStats> GetRegisteredStats()
        {
            return RegisteredStats;
        }

        public void BindRuntimeState(MonsterRuntimeState newRuntimeState, MonsterDefinition definitionOverride = null)
        {
            runtimeState = newRuntimeState;
            boundDefinition = definitionOverride != null ? definitionOverride : newRuntimeState != null ? newRuntimeState.Definition : null;
            pendingEnergyRegenTime = 0f;

            RuntimeStateBound?.Invoke(this, runtimeState);
            HealthChanged?.Invoke(this, CurrentHealth, MaxHealth);
            EnergyChanged?.Invoke(this, CurrentEnergy, MaxEnergy);

            if (!IsAlive && runtimeState != null)
            {
                Defeated?.Invoke(this);
            }
        }

        public void ReceiveDamage(int amount, MonsterStats source)
        {
            if (!IsAlive || IsInKnockback)
            {
                return;
            }

            runtimeState.TakeDamage(amount);
            HealthChanged?.Invoke(this, CurrentHealth, MaxHealth);

            if (!IsAlive)
            {
                Defeated?.Invoke(this);
            }
        }

        public void ApplyKnockback(Vector2 direction, float distance = -1f, float duration = -1f)
        {
            if (movementController == null || direction.sqrMagnitude <= 0.001f)
            {
                return;
            }

            float resolvedDistance = distance >= 0f ? distance : defaultKnockbackDistance;
            float resolvedDuration = duration > 0f ? duration : defaultKnockbackDuration;
            if (resolvedDistance <= 0f || resolvedDuration <= 0f)
            {
                return;
            }

            bool wasInKnockback = IsInKnockback;
            knockbackRemainingTime = Mathf.Max(knockbackRemainingTime, resolvedDuration);
            if (!wasInKnockback)
            {
                BeginKnockbackIntangibility();
            }

            movementController.ApplyExternalMotion(direction, resolvedDistance, resolvedDuration, suppressInput: true, updateFacing: false);
        }

        public void SetPassThroughOpponent(MonsterStats opponent, bool enabled)
        {
            if (opponent == null || opponent == this)
            {
                return;
            }

            if (enabled)
            {
                passThroughOpponents.Add(opponent);
            }
            else
            {
                passThroughOpponents.Remove(opponent);
            }

            RefreshRegisteredCollisionIgnores();
        }

        public bool HasEnoughEnergy(float amount)
        {
            return amount <= 0f || CurrentEnergy + 0.001f >= amount;
        }

        public bool TrySpendEnergy(float amount)
        {
            if (runtimeState == null)
            {
                return false;
            }

            if (amount <= 0f)
            {
                return true;
            }

            if (!runtimeState.ConsumeEnergy(amount))
            {
                return false;
            }

            EnergyChanged?.Invoke(this, CurrentEnergy, MaxEnergy);
            return true;
        }

        public void Heal(int amount)
        {
            if (runtimeState == null)
            {
                return;
            }

            runtimeState.Heal(amount);
            HealthChanged?.Invoke(this, CurrentHealth, MaxHealth);
        }

        public void FullHeal()
        {
            if (runtimeState == null)
            {
                return;
            }

            runtimeState.FullHeal();
            HealthChanged?.Invoke(this, CurrentHealth, MaxHealth);
            EnergyChanged?.Invoke(this, CurrentEnergy, MaxEnergy);
        }

        private void RegenerateEnergy()
        {
            if (runtimeState == null ||
                !IsAlive ||
                Definition == null ||
                Definition.EnergyRegenPerSecond <= 0f ||
                CurrentEnergy >= MaxEnergy)
            {
                pendingEnergyRegenTime = 0f;
                return;
            }

            pendingEnergyRegenTime += Time.deltaTime;
            if (pendingEnergyRegenTime < energyRegenTickInterval)
            {
                return;
            }

            float energyToRestore = Definition.EnergyRegenPerSecond * pendingEnergyRegenTime;
            pendingEnergyRegenTime = 0f;
            if (runtimeState.RestoreEnergy(energyToRestore) <= 0f)
            {
                return;
            }

            EnergyChanged?.Invoke(this, CurrentEnergy, MaxEnergy);
        }

        private void UpdateKnockbackState()
        {
            if (knockbackRemainingTime <= 0f)
            {
                return;
            }

            knockbackRemainingTime = Mathf.Max(0f, knockbackRemainingTime - Time.deltaTime);
            if (knockbackRemainingTime > 0f)
            {
                return;
            }

            EndKnockbackIntangibility();
        }

        private void BeginKnockbackIntangibility()
        {
            RefreshRegisteredCollisionIgnores();
        }

        private void EndKnockbackIntangibility()
        {
            knockbackRemainingTime = 0f;
            RefreshRegisteredCollisionIgnores();
        }

        private void ClearPassThroughState()
        {
            passThroughOpponents.Clear();
            foreach (MonsterStats otherStats in RegisteredStats)
            {
                if (otherStats != null)
                {
                    otherStats.passThroughOpponents.Remove(this);
                }
            }
        }

        private bool ShouldIgnoreCollisionWith(MonsterStats other)
        {
            return other != null;
        }

        private static void RefreshRegisteredCollisionIgnores()
        {
            if (RegisteredStats.Count <= 1)
            {
                return;
            }

            MonsterStats[] stats = new MonsterStats[RegisteredStats.Count];
            RegisteredStats.CopyTo(stats);

            for (int leftIndex = 0; leftIndex < stats.Length; leftIndex++)
            {
                MonsterStats left = stats[leftIndex];
                if (left == null)
                {
                    continue;
                }

                Collider2D[] leftColliders = left.GetComponentsInChildren<Collider2D>(true);
                if (leftColliders == null || leftColliders.Length == 0)
                {
                    continue;
                }

                for (int rightIndex = leftIndex + 1; rightIndex < stats.Length; rightIndex++)
                {
                    MonsterStats right = stats[rightIndex];
                    if (right == null)
                    {
                        continue;
                    }

                    Collider2D[] rightColliders = right.GetComponentsInChildren<Collider2D>(true);
                    if (rightColliders == null || rightColliders.Length == 0)
                    {
                        continue;
                    }

                    bool shouldIgnore = left.ShouldIgnoreCollisionWith(right);
                    for (int leftColliderIndex = 0; leftColliderIndex < leftColliders.Length; leftColliderIndex++)
                    {
                        Collider2D leftCollider = leftColliders[leftColliderIndex];
                        if (leftCollider == null)
                        {
                            continue;
                        }

                        for (int rightColliderIndex = 0; rightColliderIndex < rightColliders.Length; rightColliderIndex++)
                        {
                            Collider2D rightCollider = rightColliders[rightColliderIndex];
                            if (rightCollider != null)
                            {
                                Physics2D.IgnoreCollision(leftCollider, rightCollider, shouldIgnore);
                            }
                        }
                    }
                }
            }
        }
    }
}
