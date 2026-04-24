using Nebulamon.Player;
using UnityEngine;

namespace Nebulamon.Core
{
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform respawnPoint;

        private Vector3 checkpointPosition;
        private bool hasCheckpoint;

        public bool IsAwaitingMonsterSelection { get; private set; }

        private void Awake()
        {
            Time.timeScale = 1f;

            if (respawnPoint != null)
            {
                checkpointPosition = respawnPoint.position;
                hasCheckpoint = true;
            }
        }

        public void RegisterPlayer(PlayerController playerController)
        {
            player = playerController;

            if (!hasCheckpoint && player != null)
            {
                checkpointPosition = player.transform.position;
                hasCheckpoint = true;
            }
        }

        public void SetCheckpoint(Vector3 checkpointWorldPosition)
        {
            checkpointPosition = checkpointWorldPosition;
            hasCheckpoint = true;
        }

        public void HandleActiveMonsterDefeated()
        {
            if (player == null)
            {
                return;
            }

            if (player.HasAvailableMonster)
            {
                PauseForMonsterSelection();
            }
            else
            {
                HandleTeamDefeated();
            }
        }

        public void HandleTeamDefeated()
        {
            if (player == null)
            {
                return;
            }

            IsAwaitingMonsterSelection = false;
            Time.timeScale = 1f;

            if (!hasCheckpoint)
            {
                checkpointPosition = player.transform.position;
                hasCheckpoint = true;
            }

            player.RespawnAt(checkpointPosition);
            player.FullHealTeam();
            player.SelectFirstAvailableMonster();
        }

        public void PauseForMonsterSelection()
        {
            IsAwaitingMonsterSelection = true;
            Time.timeScale = 0f;
        }

        public void ResumeCombatAfterSwitch()
        {
            IsAwaitingMonsterSelection = false;
            Time.timeScale = 1f;
        }
    }
}
