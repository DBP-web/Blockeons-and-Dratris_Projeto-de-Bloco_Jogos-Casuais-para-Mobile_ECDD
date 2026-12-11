using System.Collections.Generic;
using UnityEngine;
using BlockeonsDratris.Board;
using BlockeonsDratris.Blocks;
using BlockeonsDratris.Combat;
using BlockeonsDratris.Data;
 
namespace BlockeonsDratris.Audio
{
    public partial class BattleAudioController : MonoBehaviour
    {
        // ---------------------------------------------------------------
        // Referências
        // ---------------------------------------------------------------
        [Header("Referências")]
        [SerializeField] private BattleManager battleManager;
        [SerializeField] private BoardManager boardManager;
 
        // ---------------------------------------------------------------
        // Match - Ofensivos
        // ---------------------------------------------------------------
        [Header("Match - Ofensivos")]
        [Tooltip("Também usado pelo bloco Might Sword")]
        [SerializeField] private AudioClip sword;
        [Tooltip("Também usado pelo bloco Might Bow")]
        [SerializeField] private AudioClip bowShot;
        [Tooltip("Também usado pelo bloco Might Battle Potion")]
        [SerializeField] private AudioClip vial;
 
        // ---------------------------------------------------------------
        // Match - Defensivo e suporte
        // ---------------------------------------------------------------
        [Header("Match - Defensivo e Suporte")]
        [SerializeField] private AudioClip shield;
        [SerializeField] private AudioClip crystal;
        [SerializeField] private AudioClip gold;
        [SerializeField] private AudioClip heal;
 
        // ---------------------------------------------------------------
        // Ações do jogo
        // ---------------------------------------------------------------
        [Header("Ações do jogo")]
        [SerializeField] private AudioClip cancel;
        [Tooltip("Som de ferida do herói (toca junto com Monster Attack)")]
        [SerializeField] private AudioClip heroHurt;
        [Tooltip("Ataque do monstro (toca junto com Hero Hurt)")]
        [SerializeField] private AudioClip monsterAttack;
        [Tooltip("Rugido quando o inimigo é ferido")]
        [SerializeField] private AudioClip enemyHurt;
        [Tooltip("Barra de especial cheia (toca uma única vez por enchimento)")]
        [SerializeField] private AudioClip special;
        [SerializeField] private AudioClip victory;
        [SerializeField] private AudioClip defeat;
 
        // ---------------------------------------------------------------
        // Poderes especiais
        // ---------------------------------------------------------------
        [Header("Poder especial - Guerreira")]
        [SerializeField] private AudioClip warriorShout;
        [SerializeField] private AudioClip warriorSlash;
        [Tooltip("Fera gritando (também usada pela Arqueira)")]
        [SerializeField] private AudioClip beastRoar;
 
        [Header("Poder especial - Arqueira")]
        [SerializeField] private AudioClip archerShout;
        [SerializeField] private AudioClip archerShot;
 
        [Header("Poder especial - Mago")]
        [SerializeField] private AudioClip mageShout;
        [SerializeField] private AudioClip mageSpell;
 
        // ---------------------------------------------------------------
        // Chain
        // ---------------------------------------------------------------
        [Header("Feedback de Chain")]
        [SerializeField] private AudioClip chainAwesome;        // 3x
        [SerializeField] private AudioClip chainEpic;           // 5x
        [SerializeField] private AudioClip chainMemorable;      // 7x
        [SerializeField] private AudioClip chainUnforgettable;  // 10x
        [SerializeField] private AudioClip chainUnimaginable;   // 12x
 
        // ---------------------------------------------------------------
        // Estado interno
        // ---------------------------------------------------------------
        private int lastHeroHP = -1;
        private bool specialFullPlayed = false;   // trava: "special cheio" só uma vez
        private bool archerRoarPending = false;   // Arqueira: fera após o 1º match de flecha
 
        // ---------------------------------------------------------------
        // Ciclo de vida
        // ---------------------------------------------------------------
 
        private void OnEnable()
        {
            if (battleManager != null)
            {
                battleManager.OnBattleStarted += HandleBattleStarted;
                battleManager.OnEnergyChanged += HandleEnergyChanged;
                battleManager.OnStepResolved += HandleStepResolved;
                battleManager.OnEnemyCounterAttack += HandleEnemyCounterAttack;
                battleManager.OnVictory += HandleVictory;
                battleManager.OnDefeat += HandleDefeat;
                battleManager.OnSpecialAbilityUsed += HandleSpecialAbilityUsed;
                battleManager.OnSpecialAbilityEnded += HandleSpecialAbilityEnded;
            }
 
            if (boardManager != null)
            {
                boardManager.OnChainStep += HandleChainStep;
                boardManager.OnInvalidMove += HandleInvalidMove;
            }
        }
 
        private void OnDisable()
        {
            if (battleManager != null)
            {
                battleManager.OnBattleStarted -= HandleBattleStarted;
                battleManager.OnEnergyChanged -= HandleEnergyChanged;
                battleManager.OnStepResolved -= HandleStepResolved;
                battleManager.OnEnemyCounterAttack -= HandleEnemyCounterAttack;
                battleManager.OnVictory -= HandleVictory;
                battleManager.OnDefeat -= HandleDefeat;
                battleManager.OnSpecialAbilityUsed -= HandleSpecialAbilityUsed;
                battleManager.OnSpecialAbilityEnded -= HandleSpecialAbilityEnded;
            }
 
            if (boardManager != null)
            {
                boardManager.OnChainStep -= HandleChainStep;
                boardManager.OnInvalidMove -= HandleInvalidMove;
            }
        }
 
        // ---------------------------------------------------------------
        // Handlers de batalha
        // ---------------------------------------------------------------
 
        private void HandleBattleStarted()
        {
            specialFullPlayed = false;
            archerRoarPending = false;
        }

        /// <summary>
        /// Toca o som de "special cheio" uma única vez ao encher.
        /// Só rearma quando a barra deixar de estar cheia (uso do especial).
        /// </summary>
        private void HandleEnergyChanged(int current, int max)
        {
            bool isFull = max > 0 && current >= max;
 
            if (isFull && !specialFullPlayed)
            {
                specialFullPlayed = true;
                Play(special);
            }
            else if (!isFull)
            {
                specialFullPlayed = false;
            }
        }
 
        /// <summary>Contra-ataque: ferida do herói + ataque do monstro, simultâneos.</summary>
        private void HandleEnemyCounterAttack(int damage)
        {
            Play(heroHurt);
            Play(monsterAttack);
        }

        private void HandleStepResolved(CombatResult result, int chainIndex)
        {
            if (result.totalDamageToEnemy > 0f)
                Play(enemyHurt);
        }

        private void HandleVictory(int goldGained, int crystalsGained)
        {
            Play(victory);
        }
 
        private void HandleDefeat()
        {
            Play(defeat);
        }
 
        private void HandleInvalidMove()
        {
            Play(cancel);
        }
 
        // ---------------------------------------------------------------
        // Poder especial: grito + som de ação ao mesmo tempo
        // ---------------------------------------------------------------
 
        private void HandleSpecialAbilityUsed()
        {
            if (battleManager == null || battleManager.heroData == null) return;
 
            switch (battleManager.heroData.specialAbilityType)
            {
                case SpecialAbilityType.GreatSlice: // Guerreira: grito + slash + fera
                    Play(warriorShout);
                    Play(warriorSlash);
                    Play(beastRoar);
                    break;
 
                case SpecialAbilityType.TargetShot: // Arqueira: grito + tiro; fera depois
                    Play(archerShout);
                    Play(archerShot);
                    archerRoarPending = true;
                    break;
 
                case SpecialAbilityType.BubbleFolding: // Mago: grito + magia
                    Play(mageShout);
                    Play(mageSpell);
                    break;
            }
        }
 
        private void HandleSpecialAbilityEnded()
        {
            archerRoarPending = false;
        }
 
          // ---------------------------------------------------------------
        // Chain: voz por marco (3x, 5x, 7x, 10x, 12x)
        // ---------------------------------------------------------------
 
        private void PlayChainFeedback(int chainIndex)
        {
            // chainIndex começa em 1 no primeiro elo (ajuste para chainIndex + 1 se começar em 0)
            AudioClip clip = null;

            switch (chainIndex)
            {
                case 3: clip = chainAwesome; break;
                case 5: clip = chainEpic; break;
                case 7: clip = chainMemorable; break;
                case 10: clip = chainUnforgettable; break;
                case 12: clip = chainUnimaginable; break;
            }

            if (clip != null)
                Play(clip);
        }

        // ---------------------------------------------------------------
        // Matches: um som por tipo, sem repetir dentro do mesmo elo
        // ---------------------------------------------------------------

        private void HandleChainStep(List<MatchGroup> matches, int chainIndex)
        {
            if (matches == null || matches.Count == 0) return;

            PlayChainFeedback(chainIndex);

            var played = new HashSet<AudioClip>();
            bool hadBowMatch = false;

            foreach (MatchGroup group in matches)
            {
                if (group == null || group.blocks == null || group.blocks.Count == 0)
                    continue;

                BlockBase sample = group.blocks[0];

                switch (sample)
                {
                    case OffensiveBlock offensive:
                        switch (offensive.offensiveType)
                        {
                            case OffensiveBlockType.Espada:
                                PlayOnce(sword, played);
                                break;
                            case OffensiveBlockType.Flecha:
                                PlayOnce(bowShot, played);
                                hadBowMatch = true;
                                break;
                            case OffensiveBlockType.Pocao:
                                PlayOnce(vial, played);
                                break;
                        }
                        break;

                    case SupportBlock support:
                        switch (support.supportType)
                        {
                            case SupportBlockType.Cura:
                                PlayOnce(heal, played);
                                break;
                            case SupportBlockType.Ouro:
                                PlayOnce(gold, played);
                                break;
                            case SupportBlockType.Cristal:
                                PlayOnce(crystal, played);
                                break;
                        }
                        break;

                    case ShieldBlock:
                        PlayOnce(shield, played);
                        break;
                }
            }

            // Arqueira: rugido da fera no primeiro match de flecha após o especial
            if (archerRoarPending && hadBowMatch)
            {
                archerRoarPending = false;
                Play(beastRoar);
            }
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------

        private void Play(AudioClip clip)
        {
            if (clip == null) return;
            AudioManager.Instance?.PlaySfx(clip);
        }

        private void PlayOnce(AudioClip clip, HashSet<AudioClip> played)
        {
            if (clip == null) return;
            if (!played.Add(clip)) return; // já tocou neste elo

            Play(clip);
        }
    }
}
