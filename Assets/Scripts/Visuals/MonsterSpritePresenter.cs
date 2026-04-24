using Nebulamon.Combat;
using Nebulamon.Data;
using UnityEngine;

namespace Nebulamon.Visuals
{
    [ExecuteAlways]
    public sealed class MonsterSpritePresenter : MonoBehaviour
    {
        [SerializeField] private MonsterStats monsterStats;
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private MonsterDefinition definitionOverride;

        private Sprite fallbackSprite;
        private Color fallbackColor = Color.white;
        private bool hasCachedFallbackVisual;

        private void Awake()
        {
            CacheFallbackVisual();
            RefreshSprite();
        }

        private void OnEnable()
        {
            CacheFallbackVisual();
            Subscribe();
            RefreshSprite();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnValidate()
        {
            CacheFallbackVisual();
            RefreshSprite();
        }

        public void SetDefinitionOverride(MonsterDefinition definition)
        {
            definitionOverride = definition;
            RefreshSprite();
        }

        public void RefreshSprite()
        {
            SpriteRenderer renderer = ResolveRenderer();
            if (renderer == null)
            {
                return;
            }

            MonsterDefinition definition = definitionOverride != null ? definitionOverride : monsterStats != null ? monsterStats.Definition : null;
            Sprite sprite = GetPreferredSprite(definition);
            if (sprite != null)
            {
                renderer.sprite = sprite;
                renderer.color = Color.white;
                return;
            }

            if (fallbackSprite != null)
            {
                renderer.sprite = fallbackSprite;
            }

            renderer.color = fallbackColor;
        }

        private void HandleRuntimeStateBound(MonsterStats _, MonsterRuntimeState __)
        {
            if (definitionOverride == null)
            {
                RefreshSprite();
            }
        }

        private void Subscribe()
        {
            if (monsterStats != null)
            {
                monsterStats.RuntimeStateBound -= HandleRuntimeStateBound;
                monsterStats.RuntimeStateBound += HandleRuntimeStateBound;
            }
        }

        private void Unsubscribe()
        {
            if (monsterStats != null)
            {
                monsterStats.RuntimeStateBound -= HandleRuntimeStateBound;
            }
        }

        private void CacheFallbackVisual()
        {
            SpriteRenderer renderer = ResolveRenderer();
            if (renderer == null || hasCachedFallbackVisual)
            {
                return;
            }

            fallbackSprite = renderer.sprite;
            fallbackColor = renderer.color;
            hasCachedFallbackVisual = true;
        }

        private SpriteRenderer ResolveRenderer()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
            }

            return targetRenderer;
        }

        private static Sprite GetPreferredSprite(MonsterDefinition definition)
        {
            if (definition == null)
            {
                return null;
            }

            return definition.OverworldSprite != null ? definition.OverworldSprite : definition.PortraitSprite;
        }
    }
}
