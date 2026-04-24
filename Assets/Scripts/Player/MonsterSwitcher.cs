using System;
using System.Collections.Generic;
using Nebulamon.Combat;
using Nebulamon.Data;
using Nebulamon.Visuals;
using UnityEngine;

namespace Nebulamon.Player
{
    public sealed class MonsterSwitcher : MonoBehaviour
    {
        [SerializeField] private MonsterStats activeMonsterStats;
        [SerializeField] private MovementController movementController;
        [SerializeField] private List<MonsterTeamMember> team = new List<MonsterTeamMember>(6);
        [SerializeField] [Range(0, 5)] private int startingActiveIndex;
        [SerializeField] [Min(0f)] private float switchCooldown = 1.25f;

        private float nextSwitchTime;

        public event Action<MonsterStats, int> ActiveMonsterChanged;
        public event Action ActiveMonsterDefeated;
        public event Action TeamDefeated;

        public IReadOnlyList<MonsterTeamMember> Team => team;
        public MonsterStats ActiveMonsterStats => activeMonsterStats;
        public int ActiveIndex { get; private set; } = -1;
        public bool HasAvailableMonster => FindFirstAliveMonsterIndex() >= 0;

        private void Awake()
        {
            if (activeMonsterStats == null)
            {
                activeMonsterStats = GetComponent<MonsterStats>();
            }

            if (movementController == null)
            {
                movementController = GetComponent<MovementController>();
            }

            if (activeMonsterStats != null)
            {
                activeMonsterStats.Defeated += HandleActiveMonsterDefeated;
            }

            InitializeTeam();
        }

        private void OnDestroy()
        {
            if (activeMonsterStats != null)
            {
                activeMonsterStats.Defeated -= HandleActiveMonsterDefeated;
            }
        }

        public bool TrySwitchToSlot(int index, bool ignoreCooldown = false)
        {
            if (index < 0 || index >= team.Count || index == ActiveIndex)
            {
                return false;
            }

            if (!ignoreCooldown && Time.unscaledTime < nextSwitchTime)
            {
                return false;
            }

            MonsterTeamMember targetMember = team[index];
            if (!targetMember.IsUsable)
            {
                return false;
            }

            SetActiveIndex(index);
            nextSwitchTime = Time.unscaledTime + switchCooldown;
            return true;
        }

        public bool TrySwitchToFirstAvailable(bool ignoreCooldown = false)
        {
            int index = FindFirstAliveMonsterIndex();
            return index >= 0 && (index == ActiveIndex || TrySwitchToSlot(index, ignoreCooldown));
        }

        public void HealTeam(int amount)
        {
            for (int index = 0; index < team.Count; index++)
            {
                team[index].RuntimeState?.Heal(amount);
            }

            RefreshActiveMonsterBinding();
        }

        public void FullHealTeam()
        {
            for (int index = 0; index < team.Count; index++)
            {
                team[index].RuntimeState?.FullHeal();
            }

            RefreshActiveMonsterBinding();
        }

        private void InitializeTeam()
        {
            for (int index = 0; index < team.Count; index++)
            {
                team[index].Initialize();
                team[index].SetVisualActive(false);
            }

            int indexToActivate = GetInitialActiveIndex();
            if (indexToActivate >= 0)
            {
                SetActiveIndex(indexToActivate, notify: false);
            }
        }

        private int GetInitialActiveIndex()
        {
            if (startingActiveIndex >= 0 &&
                startingActiveIndex < team.Count &&
                team[startingActiveIndex].IsUsable)
            {
                return startingActiveIndex;
            }

            return FindFirstAliveMonsterIndex();
        }

        private int FindFirstAliveMonsterIndex()
        {
            for (int index = 0; index < team.Count; index++)
            {
                if (team[index].IsUsable)
                {
                    return index;
                }
            }

            return -1;
        }

        private void SetActiveIndex(int index, bool notify = true)
        {
            if (ActiveIndex >= 0 && ActiveIndex < team.Count)
            {
                team[ActiveIndex].SetVisualActive(false);
            }

            ActiveIndex = index;
            MonsterTeamMember member = team[index];
            member.SetVisualActive(true);

            if (activeMonsterStats != null)
            {
                activeMonsterStats.BindRuntimeState(member.RuntimeState, member.Definition);
            }

            if (movementController != null)
            {
                movementController.SetVisualRoot(member.VisualRoot != null ? member.VisualRoot.transform : null);
            }

            if (notify)
            {
                ActiveMonsterChanged?.Invoke(activeMonsterStats, index);
            }
        }

        private void RefreshActiveMonsterBinding()
        {
            if (ActiveIndex < 0 || ActiveIndex >= team.Count || activeMonsterStats == null)
            {
                return;
            }

            MonsterTeamMember activeMember = team[ActiveIndex];
            activeMonsterStats.BindRuntimeState(activeMember.RuntimeState, activeMember.Definition);
        }

        private void HandleActiveMonsterDefeated(MonsterStats _)
        {
            bool anotherMonsterAvailable = false;

            for (int index = 0; index < team.Count; index++)
            {
                if (index == ActiveIndex)
                {
                    continue;
                }

                if (team[index].IsUsable)
                {
                    anotherMonsterAvailable = true;
                    break;
                }
            }

            if (anotherMonsterAvailable)
            {
                ActiveMonsterDefeated?.Invoke();
            }
            else
            {
                TeamDefeated?.Invoke();
            }
        }
    }

    [Serializable]
    public sealed class MonsterTeamMember
    {
        [SerializeField] private MonsterDefinition definition;
        [SerializeField] private GameObject visualRoot;

        // Runtime state lives here so each team member keeps its own health between switches.
        [NonSerialized] private MonsterRuntimeState runtimeState;

        public MonsterDefinition Definition => definition;
        public GameObject VisualRoot => visualRoot;
        public MonsterRuntimeState RuntimeState => runtimeState;
        public bool IsUsable => definition != null && runtimeState != null && !runtimeState.IsDefeated;

        public void Initialize()
        {
            if (definition != null && runtimeState == null)
            {
                runtimeState = new MonsterRuntimeState(definition);
            }

            ApplyDefinitionVisual();
        }

        public void SetVisualActive(bool isActive)
        {
            if (visualRoot != null)
            {
                visualRoot.SetActive(isActive);
            }
        }

        private void ApplyDefinitionVisual()
        {
            if (visualRoot == null)
            {
                return;
            }

            MonsterSpritePresenter presenter = visualRoot.GetComponent<MonsterSpritePresenter>();
            if (presenter != null)
            {
                presenter.SetDefinitionOverride(definition);
                return;
            }

            SpriteRenderer spriteRenderer = visualRoot.GetComponent<SpriteRenderer>();
            if (spriteRenderer == null || definition == null)
            {
                return;
            }

            Sprite sprite = definition.OverworldSprite != null ? definition.OverworldSprite : definition.PortraitSprite;
            if (sprite == null)
            {
                return;
            }

            spriteRenderer.sprite = sprite;
            spriteRenderer.color = Color.white;
        }
    }
}
