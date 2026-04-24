using Nebulamon.Combat;
using UnityEngine;

namespace Nebulamon.UI
{
    public sealed class CombatHealthBarCoordinator : MonoBehaviour
    {
        [SerializeField] private MonsterStats playerStats;
        [SerializeField] private MonsterStats enemyStats;
        [SerializeField] private WorldSpaceHealthBar playerHudBar;
        [SerializeField] private WorldSpaceHealthBar enemyHudBar;
        [SerializeField] private WorldSpaceHealthBar playerEnergyHudBar;
        [SerializeField] private WorldSpaceHealthBar enemyEnergyHudBar;
        [SerializeField] private WorldSpaceHealthBar[] worldBars;

        private void Awake()
        {
            ResolveTargets();
            RefreshPresentation();
        }

        private void OnEnable()
        {
            MonsterStats.RegistryChanged += HandleRegistryChanged;
            ResolveTargets();
            RefreshPresentation();
        }

        private void OnDisable()
        {
            MonsterStats.RegistryChanged -= HandleRegistryChanged;
        }

        public void RefreshPresentation()
        {
            int playerCount = 0;
            int enemyCount = 0;

            foreach (MonsterStats stats in MonsterStats.GetRegisteredStats())
            {
                if (stats == null || !stats.isActiveAndEnabled)
                {
                    continue;
                }

                if (stats.Team == TeamAlignment.Player)
                {
                    playerCount++;
                }
                else if (stats.Team == TeamAlignment.Enemy)
                {
                    enemyCount++;
                }
            }

            bool useWorldBars = playerCount > 1 || enemyCount > 1;

            if (playerHudBar != null)
            {
                playerHudBar.Bind(playerStats, null);
                playerHudBar.gameObject.SetActive(!useWorldBars && playerStats != null);
            }

            if (enemyHudBar != null)
            {
                enemyHudBar.Bind(enemyStats, null);
                enemyHudBar.gameObject.SetActive(!useWorldBars && enemyStats != null);
            }

            if (playerEnergyHudBar != null)
            {
                playerEnergyHudBar.Bind(playerStats, null);
                playerEnergyHudBar.gameObject.SetActive(!useWorldBars && playerStats != null);
            }

            if (enemyEnergyHudBar != null)
            {
                enemyEnergyHudBar.Bind(enemyStats, null);
                enemyEnergyHudBar.gameObject.SetActive(!useWorldBars && enemyStats != null);
            }

            if (worldBars == null)
            {
                return;
            }

            for (int index = 0; index < worldBars.Length; index++)
            {
                if (worldBars[index] != null)
                {
                    worldBars[index].gameObject.SetActive(useWorldBars);
                }
            }
        }

        private void ResolveTargets()
        {
            if (playerStats != null && !playerStats.isActiveAndEnabled)
            {
                playerStats = null;
            }

            if (enemyStats != null && !enemyStats.isActiveAndEnabled)
            {
                enemyStats = null;
            }

            if (playerStats != null && enemyStats != null)
            {
                return;
            }

            foreach (MonsterStats stats in MonsterStats.GetRegisteredStats())
            {
                if (stats == null || !stats.isActiveAndEnabled)
                {
                    continue;
                }

                if (playerStats == null && stats.Team == TeamAlignment.Player)
                {
                    playerStats = stats;
                }
                else if (enemyStats == null && stats.Team == TeamAlignment.Enemy)
                {
                    enemyStats = stats;
                }
            }
        }

        private void HandleRegistryChanged()
        {
            ResolveTargets();
            RefreshPresentation();
        }
    }
}
