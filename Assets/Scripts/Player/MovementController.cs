using Nebulamon.Combat;
using Nebulamon.Visuals;
using UnityEngine;

namespace Nebulamon.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class MovementController : MonoBehaviour
    {
        [SerializeField] private MonsterStats monsterStats;
        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private Transform visualRoot;
        [SerializeField] [Min(0.1f)] private float fallbackMoveSpeed = 4f;
        [SerializeField] private Vector2 defaultLookDirection = Vector2.down;

        public Vector2 MoveInput { get; private set; }
        public Vector2 LookDirection { get; private set; }
        public Vector2 AimDirection { get; private set; }
        public bool IsMoving => MoveInput.sqrMagnitude > 0.001f;
        public Transform VisualRoot => visualRoot != null ? visualRoot : transform;

        private Vector2 externalMotionVelocity;
        private float externalMotionRemaining;
        private bool suppressInputDuringExternalMotion;

        private void Awake()
        {
            if (monsterStats == null)
            {
                monsterStats = GetComponent<MonsterStats>();
            }

            if (rb == null)
            {
                rb = GetComponent<Rigidbody2D>();
            }

            LookDirection = defaultLookDirection.sqrMagnitude > 0.001f ? QuantizeToEightDirections(defaultLookDirection) : Vector2.down;
            AimDirection = LookDirection;
            ApplyLookDirection();
            MonsterAnimatorDriver.EnsureOnActor(gameObject);
        }

        public void SetVisualRoot(Transform newVisualRoot)
        {
            if (visualRoot != null && visualRoot != newVisualRoot)
            {
                visualRoot.localRotation = Quaternion.identity;
            }

            visualRoot = newVisualRoot;
            ApplyLookDirection();
        }

        public void SetMoveInput(Vector2 rawInput, bool updateFacing = true)
        {
            MoveInput = QuantizeToEightDirections(rawInput);

            if (updateFacing && MoveInput.sqrMagnitude > 0.001f)
            {
                SetDisplayLookDirection(MoveInput);
                SetAimDirection(MoveInput);
            }
        }

        public void FaceDirection(Vector2 worldDirection)
        {
            if (worldDirection.sqrMagnitude <= 0.001f)
            {
                return;
            }

            SetDisplayLookDirection(worldDirection);
            SetAimDirection(worldDirection);
        }

        public void SetAimDirection(Vector2 worldDirection)
        {
            if (worldDirection.sqrMagnitude <= 0.001f)
            {
                return;
            }

            AimDirection = QuantizeToEightDirections(worldDirection);
        }

        public void Stop()
        {
            MoveInput = Vector2.zero;
        }

        public void ApplyExternalMotion(Vector2 direction, float distance, float duration, bool suppressInput, bool updateFacing)
        {
            if (direction.sqrMagnitude <= 0.001f || distance <= 0f || duration <= 0f)
            {
                return;
            }

            Vector2 normalizedDirection = direction.normalized;
            externalMotionVelocity = normalizedDirection * (distance / duration);
            externalMotionRemaining = duration;
            suppressInputDuringExternalMotion = suppressInput;

            if (updateFacing)
            {
                FaceDirection(normalizedDirection);
            }
        }

        private void FixedUpdate()
        {
            if (rb == null)
            {
                return;
            }

            float deltaTime = Time.fixedDeltaTime;
            Vector2 baseVelocity = suppressInputDuringExternalMotion && externalMotionRemaining > 0f
                ? Vector2.zero
                : MoveInput * GetMoveSpeed();
            Vector2 externalVelocity = externalMotionRemaining > 0f ? externalMotionVelocity : Vector2.zero;

            Vector2 nextPosition = rb.position + ((baseVelocity + externalVelocity) * deltaTime);
            rb.MovePosition(nextPosition);

            if (externalMotionRemaining <= 0f)
            {
                return;
            }

            externalMotionRemaining -= deltaTime;
            if (externalMotionRemaining > 0f)
            {
                return;
            }

            externalMotionRemaining = 0f;
            externalMotionVelocity = Vector2.zero;
            suppressInputDuringExternalMotion = false;
        }

        private float GetMoveSpeed()
        {
            return monsterStats != null && monsterStats.Definition != null ? monsterStats.Definition.MoveSpeed : fallbackMoveSpeed;
        }

        private void SetDisplayLookDirection(Vector2 worldDirection)
        {
            LookDirection = QuantizeToEightDirections(worldDirection);
            ApplyLookDirection();
        }

        private void ApplyLookDirection()
        {
            Transform target = visualRoot != null ? visualRoot : transform;
            if (ShouldRotateVisualRoot(target))
            {
                target.up = LookDirection;
                return;
            }

            target.localRotation = Quaternion.identity;
        }

        private static bool ShouldRotateVisualRoot(Transform target)
        {
            if (target == null)
            {
                return true;
            }

            Animator animator = target.GetComponent<Animator>();
            if (animator != null)
            {
                return false;
            }

            return target.GetComponentInChildren<Animator>(true) == null;
        }

        private static Vector2 QuantizeToEightDirections(Vector2 input)
        {
            if (input.sqrMagnitude <= 0.001f)
            {
                return Vector2.zero;
            }

            // Snap analog input to one of eight clean movement directions.
            float angle = Mathf.Atan2(input.y, input.x) * Mathf.Rad2Deg;
            float snappedAngle = Mathf.Round(angle / 45f) * 45f;
            float radians = snappedAngle * Mathf.Deg2Rad;

            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)).normalized;
        }
    }
}
