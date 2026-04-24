using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Nebulamon.World
{
    public sealed class BattleTrigger : MonoBehaviour
    {
        [SerializeField] private bool loadBattleSceneOnContact = true;
        [SerializeField] private string battleSceneName = "BattleScene";
        [SerializeField] private UnityEvent onBattleTriggered;

        private bool hasTriggered;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasTriggered || other.GetComponentInParent<Nebulamon.Player.PlayerController>() == null)
            {
                return;
            }

            hasTriggered = true;
            onBattleTriggered?.Invoke();

            if (loadBattleSceneOnContact && !string.IsNullOrWhiteSpace(battleSceneName))
            {
                SceneManager.LoadScene(battleSceneName);
            }
        }
    }
}
