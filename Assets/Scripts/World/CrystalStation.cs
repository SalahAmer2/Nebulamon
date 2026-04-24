using System.Collections.Generic;
using Nebulamon.Core;
using Nebulamon.Data;
using Nebulamon.Player;
using UnityEngine;

namespace Nebulamon.World
{
    public sealed class CrystalStation : MonoBehaviour
    {
        [SerializeField] private CrystalStationType crystalType = CrystalStationType.Small;
        [SerializeField] private GameManager gameManager;
        [SerializeField] [Min(1)] private int smallCrystalHealAmount = 40;
        [SerializeField] private List<MonsterDefinition> storedMonsters = new List<MonsterDefinition>();

        public IReadOnlyList<MonsterDefinition> StoredMonsters => storedMonsters;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindObjectOfType<GameManager>();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponent<PlayerController>() ?? other.GetComponentInParent<PlayerController>();
            if (player == null)
            {
                return;
            }

            gameManager?.SetCheckpoint(transform.position);

            if (crystalType == CrystalStationType.Small)
            {
                player.HealTeam(smallCrystalHealAmount);
            }
            else
            {
                player.FullHealTeam();
            }
        }

        public bool TryStoreMonster(MonsterDefinition monsterDefinition)
        {
            if (crystalType != CrystalStationType.Big || monsterDefinition == null || storedMonsters.Contains(monsterDefinition))
            {
                return false;
            }

            storedMonsters.Add(monsterDefinition);
            return true;
        }

        public MonsterDefinition WithdrawStoredMonster(int index)
        {
            if (crystalType != CrystalStationType.Big || index < 0 || index >= storedMonsters.Count)
            {
                return null;
            }

            MonsterDefinition storedMonster = storedMonsters[index];
            storedMonsters.RemoveAt(index);
            return storedMonster;
        }
    }

    public enum CrystalStationType
    {
        Small = 0,
        Big = 1
    }
}
