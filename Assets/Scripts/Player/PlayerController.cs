using Nebulamon.Combat;
using Nebulamon.Core;
using UnityEngine;

namespace Nebulamon.Player
{
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MovementController movementController;
        [SerializeField] private LockOnSystem lockOnSystem;
        [SerializeField] private CombatController combatController;
        [SerializeField] private MonsterSwitcher monsterSwitcher;
        [SerializeField] private GameManager gameManager;

        [Header("Input")]
        [SerializeField] private string horizontalAxis = "Horizontal";
        [SerializeField] private string verticalAxis = "Vertical";
        [SerializeField] private string attackButton = "Fire1";
        [SerializeField] private string fireballButton = "Fire2";
        [SerializeField] private KeyCode alternateAttackKey = KeyCode.X;
        [SerializeField] private KeyCode alternateFireballKey = KeyCode.Z;
        [SerializeField] private KeyCode[] switchKeys =
        {
            KeyCode.Alpha1,
            KeyCode.Alpha2,
            KeyCode.Alpha3,
            KeyCode.Alpha4,
            KeyCode.Alpha5,
            KeyCode.Alpha6
        };

        public MonsterStats ActiveMonsterStats => monsterSwitcher != null ? monsterSwitcher.ActiveMonsterStats : null;
        public bool HasAvailableMonster => monsterSwitcher != null && monsterSwitcher.HasAvailableMonster;

        private void Awake()
        {
            if (movementController == null)
            {
                movementController = GetComponent<MovementController>();
            }

            if (lockOnSystem == null)
            {
                lockOnSystem = GetComponent<LockOnSystem>();
            }

            if (combatController == null)
            {
                combatController = GetComponent<CombatController>();
            }

            if (monsterSwitcher == null)
            {
                monsterSwitcher = GetComponent<MonsterSwitcher>();
            }

            if (gameManager == null)
            {
                gameManager = FindObjectOfType<GameManager>();
            }
        }

        private void OnEnable()
        {
            if (monsterSwitcher == null)
            {
                return;
            }

            monsterSwitcher.ActiveMonsterChanged += HandleActiveMonsterChanged;
            monsterSwitcher.ActiveMonsterDefeated += HandleActiveMonsterDefeated;
            monsterSwitcher.TeamDefeated += HandleTeamDefeated;
        }

        private void Start()
        {
            gameManager?.RegisterPlayer(this);
        }

        private void OnDisable()
        {
            if (monsterSwitcher == null)
            {
                return;
            }

            monsterSwitcher.ActiveMonsterChanged -= HandleActiveMonsterChanged;
            monsterSwitcher.ActiveMonsterDefeated -= HandleActiveMonsterDefeated;
            monsterSwitcher.TeamDefeated -= HandleTeamDefeated;
        }

        private void Update()
        {
            ProcessSwitchInput();

            if (!CanProcessCombatInput())
            {
                movementController?.SetMoveInput(Vector2.zero);
                FaceLockOnTargetWhileIdle();
                return;
            }

            lockOnSystem?.TryAutoAcquireSingleTarget();

            bool dashAttackPressed = IsDashAttackPressed();
            bool fireballPressed = IsFireballPressed();
            if (dashAttackPressed)
            {
                combatController?.TryAttack(lockOnSystem != null ? lockOnSystem.CurrentTarget : null);
            }

            if (fireballPressed)
            {
                combatController?.TryFireballAttack(lockOnSystem != null ? lockOnSystem.CurrentTarget : null);
            }

            Vector2 moveInput = new Vector2(Input.GetAxisRaw(horizontalAxis), Input.GetAxisRaw(verticalAxis));
            if (combatController != null && combatController.IsAttacking)
            {
                moveInput = Vector2.zero;
            }

            bool updateFacingFromMovement = combatController == null || !combatController.IsAttacking;
            movementController?.SetMoveInput(moveInput, updateFacingFromMovement);

            if (moveInput.sqrMagnitude <= 0.001f)
            {
                FaceLockOnTargetWhileIdle();
                return;
            }

            FaceLockOnTargetForCombatOnly();
        }

        public void HealTeam(int amount)
        {
            monsterSwitcher?.HealTeam(amount);
        }

        public void FullHealTeam()
        {
            monsterSwitcher?.FullHealTeam();
        }

        public void RespawnAt(Vector3 worldPosition)
        {
            transform.position = worldPosition;
            lockOnSystem?.ClearTarget();
            movementController?.Stop();
        }

        public void SelectFirstAvailableMonster()
        {
            monsterSwitcher?.TrySwitchToFirstAvailable(ignoreCooldown: true);
        }

        private bool CanProcessCombatInput()
        {
            return ActiveMonsterStats != null &&
                   ActiveMonsterStats.IsAlive &&
                   (gameManager == null || !gameManager.IsAwaitingMonsterSelection);
        }

        private void ProcessSwitchInput()
        {
            if (monsterSwitcher == null || switchKeys == null)
            {
                return;
            }

            bool ignoreCooldown = gameManager != null && gameManager.IsAwaitingMonsterSelection;

            for (int index = 0; index < switchKeys.Length; index++)
            {
                if (!Input.GetKeyDown(switchKeys[index]))
                {
                    continue;
                }

                if (monsterSwitcher.TrySwitchToSlot(index, ignoreCooldown))
                {
                    return;
                }
            }
        }

        private void FaceLockOnTargetWhileIdle()
        {
            if (lockOnSystem == null || !lockOnSystem.HasTarget || movementController == null)
            {
                return;
            }

            movementController.FaceDirection(lockOnSystem.CurrentTarget.transform.position - transform.position);
        }

        private void FaceLockOnTargetForCombatOnly()
        {
            if (lockOnSystem == null || !lockOnSystem.HasTarget || movementController == null)
            {
                return;
            }

            movementController.SetAimDirection(lockOnSystem.CurrentTarget.transform.position - transform.position);
        }

        private void HandleActiveMonsterChanged(MonsterStats _, int __)
        {
            if (gameManager != null && gameManager.IsAwaitingMonsterSelection)
            {
                gameManager.ResumeCombatAfterSwitch();
            }
        }

        private void HandleActiveMonsterDefeated()
        {
            gameManager?.HandleActiveMonsterDefeated();
        }

        private void HandleTeamDefeated()
        {
            gameManager?.HandleTeamDefeated();
        }

        private bool IsDashAttackPressed()
        {
            return IsButtonPressed(attackButton) ||
                   Input.GetKeyDown(alternateAttackKey) ||
                   Input.GetKeyDown(KeyCode.X);
        }

        private bool IsFireballPressed()
        {
            return IsButtonPressed(fireballButton) ||
                   Input.GetKeyDown(alternateFireballKey) ||
                   Input.GetKeyDown(KeyCode.Z);
        }

        private static bool IsButtonPressed(string buttonName)
        {
            if (string.IsNullOrWhiteSpace(buttonName))
            {
                return false;
            }

            try
            {
                return Input.GetButtonDown(buttonName);
            }
            catch (System.ArgumentException)
            {
                return false;
            }
        }
    }
}
