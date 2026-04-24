using Nebulamon.Data;
using UnityEngine;

namespace Nebulamon.Combat
{
    [System.Serializable]
    public sealed class MonsterRuntimeState
    {
        public MonsterRuntimeState(MonsterDefinition definition)
        {
            Definition = definition;
            CurrentHealth = definition != null ? definition.MaxHealth : 0;
            CurrentEnergy = definition != null ? definition.MaxEnergy : 0f;
        }

        public MonsterDefinition Definition { get; }
        public int CurrentHealth { get; private set; }
        public float CurrentEnergy { get; private set; }
        public bool IsDefeated => CurrentHealth <= 0;

        public void FullHeal()
        {
            if (Definition == null)
            {
                CurrentHealth = 0;
                CurrentEnergy = 0f;
                return;
            }

            CurrentHealth = Definition.MaxHealth;
            CurrentEnergy = Definition.MaxEnergy;
        }

        public int Heal(int amount)
        {
            if (Definition == null || IsDefeated || amount <= 0)
            {
                return 0;
            }

            int previousHealth = CurrentHealth;
            CurrentHealth = Mathf.Min(CurrentHealth + amount, Definition.MaxHealth);
            return CurrentHealth - previousHealth;
        }

        public int TakeDamage(int amount)
        {
            if (Definition == null || IsDefeated || amount <= 0)
            {
                return 0;
            }

            int previousHealth = CurrentHealth;
            CurrentHealth = Mathf.Max(CurrentHealth - amount, 0);
            return previousHealth - CurrentHealth;
        }

        public float RestoreEnergy(float amount)
        {
            if (Definition == null || IsDefeated || amount <= 0f)
            {
                return 0f;
            }

            float previousEnergy = CurrentEnergy;
            CurrentEnergy = Mathf.Min(CurrentEnergy + amount, Definition.MaxEnergy);
            return CurrentEnergy - previousEnergy;
        }

        public bool ConsumeEnergy(float amount)
        {
            if (Definition == null || IsDefeated || amount < 0f)
            {
                return false;
            }

            if (CurrentEnergy + 0.001f < amount)
            {
                return false;
            }

            CurrentEnergy = Mathf.Max(CurrentEnergy - amount, 0f);
            return true;
        }
    }
}
