using UnityEngine;

namespace Nebulamon.Data
{
    [CreateAssetMenu(menuName = "Nebulamon/Monster Ability", fileName = "MonsterAbility")]
    public sealed class MonsterAbilityDefinition : ScriptableObject
    {
        [SerializeField] private string abilityId = "ability_id";
        [SerializeField] private string displayName = "New Ability";
        [SerializeField] [TextArea] private string description;
        [SerializeField] private Sprite icon;
        [SerializeField] [Min(0f)] private float cooldown = 1f;

        public string AbilityId => abilityId;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public float Cooldown => cooldown;
    }
}
