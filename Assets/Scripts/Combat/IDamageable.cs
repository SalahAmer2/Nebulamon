using UnityEngine;

namespace Nebulamon.Combat
{
    public interface IDamageable
    {
        Transform Transform { get; }
        TeamAlignment Team { get; }
        bool IsAlive { get; }
        void ReceiveDamage(int amount, MonsterStats source);
    }
}
