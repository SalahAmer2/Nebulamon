using Nebulamon.Data;
using UnityEngine;

namespace Nebulamon.Combat
{
    public sealed class CombatProjectile : MonoBehaviour
    {
        private static readonly int LookXHash = Animator.StringToHash("LookX");
        private static readonly int LookYHash = Animator.StringToHash("LookY");

        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private CircleCollider2D hitbox;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;

        private MonsterStats owner;
        private Vector2 direction;
        private float speed;
        private float maxTravelDistance;
        private float knockbackDistance;
        private float knockbackDuration;
        private int damage;
        private float distanceTravelled;

        public static CombatProjectile Spawn(MonsterStats owner, Vector2 spawnPosition, Vector2 fireDirection, FireballAttackData fireballData)
        {
            if (owner == null || fireballData == null || !fireballData.IsConfigured || fireDirection.sqrMagnitude <= 0.001f)
            {
                return null;
            }

            var projectileObject = new GameObject($"{owner.Definition?.MonsterName ?? "Monster"}Fireball");
            projectileObject.transform.position = spawnPosition;
            projectileObject.transform.localScale = Vector3.one;

            var rb = projectileObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var hitbox = projectileObject.AddComponent<CircleCollider2D>();
            hitbox.isTrigger = true;
            hitbox.radius = fireballData.ProjectileRadius;

            var renderer = projectileObject.AddComponent<SpriteRenderer>();
            RuntimeAnimatorController projectileAnimatorController = fireballData.ProjectileAnimatorController;
            Sprite projectileSprite = fireballData.ProjectileSprite;
            if (projectileSprite == null && projectileAnimatorController == null && owner.Definition != null)
            {
                projectileSprite = owner.Definition.OverworldSprite != null
                    ? owner.Definition.OverworldSprite
                    : owner.Definition.PortraitSprite;
            }

            renderer.sprite = projectileSprite;
            renderer.color = Color.white;
            renderer.sortingOrder = 50;

            Animator animator = null;
            if (projectileAnimatorController != null)
            {
                animator = projectileObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = projectileAnimatorController;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.updateMode = AnimatorUpdateMode.Normal;
            }

            var projectile = projectileObject.AddComponent<CombatProjectile>();
            projectile.rb = rb;
            projectile.hitbox = hitbox;
            projectile.spriteRenderer = renderer;
            projectile.animator = animator;
            projectile.Initialize(owner, fireDirection, fireballData);
            return projectile;
        }

        private void Initialize(MonsterStats projectileOwner, Vector2 fireDirection, FireballAttackData fireballData)
        {
            owner = projectileOwner;
            direction = fireDirection.normalized;
            speed = fireballData.ProjectileSpeed;
            maxTravelDistance = fireballData.Range;
            damage = fireballData.Damage;
            knockbackDistance = fireballData.ImpactKnockbackDistance;
            knockbackDuration = fireballData.ImpactKnockbackDuration;

            if (spriteRenderer != null)
            {
                spriteRenderer.transform.localScale = Vector3.one * fireballData.ProjectileScale;
            }

            if (animator != null)
            {
                animator.Rebind();
                animator.SetFloat(LookXHash, direction.x);
                animator.SetFloat(LookYHash, direction.y);
                animator.Update(0f);
            }

            if (owner == null || hitbox == null)
            {
                return;
            }

            Collider2D[] ownerColliders = owner.GetComponentsInChildren<Collider2D>(true);
            for (int index = 0; index < ownerColliders.Length; index++)
            {
                Collider2D ownerCollider = ownerColliders[index];
                if (ownerCollider != null)
                {
                    Physics2D.IgnoreCollision(hitbox, ownerCollider, true);
                }
            }
        }

        private void FixedUpdate()
        {
            if (rb == null)
            {
                return;
            }

            float stepDistance = speed * Time.fixedDeltaTime;
            rb.MovePosition(rb.position + (direction * stepDistance));
            distanceTravelled += stepDistance;

            if (distanceTravelled >= maxTravelDistance)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null)
            {
                return;
            }

            MonsterStats target = other.GetComponentInParent<MonsterStats>();
            if (target != null)
            {
                if (owner == null || target == owner || !target.IsAlive || target.Team == owner.Team || target.IsInKnockback)
                {
                    return;
                }

                target.ReceiveDamage(damage, owner);
                target.ApplyKnockback(direction, knockbackDistance, knockbackDuration);
                Destroy(gameObject);
                return;
            }

            if (!other.isTrigger)
            {
                Destroy(gameObject);
            }
        }
    }
}
