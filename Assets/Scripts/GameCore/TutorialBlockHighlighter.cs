using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using BlockeonsDratris.Blocks;
using BlockeonsDratris.Board;
using BlockeonsDratris.Combat;
using BlockeonsDratris.Data;

namespace BlockeonsDratris.Core
{
    /// <summary>
    /// Faz os blocos do objetivo do tutorial brilharem por alguns segundos
    /// no início da batalha (inclui o Retry). Só age enquanto o tutorial
    /// da fase estiver ativo (ainda não concluído).
    /// </summary>
    public class TutorialBlockHighlighter : MonoBehaviour
    {
        [Header("Referências (opcional: busca automática)")]
        [SerializeField] private TutorialTracker tutorialTracker;
        [SerializeField] private BattleManager battleManager;
        [SerializeField] private BoardManager boardManager;

        [Header("Brilho")]
        [Tooltip("Duração total do efeito em segundos")]
        [SerializeField] private float totalDuration = 2f;
        [Tooltip("Quantos pulsos (ida e volta) cabem na duração total")]
        [SerializeField] private int pulses = 2;
        [Tooltip("Cor para a qual o bloco clareia no pico do brilho")]
        [SerializeField] private Color glowColor = new Color(1f, 1f, 0.6f, 1f);
        [Tooltip("Escala extra no pico do brilho (1 = sem mudança)")]
        [SerializeField] private float glowScale = 1.12f;

        private bool tutorialPendingHighlight;
        private readonly List<Tween> activeTweens = new List<Tween>();
        private readonly Dictionary<SpriteRenderer, Color> originalColors = new Dictionary<SpriteRenderer, Color>();
        private readonly Dictionary<Transform, Vector3> originalScales = new Dictionary<Transform, Vector3>();

        void Awake()
        {
            if (tutorialTracker == null)
                tutorialTracker = FindAnyObjectByType<TutorialTracker>();
            if (battleManager == null)
                battleManager = FindAnyObjectByType<BattleManager>();
            if (boardManager == null && battleManager != null)
                boardManager = battleManager.boardManager;
        }

        void OnEnable()
        {
            if (tutorialTracker != null)
                tutorialTracker.OnTutorialStarted += HandleTutorialStarted;

            if (boardManager != null)
                boardManager.OnFallAnimationComplete += HandleFallComplete;
        }

        void OnDisable()
        {
            if (tutorialTracker != null)
                tutorialTracker.OnTutorialStarted -= HandleTutorialStarted;

            if (boardManager != null)
                boardManager.OnFallAnimationComplete -= HandleFallComplete;

            StopAndRestore();
        }

        // Disparado pelo Tracker em toda batalha com tutorial ativo (inclui Retry).
        private void HandleTutorialStarted()
        {
            StopAndRestore();
            tutorialPendingHighlight = true;
        }

        // Quando a queda inicial termina, o tabuleiro está montado: dispara UMA vez.
        private void HandleFallComplete()
        {
            if (!tutorialPendingHighlight) return;
            tutorialPendingHighlight = false;

            if (tutorialTracker == null || !tutorialTracker.TutorialActive) return;

            StartHighlight();
        }

        private void StartHighlight()
        {
            var stage = tutorialTracker.CurrentStage;
            if (stage == null || boardManager == null) return;

            float pulseHalf = totalDuration / Mathf.Max(1, pulses) / 2f;

            foreach (var block in boardManager.GetAllBlocks())
            {
                if (block == null || !ShouldHighlight(block, stage)) continue;

                var sr = block.spriteRenderer != null ? block.spriteRenderer : block.GetComponent<SpriteRenderer>();
                if (sr == null) continue;

                originalColors[sr] = sr.color;
                originalScales[block.transform] = block.transform.localScale;

                Color peak = glowColor;
                peak.a = sr.color.a;

                // Yoyo: vai até o pico e volta; pulses * 2 passagens = ida e volta por pulso
                Tween colorTween = sr.DOColor(peak, pulseHalf)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(pulses * 2, LoopType.Yoyo)
                    .SetLink(sr.gameObject);

                Tween scaleTween = block.transform
                    .DOScale(originalScales[block.transform] * glowScale, pulseHalf)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(pulses * 2, LoopType.Yoyo)
                    .SetLink(block.gameObject);

                activeTweens.Add(colorTween);
                activeTweens.Add(scaleTween);
            }

            // Garantia: ao fim, tudo volta exatamente ao original
            DOVirtual.DelayedCall(totalDuration + 0.05f, StopAndRestore)
                .SetLink(gameObject);
        }

        private bool ShouldHighlight(BlockBase block, SOStageData stage)
        {
            switch (stage.tutorialObjective)
            {
                case TutorialObjectiveType.StrongMatches:
                    return block is OffensiveBlock ob
                        && battleManager != null
                        && battleManager.heroData != null
                        && ob.offensiveType == battleManager.heroData.strongBlock;

                case TutorialObjectiveType.ShieldPoints:
                    return block is ShieldBlock;

                case TutorialObjectiveType.HealMatches:
                    return block is SupportBlock sh && sh.supportType == SupportBlockType.Cura;

                case TutorialObjectiveType.GoldAndCrystal:
                    return block is SupportBlock sg
                        && (sg.supportType == SupportBlockType.Ouro
                         || sg.supportType == SupportBlockType.Cristal);

                default:
                    return false; // UseSpecialAbility: sem brilho nos blocos
            }
        }

        /// <summary>Chamado quando o jogador faz a primeira jogada: encerra o brilho na hora.</summary>
        public void CancelHighlight()
        {
            tutorialPendingHighlight = false;
            StopAndRestore();
        }

        /// <summary>Mata os tweens e devolve cor e escala originais.</summary>
        private void StopAndRestore()
        {
            foreach (var t in activeTweens)
                if (t != null && t.IsActive()) t.Kill();
            activeTweens.Clear();

            foreach (var kv in originalColors)
                if (kv.Key != null) kv.Key.color = kv.Value;
            originalColors.Clear();

            foreach (var kv in originalScales)
                if (kv.Key != null) kv.Key.localScale = kv.Value;
            originalScales.Clear();
        }
    }
}