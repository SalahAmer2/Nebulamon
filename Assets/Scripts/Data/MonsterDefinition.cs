using System;
using UnityEngine;

namespace Nebulamon.Data
{
    [CreateAssetMenu(menuName = "Nebulamon/Monster Definition", fileName = "MonsterDefinition")]
    public sealed class MonsterDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string monsterName = "New Monster";

        [Header("Stats")]
        [SerializeField] [Min(1)] private int maxHealth = 100;
        [SerializeField] [Min(0f)] private float maxEnergy = 100f;
        [SerializeField] [Min(0f)] private float energyRegenPerSecond = 16f;
        [SerializeField] [Min(0.1f)] private float moveSpeed = 4.5f;
        [SerializeField] private BasicAttackData basicAttack = new BasicAttackData();
        [SerializeField] private FireballAttackData fireballAttack = new FireballAttackData();
        [SerializeField] private MonsterAbilityDefinition[] abilities = Array.Empty<MonsterAbilityDefinition>();

        [Header("Sprites")]
        [SerializeField] private Sprite overworldSprite;
        [SerializeField] private Sprite portraitSprite;

        public string MonsterName => monsterName;
        public int MaxHealth => maxHealth;
        public float MaxEnergy => maxEnergy;
        public float EnergyRegenPerSecond => energyRegenPerSecond;
        public float MoveSpeed => moveSpeed;
        public BasicAttackData BasicAttack => basicAttack;
        public FireballAttackData FireballAttack => fireballAttack;
        public MonsterAbilityDefinition[] Abilities => abilities;
        public Sprite OverworldSprite => overworldSprite;
        public Sprite PortraitSprite => portraitSprite;
    }

    [Serializable]
    public sealed class BasicAttackData
    {
        [SerializeField] [Min(1)] private int damage = 12;
        [SerializeField] [Min(0.1f)] private float range = 1.25f;
        [SerializeField] [Min(0f)] private float windup = 0.08f;
        [SerializeField] [Min(0.1f)] private float cooldown = 0.6f;
        [SerializeField] [Min(0f)] private float energyCost = 50f;

        public int Damage => damage;
        public float Range => range;
        public float Windup => windup;
        public float Cooldown => cooldown;
        public float EnergyCost => energyCost;
    }

    [Serializable]
    public sealed class FireballAttackData
    {
        [SerializeField] [Min(1)] private int damage = 22;
        [SerializeField] [Min(0.5f)] private float range = 7f;
        [SerializeField] [Min(0.5f)] private float projectileSpeed = 7.5f;
        [SerializeField] [Min(0f)] private float windup = 0.12f;
        [SerializeField] [Min(0f)] private float cooldown = 0f;
        [SerializeField] [Min(0f)] private float energyCost = 60f;
        [SerializeField] private Sprite projectileSprite;
        [SerializeField] private RuntimeAnimatorController projectileAnimatorController;
        [SerializeField] private bool tintProjectileSprite;
        [SerializeField] [Min(0.1f)] private float projectileRadius = 0.18f;
        [SerializeField] [Min(0.1f)] private float projectileScale = 0.4f;
        [SerializeField] private Color projectileColor = new Color(1f, 0.46f, 0.12f, 1f);
        [SerializeField] [Min(0f)] private float impactKnockbackDistance = 0.28f;
        [SerializeField] [Min(0.01f)] private float impactKnockbackDuration = 0.26f;

        public int Damage => damage;
        public float Range => range;
        public float ProjectileSpeed => projectileSpeed;
        public float Windup => windup;
        public float Cooldown => cooldown;
        public float EnergyCost => energyCost;
        public Sprite ProjectileSprite => projectileSprite;
        public RuntimeAnimatorController ProjectileAnimatorController => projectileAnimatorController;
        public bool TintProjectileSprite => tintProjectileSprite;
        public float ProjectileRadius => projectileRadius;
        public float ProjectileScale => projectileScale;
        public Color ProjectileColor => projectileColor;
        public float ImpactKnockbackDistance => impactKnockbackDistance;
        public float ImpactKnockbackDuration => impactKnockbackDuration;
        public bool IsConfigured => damage > 0 && range > 0f && projectileSpeed > 0f;
    }
}
