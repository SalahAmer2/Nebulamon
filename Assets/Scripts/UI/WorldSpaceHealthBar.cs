using Nebulamon.Combat;
using UnityEngine;

namespace Nebulamon.UI
{
    public enum HealthBarPositionMode
    {
        FollowTarget = 0,
        CameraViewportAnchor = 1
    }

    public enum BarTrackedValue
    {
        Health = 0,
        Energy = 1
    }

    public sealed class WorldSpaceHealthBar : MonoBehaviour
    {
        [SerializeField] private MonsterStats targetStats;
        [SerializeField] private Transform followTarget;
        [SerializeField] private BarTrackedValue trackedValue = BarTrackedValue.Health;
        [SerializeField] private HealthBarPositionMode positionMode = HealthBarPositionMode.FollowTarget;
        [SerializeField] private Vector3 worldOffset = new Vector3(0f, 0.9f, 0f);
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Vector2 viewportAnchor = new Vector2(0.1f, 0.9f);
        [SerializeField] [Min(0.1f)] private float viewportDepth = 10f;
        [SerializeField] private Transform fillPivot;
        [SerializeField] private Vector3 fullFillPivotScale = Vector3.one;
        [SerializeField] private SpriteRenderer backgroundRenderer;
        [SerializeField] private SpriteRenderer fillRenderer;
        [SerializeField] private bool hideWhenTargetMissing = true;
        [SerializeField] private bool hideWhenDefeated;

        private bool isSubscribed;

        private void Awake()
        {
            CalibrateFullFillPivotScale();

            if (followTarget == null && targetStats != null)
            {
                followTarget = targetStats.transform;
            }
        }

        private void OnEnable()
        {
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnValidate()
        {
            CalibrateFullFillPivotScale();
            Refresh();
        }

        private void LateUpdate()
        {
            UpdatePosition();
            transform.rotation = Quaternion.identity;
        }

        public void Bind(MonsterStats newTargetStats, Transform newFollowTarget = null)
        {
            if (targetStats == newTargetStats && (newFollowTarget == null || followTarget == newFollowTarget))
            {
                Refresh();
                return;
            }

            Unsubscribe();

            targetStats = newTargetStats;
            followTarget = newFollowTarget != null
                ? newFollowTarget
                : newTargetStats != null
                    ? newTargetStats.transform
                    : null;

            Subscribe();
            Refresh();
        }

        public void SetPositionMode(HealthBarPositionMode newPositionMode)
        {
            positionMode = newPositionMode;
            UpdatePosition();
            Refresh();
        }

        public void SetTrackedValue(BarTrackedValue newTrackedValue)
        {
            trackedValue = newTrackedValue;
            Refresh();
        }

        private void Subscribe()
        {
            if (isSubscribed || targetStats == null)
            {
                return;
            }

            targetStats.HealthChanged += HandleHealthChanged;
            targetStats.EnergyChanged += HandleEnergyChanged;
            targetStats.Defeated += HandleDefeated;
            targetStats.RuntimeStateBound += HandleRuntimeStateBound;
            isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!isSubscribed || targetStats == null)
            {
                isSubscribed = false;
                return;
            }

            targetStats.HealthChanged -= HandleHealthChanged;
            targetStats.EnergyChanged -= HandleEnergyChanged;
            targetStats.Defeated -= HandleDefeated;
            targetStats.RuntimeStateBound -= HandleRuntimeStateBound;
            isSubscribed = false;
        }

        private void HandleHealthChanged(MonsterStats _, int currentHealth, int maxHealth)
        {
            if (trackedValue != BarTrackedValue.Health)
            {
                return;
            }

            ApplyValue(currentHealth, maxHealth);
        }

        private void HandleEnergyChanged(MonsterStats _, float currentEnergy, float maxEnergy)
        {
            if (trackedValue != BarTrackedValue.Energy)
            {
                return;
            }

            ApplyValue(currentEnergy, maxEnergy);
        }

        private void HandleDefeated(MonsterStats _)
        {
            Refresh();
        }

        private void HandleRuntimeStateBound(MonsterStats _, MonsterRuntimeState __)
        {
            Refresh();
        }

        private void Refresh()
        {
            CalibrateFullFillPivotScale();

            if (followTarget == null && targetStats != null)
            {
                followTarget = targetStats.transform;
            }

            float currentValue = trackedValue == BarTrackedValue.Health
                ? targetStats != null ? targetStats.CurrentHealth : 0f
                : targetStats != null ? targetStats.CurrentEnergy : 0f;
            float maxValue = trackedValue == BarTrackedValue.Health
                ? targetStats != null ? targetStats.MaxHealth : 0f
                : targetStats != null ? targetStats.MaxEnergy : 0f;
            ApplyValue(currentValue, maxValue);
        }

        private void CalibrateFullFillPivotScale()
        {
            if (fillPivot == null || backgroundRenderer == null || fillRenderer == null)
            {
                return;
            }

            float backgroundWidth = Mathf.Abs(backgroundRenderer.transform.localScale.x);
            float fillWidth = Mathf.Abs(fillRenderer.transform.localScale.x);
            if (backgroundWidth <= 0.001f || fillWidth <= 0.001f)
            {
                return;
            }

            Vector3 calibratedScale = fullFillPivotScale;
            calibratedScale.x = backgroundWidth / fillWidth;
            fullFillPivotScale = calibratedScale;
        }

        private void UpdatePosition()
        {
            if (positionMode == HealthBarPositionMode.FollowTarget)
            {
                if (followTarget != null)
                {
                    transform.position = followTarget.position + worldOffset;
                }

                return;
            }

            Camera cameraToUse = targetCamera != null ? targetCamera : Camera.main;
            if (cameraToUse == null)
            {
                return;
            }

            Vector3 viewportPoint = new Vector3(viewportAnchor.x, viewportAnchor.y, viewportDepth);
            Vector3 worldPoint = cameraToUse.ViewportToWorldPoint(viewportPoint);
            transform.position = new Vector3(worldPoint.x, worldPoint.y, 0f);
        }

        private void ApplyValue(float currentValue, float maxValue)
        {
            float normalizedValue = maxValue > 0f
                ? Mathf.Clamp01(currentValue / maxValue)
                : 0f;

            if (fillPivot != null)
            {
                Vector3 scale = fullFillPivotScale;
                scale.x = fullFillPivotScale.x * normalizedValue;
                fillPivot.localScale = scale;
            }

            bool shouldShow = (!hideWhenTargetMissing || targetStats != null) &&
                              (!hideWhenDefeated || targetStats == null || targetStats.IsAlive);

            if (backgroundRenderer != null)
            {
                backgroundRenderer.enabled = shouldShow;
            }

            if (fillRenderer != null)
            {
                fillRenderer.enabled = shouldShow && normalizedValue > 0f;
            }
        }
    }
}
