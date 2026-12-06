using BlockeonsDratris.Blocks;
using BlockeonsDratris.Data;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockeonsDratris.Board
{
    public class BoardManager : MonoBehaviour
    {
        [Header("Configuração do Grid")]
        public int columns = 7;
        public int rows = 8;
        public float cellSize = 0.5f;
        public Vector2 boardOrigin = Vector2.zero;

        [Header("Referências")]
        public BlockSpawner spawner;
        public BlockVFXController vfxController; // Controlador centralizado de VFX (DOTween)

        [Header("Eventos")]
        public System.Action<List<MatchGroup>, int> OnChainStep; // matches, chainIndex (1-based)
        public System.Action OnBoardStable;
        public System.Action OnInvalidMove; // evento para a parte de som
        public System.Action OnFallAnimationComplete;   // para BattleAudioController
        public System.Action OnMatchAnimationComplete;  // para BattleAudioController

        private BlockBase[,] grid;
        private MatchFinder matchFinder;
        private bool isProcessing = false;

        private BlockBase selectedBlock = null;
        private Vector2 touchStartPos;
        private const float SwipeThreshold = 0.3f;

        private const int MaxSpawnAttempts = 20;

        void Awake()
        {
            grid = new BlockBase[columns, rows];
            matchFinder = new MatchFinder(columns, rows);
        }

        public void SetupBoard()
        {
            for (int c = 0; c < columns; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    SpawnBlockAt(c, r, spawnAboveBoard: true); // nasce acima do tabuleiro para cair animado
                }
            }
            StartCoroutine(AnimateFallToGridPositions()); // queda inicial animada
        }

        /// <summary>
        /// Target Shot: converte em flecha todos os blocos ofensivos do tipo "fraco" do herói
        /// que estão no tabuleiro. Dá um pulso de escala em cada bloco convertido.
        /// Pode gerar matches prontos, que serão resolvidos na próxima jogada do jogador.
        /// </summary>
        public void ConvertWeakBlocksToBoostType(OffensiveBlockType weakType)
        {
            if (grid == null) return;

            for (int c = 0; c < columns; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    OffensiveBlock ob = grid[c, r] as OffensiveBlock;
                    if (ob == null || ob.offensiveType != weakType) continue;

                    if (spawner.ConvertToBoostType(ob))
                        vfxController.PlayConvertPulse(ob.transform);
                }
            }
        }

        public void ClearBoard()
        {
            // Interrompe qualquer swap/chain em andamento (importante no retry,
            // pois a corrotina antiga pode ainda estar rodando e usando o grid velho)
            StopAllCoroutines();
            isProcessing = false;
            selectedBlock = null;

            if (grid != null)
            {
                for (int c = 0; c < columns; c++)
                {
                    for (int r = 0; r < rows; r++)
                    {
                        if (grid[c, r] != null)
                        {
                            Destroy(grid[c, r].gameObject);
                            grid[c, r] = null;
                        }
                    }
                }
            }

            // Segurança extra: qualquer bloco que ainda seja filho deste transform
            // mas não esteja mais referenciado no grid (ex: preso numa animação
            // de swap/queda no momento do retry) também é destruído.

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.GetComponent<BlockBase>() != null)
                    Destroy(child.gameObject);
            }

            grid = new BlockBase[columns, rows];
        }

        /// <summary>Lista dos blocos atualmente no tabuleiro (somente leitura, cópia).</summary>
        public List<BlockBase> GetAllBlocks()
        {
            var list = new List<BlockBase>();
            if (grid == null) return list;

            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                    if (grid[c, r] != null) list.Add(grid[c, r]);

            return list;
        }

        // Ajuste da função, pois antes ela eliminava blocos com match previo,
        // logo após o primeiro swipe do jogo. Isso elimina as "ilhas gigantes" que formavam um bloco compacto,
        // porque a única forma de ter uma ilha conectada em formato irregular (tipo L ou T)
        // sem ser detectada por essa checagem seria via diagonais.
        private void SpawnBlockAt(int c, int r, bool spawnAboveBoard = false)
        {
            GameObject obj = null;
            BlockBase block = null;
            int attempts = 0;

            do
            {
                if (obj != null)
                {
                    Destroy(obj);
                }

                obj = spawner.SpawnRandomBlock(transform);
                block = obj.GetComponent<BlockBase>();
                attempts++;

                // Coloca temporariamente no grid lógico para poder checar com o MatchFinder real
                grid[c, r] = block;
                block.SetGridPosition(c, r);
            }
            while (attempts < MaxSpawnAttempts && CreatesPrematureMatch(c, r));

            // Se for spawn inicial ou refill pós-match, nasce acima do tabuleiro
            Vector3 finalPos = GridToWorld(c, r);
            if (spawnAboveBoard)
            {
                Vector3 spawnPos = finalPos + Vector3.up * (rows * cellSize);
                block.SetWorldPosition(spawnPos);
            }
            else
            {
                block.SetWorldPosition(finalPos);
            }

            grid[c, r] = block;
        }

        // Usa o MatchFinder real (mesma lógica de flood fill do jogo) para checar
        // se a célula recém-preenchida participa de algum grupo >= 3, considerando
        // TODAS as formas possíveis (linha, L, T, quadrado), não só linha reta.
        private bool CreatesPrematureMatch(int c, int r)
        {
            var matches = matchFinder.FindAllMatches(grid);

            foreach (var group in matches)
            {
                foreach (var b in group.blocks)
                {
                    if (b.column == c && b.row == r)
                        return true; // o bloco novo faz parte de algum match
                }
            }

            return false;
        }

        private Vector3 GridToWorld(int c, int r)
        {
            return new Vector3(boardOrigin.x + c * cellSize, boardOrigin.y + r * cellSize, 0f);
        }

        void Update()
        {
            if (BlockeonsDratris.Core.GamePause.IsPaused) return;

            if (isProcessing)
            {
                ReleaseSelection(); // nada pode ficar selecionado durante o processamento
                return;
            }

            HandleTouchInput();
        }

        void OnEnable()
        {
            BlockeonsDratris.Core.GamePause.OnPauseChanged += HandlePauseChanged;
        }

        void OnDisable()
        {
            BlockeonsDratris.Core.GamePause.OnPauseChanged -= HandlePauseChanged;
        }

        private void HandlePauseChanged(bool paused)
        {
            if (paused) ReleaseSelection();
        }

        private void HandleTouchInput()
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);

                if (touch.phase == TouchPhase.Began)
                {
                    ReleaseSelection(); // segurança: limpa qualquer seleção anterior
                    touchStartPos = touch.position;
                    selectedBlock = GetBlockUnderScreenPoint(touch.position);
                    if (selectedBlock != null) vfxController.StartSelectPulse(selectedBlock.transform);
                }
                else if ((touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) && selectedBlock != null)
                {
                    Vector2 delta = touch.position - touchStartPos;
                    BlockBase blockToSwipe = selectedBlock;
                    ReleaseSelection();               // para o pulso SEMPRE ao soltar
                    TrySwipe(blockToSwipe, delta);
                }
            }
            else if (Input.GetMouseButtonDown(0))
            {
                ReleaseSelection(); // segurança: limpa qualquer seleção anterior
                touchStartPos = Input.mousePosition;
                selectedBlock = GetBlockUnderScreenPoint(Input.mousePosition);
                if (selectedBlock != null) vfxController.StartSelectPulse(selectedBlock.transform);
            }
            else if (Input.GetMouseButtonUp(0) && selectedBlock != null)
            {
                Vector2 delta = (Vector2)Input.mousePosition - touchStartPos;
                BlockBase blockToSwipe = selectedBlock;
                ReleaseSelection();                   // para o pulso SEMPRE ao soltar
                TrySwipe(blockToSwipe, delta);
            }
        }

        private BlockBase GetBlockUnderScreenPoint(Vector2 screenPos)
        {
            Vector3 worldPos = Camera.main.ScreenToWorldPoint(screenPos);
            RaycastHit2D hit = Physics2D.Raycast(worldPos, Vector2.zero);
            if (hit.collider != null)
            {
                return hit.collider.GetComponent<BlockBase>();
            }
            return null;
        }

        private void TrySwipe(BlockBase block, Vector2 delta)
        {
            if (block == null) return;
            if (delta.magnitude < SwipeThreshold) return; // toque simples: só cancela, sem erro sonoro

            int dx = 0, dy = 0;

            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                dx = delta.x > 0 ? 1 : -1;
            else
                dy = delta.y > 0 ? 1 : -1;

            int targetC = block.column + dx;
            int targetR = block.row + dy;

            if (targetC < 0 || targetC >= columns || targetR < 0 || targetR >= rows)
            {
                OnInvalidMove?.Invoke();
                return;
            }

            BlockBase targetBlock = grid[targetC, targetR];
            if (targetBlock == null)
            {
                OnInvalidMove?.Invoke();
                return;
            }

            StartCoroutine(SwapAndResolve(block, targetBlock));
        }

        private void ReleaseSelection()
        {
            if (selectedBlock != null)
            {
                vfxController.StopSelectPulse(selectedBlock.transform);
            }
            selectedBlock = null;
        }

        private IEnumerator SwapAndResolve(BlockBase a, BlockBase b)
        {
            isProcessing = true;

            SwapBlocksInGrid(a, b);
            yield return AnimateSwap(a, b);

            var matches = matchFinder.FindAllMatches(grid);

            if (matches.Count == 0)
            {
                // Desfaz a jogada, pois não gerou nenhum match
                SwapBlocksInGrid(a, b);
                yield return AnimateSwap(a, b);
                isProcessing = false;
                OnInvalidMove?.Invoke(); // efeito sonoro
                yield break;
            }

            yield return ResolveChainLoop(matches);

            isProcessing = false;
            OnBoardStable?.Invoke();
        }

        private void SwapBlocksInGrid(BlockBase a, BlockBase b)
        {
            int ac = a.column, ar = a.row;
            int bc = b.column, br = b.row;

            grid[ac, ar] = b;
            grid[bc, br] = a;

            a.SetGridPosition(bc, br);
            b.SetGridPosition(ac, ar);
        }

        private IEnumerator AnimateSwap(BlockBase a, BlockBase b)
        {
            Vector3 posA = GridToWorld(a.column, a.row);
            Vector3 posB = GridToWorld(b.column, b.row);

            bool doneA = false, doneB = false;

            vfxController.AnimateSwap(a.transform, posA, () => doneA = true);
            vfxController.AnimateSwap(b.transform, posB, () => doneB = true);

            yield return new WaitUntil(() => doneA && doneB);
        }
        private IEnumerator ResolveChainLoop(List<MatchGroup> firstMatches)
        {
            var currentMatches = firstMatches;
            int chainIndex = 1;

            while (currentMatches != null && currentMatches.Count > 0)
            {
                OnChainStep?.Invoke(currentMatches, chainIndex);

                yield return RemoveMatchedBlocks(currentMatches);
                yield return ApplyGravityAndRefill();

                currentMatches = matchFinder.FindAllMatches(grid);
                chainIndex++;
            }
        }

        private IEnumerator RemoveMatchedBlocks(List<MatchGroup> matches)
        {
            bool matchDone = false;

            // Junta todos os blocos de todos os grupos numa única lista
            var blocksToRemove = new List<BlockBase>();
            foreach (var group in matches)
            {
                foreach (var block in group.blocks)
                {
                    if (block != null) blocksToRemove.Add(block);
                }
            }

            if (blocksToRemove.Count == 0)
            {
                OnMatchAnimationComplete?.Invoke();
                yield break;
            }

            vfxController.PlayMatchSequence(blocksToRemove, () =>
            {
                foreach (var block in blocksToRemove)
                {
                    if (block == null) continue;
                    grid[block.column, block.row] = null;
                    Destroy(block.gameObject);
                }
                matchDone = true;
            });

            yield return new WaitUntil(() => matchDone);
            OnMatchAnimationComplete?.Invoke(); // callback para áudio
        }

        private IEnumerator ApplyGravityAndRefill()
        {
            for (int c = 0; c < columns; c++)
            {
                int writeRow = 0;

                for (int r = 0; r < rows; r++)
                {
                    if (grid[c, r] != null)
                    {
                        if (writeRow != r)
                        {
                            BlockBase block = grid[c, r];
                            grid[c, writeRow] = block;
                            grid[c, r] = null;
                            block.SetGridPosition(c, writeRow);
                        }
                        writeRow++;
                    }
                }

                for (int r = writeRow; r < rows; r++)
                {
                    SpawnBlockAt(c, r, spawnAboveBoard: true);
                }
            }

            yield return AnimateFallToGridPositions();
        }

        private IEnumerator AnimateFallToGridPositions()
        {
            var targets = new List<(BlockBase block, Vector3 target)>();

            for (int c = 0; c < columns; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    BlockBase block = grid[c, r];
                    if (block == null) continue;

                    Vector3 target = GridToWorld(c, r);
                    if (block.transform.position != target)
                        targets.Add((block, target));
                }
            }

            if (targets.Count == 0) yield break;

            bool fallDone = false;

            // Converte para o formato que o VFXController espera (Transform, Vector3)
            var fallData = new List<(Transform block, Vector3 targetPos)>();
            foreach (var (block, target) in targets)
            {
                fallData.Add((block.transform, target));
            }

            vfxController.AnimateFall(fallData, () => fallDone = true);

            yield return new WaitUntil(() => fallDone);
            OnFallAnimationComplete?.Invoke(); // callback para áudio
        }
    }
}
