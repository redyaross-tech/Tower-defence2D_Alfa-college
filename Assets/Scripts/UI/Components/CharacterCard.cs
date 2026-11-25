using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIToolkitDemo
{
    /// <summary>
    /// One character portrait with a cooldown bar, shown in the gameplay HUD.
    /// </summary>
    public class CharacterCard: MonoBehaviour
    {
        // VisualElements are not serializable; assigned at runtime in SetupCard.
        [NonSerialized] public TemplateContainer CharacterTemplate;
        [NonSerialized] public HealthBarComponent CooldownBar;

        const string k_CooldownBar = "game-char__progress-bar";
        
        UnitInfoData m_HeroData;
        VisualTreeAsset m_CharacterVisualTreeAsset;
        
        public UnitInfoData HeroData
        {
            get => m_HeroData;
            set
            {
                m_HeroData = value;   
                VisualElement charPortraitImage = CharacterTemplate.Q<VisualElement>("game-char__image");
                charPortraitImage.style.backgroundImage = new StyleBackground(m_HeroData.unitAvatar);
            }
        }

        public VisualTreeAsset CharacterVisualTreeAsset
        {
            get => m_CharacterVisualTreeAsset;
            set => SetupCard(value);
        }

        void SetupCard(VisualTreeAsset visualTree)
        {
            m_CharacterVisualTreeAsset = visualTree;
            CharacterTemplate = m_CharacterVisualTreeAsset.CloneTree();
            CooldownBar = CharacterTemplate.Q<HealthBarComponent>(k_CooldownBar);

            CooldownBar.HealthData = new HealthData();
        }
    }
}
