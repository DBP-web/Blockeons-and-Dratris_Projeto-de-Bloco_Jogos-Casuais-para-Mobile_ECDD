using UnityEngine;
using BlockeonsDratris.Combat;
using BlockeonsDratris.Data;

namespace BlockeonsDratris.UI
{
    /// <summary>
    /// Instancia os efeitos de partícula das habilidades especiais.
    /// - GreatSlice: efeito pontual sobre o monstro.
    /// - BubbleFolding / TargetShot: efeito contínuo sobre o retrato do herói,
    ///   enquanto o buff estiver ativo.
    /// </summary>
    public class SpecialAbilityVFXController : MonoBehaviour
    {
        [Header("Dependência")]
        public BattleManager battleManager;

        [Header("Prefabs de efeito")]
        public GameObject greatSliceEffectPrefab;     // GreatSlice_Effect
        public GameObject bubbleFoldingEffectPrefab;  // BubbleFolding_Effect
        public GameObject targetShotEffectPrefab;     // TargetShot_Effect

        [Header("Pontos de ancoragem (RectTransforms da cena)")]
        [Tooltip("Retrato do herói (objeto Portrait dentro de HeroPanel)")]
        public RectTransform heroPortraitAnchor;
        [Tooltip("Imagem do monstro (alvo do corte da guerreira)")]
        public RectTransform enemyAnchor;

        [Header("Container dos efeitos")]
        [Tooltip("VFX_Container. Os efeitos nascem como filhos dele.")]
        public Transform vfxContainer;

        [Header("Ajustes")]
        [Tooltip("Tempo máximo de vida do efeito pontual (segundos), caso o prefab não se destrua sozinho")]
        public float oneShotLifetime = 2f;

        private GameObject activeBuffEffect;

        void OnEnable()
        {
            if (battleManager == null) return;

            battleManager.OnSpecialAbilityUsed += HandleAbilityUsed;
            battleManager.OnSpecialAbilityEnded += HandleAbilityEnded;
            battleManager.OnBattleStarted += HandleBattleStarted;
        }

        void OnDisable()
        {
            if (battleManager == null) return;

            battleManager.OnSpecialAbilityUsed -= HandleAbilityUsed;
            battleManager.OnSpecialAbilityEnded -= HandleAbilityEnded;
            battleManager.OnBattleStarted -= HandleBattleStarted;

            ClearBuffEffect();
        }

        private void HandleBattleStarted()
        {
            // Retry: garante que nenhum buff visual do round anterior sobrou
            ClearBuffEffect();
        }

        private void HandleAbilityUsed()
        {
            if (battleManager.heroData == null) return;

            switch (battleManager.heroData.specialAbilityType)
            {
                case SpecialAbilityType.GreatSlice:
                    PlayOneShot(greatSliceEffectPrefab, enemyAnchor);
                    break;

                case SpecialAbilityType.BubbleFolding:
                    StartBuffEffect(bubbleFoldingEffectPrefab);
                    break;

                case SpecialAbilityType.TargetShot:
                    StartBuffEffect(targetShotEffectPrefab);
                    break;
            }
        }

        private void HandleAbilityEnded()
        {
            ClearBuffEffect();
        }

        // ---------- Efeito pontual (Guerreira) ----------

        private void PlayOneShot(GameObject prefab, RectTransform anchor)
        {
            if (prefab == null || anchor == null) return;

            GameObject fx = Instantiate(prefab, anchor.position, Quaternion.identity, vfxContainer);
            Destroy(fx, oneShotLifetime);
        }

        // ---------- Efeito contínuo (Mago e Arqueira) ----------

        private void StartBuffEffect(GameObject prefab)
        {
            if (prefab == null || heroPortraitAnchor == null) return;

            ClearBuffEffect(); // nunca deixa dois buffs sobrepostos

            activeBuffEffect = Instantiate(prefab, heroPortraitAnchor.position, Quaternion.identity, vfxContainer);
        }

        private void ClearBuffEffect()
        {
            if (activeBuffEffect == null) return;

            // Para de emitir e deixa as partículas restantes sumirem naturalmente
            var systems = activeBuffEffect.GetComponentsInChildren<ParticleSystem>();
            foreach (var ps in systems)
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            Destroy(activeBuffEffect, 1.5f);
            activeBuffEffect = null;
        }
    }
}