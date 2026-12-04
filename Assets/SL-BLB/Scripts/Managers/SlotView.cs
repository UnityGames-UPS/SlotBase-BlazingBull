using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Spine.Unity;

public class SlotView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [Header("Blazing Bull Symbol Sprites")]
    [Tooltip("Optional transparent sprite for ID 0. The image is hidden when left empty.")]
    [SerializeField] private Sprite blbSpriteBlank;
    [SerializeField] private Sprite blbSpriteSevenRed;         // ID 1
    [SerializeField] private Sprite blbSpriteSevenRedDouble;   // ID 2
    [SerializeField] private Sprite blbSpriteSevenGreen;       // ID 3
    [SerializeField] private Sprite blbSpriteSevenGreenDouble; // ID 4
    [SerializeField] private Sprite blbSpriteSevenBlue;        // ID 5
    [SerializeField] private Sprite blbSpriteSevenBlueDouble;  // ID 6
    [SerializeField] private Sprite blbSpriteBar5;             // ID 7
    [SerializeField] private Sprite blbSpriteBar5Double;       // ID 8
    [SerializeField] private Sprite blbSpriteBar;              // ID 9
    [SerializeField] private Sprite blbSpriteBarDouble;        // ID 10
    [SerializeField] private Sprite blbSpriteSpin;             // ID 11

    [Header("Blazing Bull Symbol Sizes")]
    [Tooltip("Square image size for the regular reel symbols, in canvas units.")]
    [SerializeField] private float blbSymbolSize = 300f;
    [Tooltip("Bull SPIN uses the larger size shown in the landscape reference.")]
    [SerializeField] private float blbSpinSymbolSize = 366f;

    private Sprite[] symbolSprites;

    [Header("Blazing Bull Win Animation Frames")]
    [SerializeField] private List<Sprite> blbFramesSevenRed;         // ID 1
    [SerializeField] private List<Sprite> blbFramesSevenRedDouble;   // ID 2
    [SerializeField] private List<Sprite> blbFramesSevenGreen;       // ID 3
    [SerializeField] private List<Sprite> blbFramesSevenGreenDouble; // ID 4
    [SerializeField] private List<Sprite> blbFramesSevenBlue;        // ID 5
    [SerializeField] private List<Sprite> blbFramesSevenBlueDouble;  // ID 6
    [SerializeField] private List<Sprite> blbFramesBar5;             // ID 7
    [SerializeField] private List<Sprite> blbFramesBar5Double;       // ID 8
    [SerializeField] private List<Sprite> blbFramesBar;              // ID 9
    [SerializeField] private List<Sprite> blbFramesBarDouble;        // ID 10

    private List<Sprite>[] blbWinFramesById;

    [Header("Blazing Bull Spine Overlays")]
    [Tooltip("One Bull graphic per visible cell, ordered by reel and then top to bottom.")]
    [SerializeField] private SkeletonGraphic[] blbBullGraphics;

    [Header("Reel Containers")]
    [SerializeField] private Transform[] reelTransforms;

    [Header("Reel Images - 7 images per reel")]
    [SerializeField] private List<ReelImages> reelImagesList;

    [Header("Spin Settings")]
    [Tooltip("Distance of one scroll step. Match the spacing between adjacent reel icon centers.")]
    [SerializeField] private float symbolHeight = 100f;
    [SerializeField] private float spinSpeed = 2000f;
    [SerializeField] private float reelStartStagger = 0.08f;
    [SerializeField] private float reelStopStagger = 0.12f;

    [Header("Animation Settings - Casino Style")]
    [SerializeField] private float anticipationUpDistance = 20f;
    [SerializeField] private float anticipationUpDuration = 0.12f;

    [Header("Stop Animation Settings")]
    [SerializeField] private float stopOvershootDistance = 50f;
    [SerializeField] private float stopOvershootDuration = 0.20f;
    [SerializeField] private float stopSettleDuration = 0.30f;

    [Header("Quick Spin Settings")]
    [SerializeField] private float quickStopStagger = 0.06f;
    [SerializeField] private float quickStopOvershoot = 20f;
    [SerializeField] private float quickStopDuration = 0.2f;
    [SerializeField] private int minSpinCyclesBeforeStop = 3;


    [Header("Win Animation Settings")]
    [SerializeField] private float winSymbolLoopDuration = 1.5f;
    [SerializeField] private int winSymbolLoopCount = 3;

    [Header("Win Animation Objects — Col 0..2 (each has 3 rows, contains ImageAnimation component)")]
    [Tooltip("GameObject references for win animations. Each should have an ImageAnimation component attached.")]
    [SerializeField] private ColumnOverlays[] winAnimationColumns = new ColumnOverlays[3];

    [Header("BLB Payline Replay")]
    [Tooltip("Line images in server lineIndex order: middle, top, bottom, descending, ascending.")]
    [SerializeField] private Image[] blbWinLineImages = new Image[5];
    [Tooltip("Foreground for winning graphics, under the same reel mask as the line images.")]
    [SerializeField] private RectTransform blbWinSymbolLayer;


    [Header("Symbol Info Card")]
    [SerializeField] private SymbolInfoCard symbolInfoCard;


    private float middlePosition = 0f;
    private float cycleDistance;


    private List<Tween> spinTweens = new List<Tween>();
    private List<int> reelCycleCount = new List<int>();
    private Coroutine winAnimationCoroutine;
    private readonly List<System.Action> restoreBlbWinGraphics = new List<System.Action>();


    internal List<List<int>> currentDisplayMatrix;

    private bool isSpinning;

    #region Initialization

    // The two buffer images above the visible rows occupy indices 0 and 1.
    private const int FirstVisibleImageIndex = 2;
    private const int ImagesPerReel = 7;
    private const int BlbBlankSymbolId = 0;

    private void Awake()
    {
        BuildSymbolSpriteArray();
        InitializeReels();
    }

    private void Start()
    {
        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            BuildSymbolSpriteArray();
        }
        DisableAllOverlays();
    }

    private void DisableAllOverlays()
    {
        DisableColumns(winAnimationColumns);
        HideBlbWinLines();
        if (symbolInfoCard) symbolInfoCard.HideCard();
    }

    private void SetupSymbolButtons(int reelCount, int rowCount)
    {
        for (int col = 0; col < reelCount; col++)
        {
            var images = reelImagesList[col].images;
            for (int row = 0; row < rowCount; row++)
            {
                Image image = images[FirstVisibleImageIndex + row];
                SymbolButtonHandler button = image.GetComponent<SymbolButtonHandler>();
                if (button == null)
                {
                    button = image.gameObject.AddComponent<SymbolButtonHandler>();
                }
                button.Init(col, row, this);
            }
        }
    }

    internal void HideSymbolInfoCard()
    {
        if (symbolInfoCard != null) symbolInfoCard.HideCard();
    }

    internal void OnBetChanged()
    {
        if (symbolInfoCard != null && symbolInfoCard.gameObject.activeSelf)
        {
            symbolInfoCard.RefreshCard(gameManager);
        }
    }

    internal void OnSymbolClicked(int col, int row, RectTransform symbolRect)
    {
        if (isSpinning)
        {
            if (symbolInfoCard != null) symbolInfoCard.HideCard();
            return;
        }

        if (currentDisplayMatrix == null || col >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[col].Count)
        {
            return;
        }

        int symbolId = currentDisplayMatrix[col][row];
        if (symbolInfoCard != null)
        {
            symbolInfoCard.ShowCard(symbolId, col, row, symbolRect, gameManager);
        }
    }

    private static void DisableColumns(ColumnOverlays[] cols)
    {
        if (cols == null) return;
        foreach (var col in cols)
            if (col?.rows != null)
                foreach (var go in col.rows)
                    if (go) go.SetActive(false);
    }

    private GameObject GetWinAnimationObject(int col, int row)
    {
        if (winAnimationColumns == null || col < 0 || col >= winAnimationColumns.Length) return null;

        var rows = winAnimationColumns[col]?.rows;
        return rows != null && row >= 0 && row < rows.Length ? rows[row] : null;
    }

    private void BuildSymbolSpriteArray()
    {
        // The array index is the server symbol ID.
        symbolSprites = new[]
        {
            blbSpriteBlank,
            blbSpriteSevenRed, blbSpriteSevenRedDouble,
            blbSpriteSevenGreen, blbSpriteSevenGreenDouble,
            blbSpriteSevenBlue, blbSpriteSevenBlueDouble,
            blbSpriteBar5, blbSpriteBar5Double,
            blbSpriteBar, blbSpriteBarDouble,
            blbSpriteSpin
        };

        // Bull SPIN uses Spine. Regular animation frames use the same IDs as their sprites.
        blbWinFramesById = new[]
        {
            null,
            blbFramesSevenRed, blbFramesSevenRedDouble,
            blbFramesSevenGreen, blbFramesSevenGreenDouble,
            blbFramesSevenBlue, blbFramesSevenBlueDouble,
            blbFramesBar5, blbFramesBar5Double,
            blbFramesBar, blbFramesBarDouble
        };

        // The optional blank sprite can be unassigned.
        for (int i = BlbBlankSymbolId + 1; i < symbolSprites.Length; i++)
        {
            if (symbolSprites[i] == null)
            {
                Debug.LogError($"[SlotView] Symbol sprite at index {i} is not assigned in inspector!");
            }
        }
    }

    private void InitializeReels()
    {
        cycleDistance = symbolHeight;
        middlePosition = 0f;

        int reelCount = gameManager?.gameConfig?.reelCount ?? reelTransforms?.Length ?? 0;
        int rowCount = gameManager?.gameConfig?.rowCount ?? 3;

        currentDisplayMatrix = new List<List<int>>(reelCount);
        for (int col = 0; col < reelCount; col++)
        {
            currentDisplayMatrix.Add(new List<int>(new int[rowCount]));
        }
        ResetReelCycleCounts(reelCount);
    }

    private void ResetReelCycleCounts(int reelCount)
    {
        reelCycleCount.Clear();
        for (int col = 0; col < reelCount; col++)
        {
            reelCycleCount.Add(0);
        }
    }

    internal void SetInitialMatrix(List<List<int>> matrix)
    {
        var config = gameManager?.gameConfig;
        int reelCount = config?.reelCount ?? reelCycleCount.Count;
        int rowCount = config?.rowCount ?? 3;

        if (reelCount <= 0 || rowCount <= 0 || rowCount > ImagesPerReel - FirstVisibleImageIndex ||
            matrix?.Count != reelCount || reelTransforms == null || reelTransforms.Length < reelCount ||
            reelImagesList == null || reelImagesList.Count < reelCount)
        {
            Debug.LogError($"[SlotView] Opening grid requires {reelCount} reels and {rowCount} visible rows.");
            return;
        }

        // Validate the left-to-right reel bindings before applying any symbols.
        for (int col = 0; col < reelCount; col++)
        {
            var reel = reelTransforms[col];
            var images = reelImagesList[col]?.images;
            if (matrix[col]?.Count != rowCount || reel == null || images?.Count != ImagesPerReel ||
                images.Exists(image => image == null || !image.transform.IsChildOf(reel)))
            {
                Debug.LogError($"[SlotView] Opening grid column {col} must match its reel and seven image bindings.");
                return;
            }
        }

        BuildSymbolSpriteArray();
        currentDisplayMatrix = matrix;
        ResetReelCycleCounts(reelCount);

        // Initialize button tint before applying the opening symbols and blank alpha.
        SetupSymbolButtons(reelCount, rowCount);
        for (int col = 0; col < reelCount; col++)
        {
            SetReelSymbols(col, matrix[col], true);
        }
    }

    #endregion

    #region Symbol Display

    private void SetReelSymbols(int columnIndex, List<int> visibleSymbolIds, bool isInitial = false)
    {
        if (columnIndex >= reelImagesList.Count)
        {
            Debug.LogError($"SetReelSymbols: Invalid column index {columnIndex}, max is {reelImagesList.Count - 1}");
            return;
        }

        int rowCount = (gameManager != null && gameManager.gameConfig != null) ? gameManager.gameConfig.rowCount : 3;

        if (visibleSymbolIds == null || visibleSymbolIds.Count != rowCount)
        {
            Debug.LogError($"SetReelSymbols: Invalid visibleSymbolIds count {visibleSymbolIds?.Count}, expected {rowCount}");
            return;
        }

        var reel = reelImagesList[columnIndex];

        if (reel.images == null || reel.images.Count != 7)
        {
            Debug.LogError($"SetReelSymbols: Reel {columnIndex} has invalid image count {reel.images?.Count}, expected 7");
            return;
        }

        for (int row = 0; row < rowCount; row++)
        {
            int imageIndex = FirstVisibleImageIndex + row;
            if (imageIndex < reel.images.Count)
            {
                SetSymbolImage(reel.images[imageIndex], GetSymbolSprite(visibleSymbolIds[row]), isPayingRow: true);
            }
        }

        // Extend the pattern beyond the landed rows. The reel mask clips the buffer sprites.
        int lastVisibleImageIndex = FirstVisibleImageIndex + rowCount - 1;
        FillBlbBuffer(reel.images, FirstVisibleImageIndex, -1, visibleSymbolIds[0] == BlbBlankSymbolId);
        FillBlbBuffer(reel.images, lastVisibleImageIndex, 1, visibleSymbolIds[rowCount - 1] == BlbBlankSymbolId);

        if (isInitial && reelTransforms[columnIndex] != null)
        {
            reelTransforms[columnIndex].localPosition = new Vector3(
                reelTransforms[columnIndex].localPosition.x,
                middlePosition,
                0
            );
        }
    }

    private void FillBlbBuffer(List<Image> images, int edgeIndex, int step, bool previousWasBlank)
    {
        Sprite blankSprite = GetSymbolSprite(BlbBlankSymbolId);
        for (int i = edgeIndex + step; i >= 0 && i < images.Count; i += step)
        {
            bool isBlank = !previousWasBlank;
            SetSymbolImage(images[i], isBlank ? blankSprite : GetFillerSprite());
            previousWasBlank = isBlank;
        }
    }

    private void SetSymbolImage(Image image, Sprite sprite, bool isPayingRow = false)
    {
        image.sprite = sprite;
        // Suppress the default Image quad if a sprite assignment is missing.
        image.canvasRenderer.SetAlpha(sprite == null ? 0f : 1f);

        // Resize with the sprite so Bull SPIN keeps its larger artwork as it moves between rows.
        float symbolSize = sprite != null && sprite == blbSpriteSpin ? blbSpinSymbolSize : blbSymbolSize;
        image.rectTransform.sizeDelta = Vector2.one * symbolSize;

        // The rectangles overlap adjacent blanks, so only real symbols in visible rows receive clicks.
        image.raycastTarget = isPayingRow && sprite != null && sprite != blbSpriteBlank;
    }

    private Sprite GetFillerSprite()
    {
        // BLB IDs 1–10 are regular filler. The buffer inserts blank ID 0 separately.
        return GetSymbolSprite(Random.Range(1, 11));
    }

    private Sprite GetSymbolSprite(int symbolId)
    {
        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            BuildSymbolSpriteArray();
        }

        if (symbolSprites == null || symbolSprites.Length == 0)
        {
            Debug.LogError("[SlotView] symbolSprites array is null or empty after BuildSymbolSpriteArray!");
            return null;
        }

        // A missing optional BLB blank sprite is represented by a hidden image.
        if (symbolId == BlbBlankSymbolId) return symbolSprites[BlbBlankSymbolId];

        if (symbolId < 0 || symbolId >= symbolSprites.Length)
        {
            Debug.LogWarning($"[SlotView] Invalid symbolId {symbolId}, using default sprite 0. Total sprites: {symbolSprites.Length}");
            return symbolSprites[0];
        }

        if (symbolSprites[symbolId] == null)
        {
            Debug.LogError($"[SlotView] Symbol sprite for ID {symbolId} is null!");
            return symbolSprites[0];
        }

        return symbolSprites[symbolId];
    }

    #endregion

    #region Spin Animation

    internal void StartSpin()
    {
        if (isSpinning) return;

        if (symbolInfoCard != null) symbolInfoCard.HideCard();

        isSpinning = true;
        KillAllTweens();

        DisableAllOverlays();

        for (int i = 0; i < reelCycleCount.Count; i++)
        {
            reelCycleCount[i] = 0;
        }

        if (gameManager?.gameConfig?.bonusWheel != null && reelCycleCount.Count > 0)
            AudioManager.Instance?.PlayBlbReelSpinning();

        for (int col = 0; col < reelCycleCount.Count; col++)
        {
            StartReelCycleWithDelay(col, col * reelStartStagger);
        }
    }

    private void StartReelCycleWithDelay(int columnIndex, float delay)
    {
        if (columnIndex >= reelTransforms.Length) return;

        Transform slotTransform = reelTransforms[columnIndex];

        Sequence startSequence = DOTween.Sequence();

        if (delay > 0)
        {
            startSequence.AppendInterval(delay);
        }

        startSequence.Append(
            slotTransform.DOLocalMoveY(middlePosition + anticipationUpDistance, anticipationUpDuration)
                .SetEase(Ease.OutQuad)
        );

        startSequence.Append(
            slotTransform.DOLocalMoveY(middlePosition, anticipationUpDuration * 0.5f)
                .SetEase(Ease.InQuad)
        );

        startSequence.OnComplete(() => {
            if (isSpinning)
            {
                StartReelCycle(columnIndex);
            }
        });

        startSequence.Play();

        if (spinTweens.Count <= columnIndex)
            spinTweens.Add(startSequence);
        else
            spinTweens[columnIndex] = startSequence;
    }

    private void StartReelCycle(int columnIndex)
    {
        if (columnIndex >= reelTransforms.Length) return;
        if (!isSpinning) return;

        Transform slotTransform = reelTransforms[columnIndex];

        slotTransform.localPosition = new Vector3(slotTransform.localPosition.x, middlePosition, 0);

        float currentSpeed = spinSpeed;

        float cycleDuration = symbolHeight / currentSpeed;

        Sequence cycleSequence = DOTween.Sequence();

        cycleSequence.Append(
            slotTransform.DOLocalMoveY(middlePosition - symbolHeight, cycleDuration)
                .SetEase(Ease.Linear)
        );

        cycleSequence.OnComplete(() => {
            if (isSpinning)
            {
                CycleReelSymbols(columnIndex);

                if (columnIndex < reelCycleCount.Count)
                {
                    reelCycleCount[columnIndex]++;
                }

                StartReelCycle(columnIndex);
            }
        });

        cycleSequence.Play();

        if (spinTweens.Count <= columnIndex)
            spinTweens.Add(cycleSequence);
        else
            spinTweens[columnIndex] = cycleSequence;
    }

    private void CycleReelSymbols(int columnIndex)
    {
        var reel = reelImagesList[columnIndex];
        if (reel.images == null || reel.images.Count != 7) return;

        // The old top image moves to index 1. Insert its opposite at the new top.
        Sprite blankSprite = GetSymbolSprite(BlbBlankSymbolId);
        Sprite nextSprite = reel.images[0].sprite != blankSprite ? blankSprite : GetFillerSprite();

        int endOfPayingRows = FirstVisibleImageIndex + (gameManager?.gameConfig?.rowCount ?? 3);
        for (int i = 6; i > 0; i--)
        {
            bool isPayingRow = i >= FirstVisibleImageIndex && i < endOfPayingRows;
            SetSymbolImage(reel.images[i], reel.images[i - 1].sprite, isPayingRow);
        }

        SetSymbolImage(reel.images[0], nextSprite);
    }

    #endregion

    #region Stop Spin

    internal void StopSpin(List<List<int>> resultMatrix, System.Action onComplete)
    {
        if (!isSpinning)
        {
            currentDisplayMatrix = resultMatrix;
            for (int col = 0; col < reelCycleCount.Count; col++)
            {
                SetReelSymbols(col, resultMatrix[col], false);
                PlayBlbReelStopCue(resultMatrix[col]);
                PlayStopAnimationsForColumn(col);
            }
            onComplete?.Invoke();
            return;
        }

        StartCoroutine(StopSpinSequence(resultMatrix, onComplete, false));
    }

    private IEnumerator StopSpinSequence(List<List<int>> resultMatrix, System.Action onComplete, bool isQuickStop)
    {
        currentDisplayMatrix = resultMatrix;

        while (true)
        {
            bool allReelsReady = true;
            for (int col = 0; col < reelCycleCount.Count; col++)
            {
                if (reelCycleCount[col] < minSpinCyclesBeforeStop)
                {
                    allReelsReady = false;
                    break;
                }
            }

            if (allReelsReady) break;
            yield return null;
        }

        float stagger = isQuickStop ? quickStopStagger : reelStopStagger;

        int reelsStillSettling = reelCycleCount.Count;
        for (int col = 0; col < reelCycleCount.Count; col++)
        {
            float delay = col * stagger;
            StartCoroutine(StopSingleReel(col, resultMatrix[col], delay, isQuickStop, () => reelsStillSettling--));
        }

        // The final reel's idle must start before the win presentation clears Bull idles.
        yield return new WaitUntil(() => reelsStillSettling == 0);

        isSpinning = false;

        onComplete?.Invoke();
    }

    private IEnumerator StopSingleReel(int columnIndex, List<int> targetSymbols, float delay, bool isQuickStop, System.Action onSettled)
    {
        if (delay > 0)
        {
            yield return new WaitForSeconds(delay);
        }

        if (columnIndex < spinTweens.Count && spinTweens[columnIndex] != null)
        {
            spinTweens[columnIndex].Kill();
        }

        Transform slotTransform = reelTransforms[columnIndex];

        SetReelSymbols(columnIndex, targetSymbols, false);

        float currentY = slotTransform.localPosition.y;
        float targetY = middlePosition;
        float offset = (currentY - targetY) % cycleDistance;
        if (offset < 0) offset += cycleDistance;

        slotTransform.localPosition = new Vector3(
            slotTransform.localPosition.x,
            targetY + offset,
            0
        );

        // Play the cue as the final symbols lock in, before the reel bounces.
        PlayBlbReelStopCue(targetSymbols);

        if (isQuickStop)
        {
            Sequence quickStopSequence = DOTween.Sequence();

            quickStopSequence.Append(
                slotTransform.DOLocalMoveY(middlePosition - quickStopOvershoot, quickStopDuration * 0.3f)
                    .SetEase(Ease.OutQuad)
            );

            quickStopSequence.Append(
                slotTransform.DOLocalMoveY(middlePosition, quickStopDuration * 0.7f)
                    .SetEase(Ease.InOutQuad)
            );

            quickStopSequence.OnComplete(() => PlayStopAnimationsForColumn(columnIndex));

            spinTweens[columnIndex] = quickStopSequence;
        }
        else
        {
            Sequence stopSequence = DOTween.Sequence();

            stopSequence.Append(
                slotTransform.DOLocalMoveY(middlePosition - stopOvershootDistance, stopOvershootDuration)
                    .SetEase(Ease.OutQuad)
            );

            stopSequence.Append(
                slotTransform.DOLocalMoveY(middlePosition, stopSettleDuration)
                    .SetEase(Ease.InOutQuad)
            );

            stopSequence.OnComplete(() => PlayStopAnimationsForColumn(columnIndex));

            spinTweens[columnIndex] = stopSequence;
        }

        yield return spinTweens[columnIndex].WaitForCompletion();
        onSettled();
    }

    private void PlayBlbReelStopCue(List<int> landedSymbols)
    {
        // The first reel to lock in ends the spin loop before its stop cue.
        var audio = AudioManager.Instance;
        var bonusWheel = gameManager?.gameConfig?.bonusWheel;
        if (audio == null || bonusWheel == null) return;

        audio.StopBlbReelSpinning();
        audio.PlayReelStop(landedSymbols.Contains(bonusWheel.symbolId));
    }

    #endregion

    #region Quick Spin

    internal void QuickStop(List<List<int>> resultMatrix, System.Action onComplete = null)
    {
        if (!isSpinning)
        {
            currentDisplayMatrix = resultMatrix;
            for (int col = 0; col < reelCycleCount.Count; col++)
            {
                if (col < reelTransforms.Length)
                {
                    SetReelSymbols(col, resultMatrix[col], false);
                    reelTransforms[col].localPosition = new Vector3(
                        reelTransforms[col].localPosition.x,
                        middlePosition,
                        0
                    );
                    PlayBlbReelStopCue(resultMatrix[col]);
                    PlayStopAnimationsForColumn(col);
                }
            }
            
            onComplete?.Invoke();
            return;
        }

        StartCoroutine(StopSpinSequence(resultMatrix, onComplete, true));
    }

    #endregion

    #region Stop Symbol Animations

    private void PlayStopAnimationsForColumn(int col)
    {
        if (currentDisplayMatrix == null || col >= currentDisplayMatrix.Count) return;

        var bonusWheel = gameManager?.gameConfig?.bonusWheel;
        if (bonusWheel == null) return;

        var landedSymbols = currentDisplayMatrix[col];
        for (int row = 0; row < landedSymbols.Count; row++)
        {
            if (landedSymbols[row] != bonusWheel.symbolId) continue;

            var graphic = GetBlbBullGraphic(col, row);
            Image symbolImage = reelImagesList[col].images[FirstVisibleImageIndex + row];
            PlayBlbBull(graphic, symbolImage, "idle", loop: true);
        }
    }

    #endregion

    #region Win Line Animation

    internal void ShowWinLineAnimation(List<WinLine> winLines, System.Action onComplete,
        BlbBonusWheelResult bonusWheel = null)
    {
        // A wheel-only result has trigger cells even when the paid line list is empty.
        if (gameManager?.gameConfig?.bonusWheel == null ||
            (bonusWheel == null && (winLines == null || winLines.Count == 0)))
        {
            onComplete?.Invoke();
            return;
        }

        if (winAnimationCoroutine != null) StopCoroutine(winAnimationCoroutine);
        winAnimationCoroutine = StartCoroutine(PlayTwoPhaseWinLines(winLines ?? new List<WinLine>(), onComplete, bonusWheel));
    }

    private IEnumerator PlayTwoPhaseWinLines(List<WinLine> winLines, System.Action onComplete, BlbBonusWheelResult bonusWheel)
    {
        // Quick Stop can request the win presentation while a reel is still settling.
        if (isSpinning)
        {
            yield return new WaitUntil(() => !isSpinning);
        }
        KillWinTweens(false);

        // ==========================================
        // PHASE 1: Show all winning icons at once
        // ==========================================
        HashSet<int> allWinPositions = new HashSet<int>();
        foreach (var winLine in winLines)
        {
            if (winLine.positions != null)
            {
                foreach (int flatIndex in winLine.positions)
                {
                    allWinPositions.Add(flatIndex);
                }
            }
        }

        if (bonusWheel != null) allWinPositions.UnionWith(bonusWheel.positions);

        Debug.Log($"[PlayTwoPhaseWinLines] Phase 1: Showing all {allWinPositions.Count} winning icons at once for {winLines.Count} win lines");

        // The Bull cue takes priority when any winning cell is a Bull or the wheel triggered.
        bool playBullCue = bonusWheel != null || HasBlbBullWin(allWinPositions);
        AudioManager.Instance?.PlayWinLinePhase1Start(playBullCue);

        // Bonus winners keep looping behind the wheel after the first pass signals completion.
        bool hasWinAnimation = true;
        bool keepPlaying = bonusWheel != null;
        yield return AnimateBlbWinPositions(allWinPositions, () => hasWinAnimation = false, keepPlaying: keepPlaying);

        if (keepPlaying)
        {
            winAnimationCoroutine = null;
            onComplete?.Invoke();
            yield break;
        }

        KillWinTweens(false);

        // Settle the paid win and unlock Spin before starting the individual line replay.
        onComplete?.Invoke();

        if (!hasWinAnimation || gameManager.isAutoPlaying) yield break;

        yield return ReplayWinLines(winLines);
    }

    /// <summary>
    /// Clears the background win animations after the wheel popup fades.
    /// Manual spins also replay the paid and wheel-triggering paylines.
    /// </summary>
    internal void FinishBlbBonusWheelWinLines(SpinResult result, bool replayIndividualLines)
    {
        if (gameManager?.gameConfig?.bonusWheel == null || result?.blbBonusWheel == null) return;

        KillWinTweens();
        if (!replayIndividualLines) return;

        // Preserve the server's order within the paid lines and then within the wheel lines.
        var replayLines = result.winLines != null ? new List<WinLine>(result.winLines) : new List<WinLine>();
        var triggerPositions = new HashSet<int>(result.blbBonusWheel.positions);
        var config = gameManager.gameConfig;
        foreach (int lineId in result.blbBonusWheel.lineIndexes)
        {
            if (config.paylines == null || lineId < 0 || lineId >= config.paylines.Count) continue;

            var rows = config.paylines[lineId];
            var positions = new List<int>(rows.Count);
            for (int col = 0; col < rows.Count; col++)
            {
                int position = rows[col] * config.reelCount + col;
                if (triggerPositions.Contains(position)) positions.Add(position);
            }

            if (positions.Count > 0)
            {
                // The wheel has one prize for the round. These lines are only for the replay.
                replayLines.Add(new WinLine { lineId = lineId, positions = positions });
            }
        }

        if (replayLines.Count == 0) return;

        winAnimationCoroutine = StartCoroutine(ReplayWinLines(replayLines));
    }

    // Phase 2 is shared by the regular replay and the replay after a BLB wheel award.
    private IEnumerator ReplayWinLines(List<WinLine> winLines)
    {
        while (true)
        {
            foreach (var winLine in winLines)
            {
                if (winLine.positions == null || winLine.positions.Count == 0) continue;

                KillWinTweens(false);
                bool showInForeground = ShowBlbWinLine(winLine.lineId);
                yield return AnimateBlbWinPositions(winLine.positions, showInForeground: showInForeground);
            }
        }
    }

    private bool ShowBlbWinLine(int lineId)
    {
        if (blbWinSymbolLayer == null || blbWinLineImages == null ||
            lineId < 0 || lineId >= blbWinLineImages.Length) return false;

        Image line = blbWinLineImages[lineId];
        if (line == null) return false;

        // The graphic covers the full payline. Result positions drive only the symbol animations.
        line.gameObject.SetActive(true);
        return true;
    }

    private void HideBlbWinLines()
    {
        if (blbWinLineImages == null) return;

        foreach (var line in blbWinLineImages)
        {
            if (line != null) line.gameObject.SetActive(false);
        }
    }

    private void RaiseBlbWinGraphic(RectTransform graphic)
    {
        Transform parent = graphic.parent;
        int siblingIndex = graphic.GetSiblingIndex();
        Vector2 anchorMin = graphic.anchorMin;
        Vector2 anchorMax = graphic.anchorMax;
        Vector2 sizeDelta = graphic.sizeDelta;
        Vector3 anchoredPosition = graphic.anchoredPosition3D;
        Vector3 localScale = graphic.localScale;
        Quaternion localRotation = graphic.localRotation;
        Vector2 size = graphic.rect.size;
        Vector3 position = graphic.position;

        // Preserve the landed cell's geometry. The foreground is clipped to the reel opening.
        graphic.SetParent(blbWinSymbolLayer, true);
        graphic.anchorMin = graphic.anchorMax = new Vector2(0.5f, 0.5f);
        graphic.sizeDelta = size;
        graphic.position = position;

        restoreBlbWinGraphics.Add(() =>
        {
            if (graphic == null || parent == null) return;
            graphic.SetParent(parent, false);
            graphic.SetSiblingIndex(siblingIndex);
            graphic.anchorMin = anchorMin;
            graphic.anchorMax = anchorMax;
            graphic.sizeDelta = sizeDelta;
            graphic.anchoredPosition3D = anchoredPosition;
            graphic.localScale = localScale;
            graphic.localRotation = localRotation;
        });
    }

    private bool HasBlbBullWin(IEnumerable<int> positions)
    {
        if (currentDisplayMatrix == null) return false;

        int bullId = gameManager.gameConfig.bonusWheel.symbolId;
        foreach (int position in positions)
        {
            if (!TryGetWinCell(position, out int col, out int row) || col >= currentDisplayMatrix.Count)
                continue;

            var landedSymbols = currentDisplayMatrix[col];
            if (row < landedSymbols.Count && landedSymbols[row] == bullId) return true;
        }

        return false;
    }

    private bool TryGetWinCell(int position, out int col, out int row)
    {
        var config = gameManager?.gameConfig;
        int reelCount = config?.reelCount ?? reelTransforms?.Length ?? 0;
        int rowCount = config?.rowCount ?? 3;
        col = -1;
        row = -1;
        if (position < 0 || reelCount <= 0) return false;

        // Reverse the row-major encoding used by the result converters.
        col = position % reelCount;
        row = position / reelCount;
        return row < rowCount;
    }

    private IEnumerator AnimateBlbWinPositions(IEnumerable<int> flatPositions, System.Action onNoAnimation = null,
        bool showInForeground = false, bool keepPlaying = false)
    {
        int loopCount = gameManager.isAutoPlaying ? 1 : winSymbolLoopCount;
        var startAnimations = new List<System.Action>();
        int completed = 0;

        foreach (int position in new HashSet<int>(flatPositions))
        {
            if (!TryGetWinCell(position, out int col, out int row)) continue;

            Image symbolImage = reelImagesList[col].images[FirstVisibleImageIndex + row];
            int symbolId = currentDisplayMatrix[col][row];

            if (symbolId == gameManager.gameConfig.bonusWheel.symbolId)
            {
                var graphic = GetBlbBullGraphic(col, row);
                if (graphic != null)
                {
                    startAnimations.Add(() =>
                    {
                        if (showInForeground) RaiseBlbWinGraphic(graphic.rectTransform);
                        PlayBlbBullWin(graphic, symbolImage, showInForeground, keepPlaying, () => completed++);
                    });
                }
                continue;
            }

            if (symbolId <= BlbBlankSymbolId || symbolId >= blbWinFramesById.Length) continue;

            List<Sprite> frames = blbWinFramesById[symbolId];
            var frameAnimation = GetWinAnimationObject(col, row)?.GetComponent<ImageAnimation>();
            if (frames == null || frames.Count == 0 || frameAnimation == null) continue;

            startAnimations.Add(() =>
            {
                if (showInForeground) RaiseBlbWinGraphic((RectTransform)frameAnimation.transform);
                PlayBlbWinFrames(frameAnimation, frames, symbolImage, loopCount, showInForeground, keepPlaying, () => completed++);
            });
        }

        if (startAnimations.Count == 0)
        {
            if (onNoAnimation != null) onNoAnimation();
            else yield return new WaitForSeconds(winSymbolLoopDuration);
            yield break;
        }

        foreach (var start in startAnimations)
        {
            start();
        }
        yield return new WaitUntil(() => completed == startAnimations.Count);
    }

    private static void PlayBlbWinFrames(ImageAnimation animation, List<Sprite> frames, Image symbolImage, int loopCount,
        bool showInForeground, bool keepPlaying, System.Action onComplete)
    {
        animation.textureArray = frames;
        animation.doLoopAnimation = keepPlaying || loopCount > 1;
        animation.onLoopComplete = loop =>
        {
            if (loop < loopCount) return;

            animation.onLoopComplete = null;
            if (keepPlaying)
            {
                onComplete();
                return;
            }

            animation.doLoopAnimation = false;
            animation.StopAnimation();
            if (showInForeground && animation.rendererDelegate != null)
            {
                // Keep the winner in front until the whole line finishes.
                animation.rendererDelegate.sprite = symbolImage.sprite;
            }
            else
            {
                animation.gameObject.SetActive(false);
                SetStaticSymbolVisible(symbolImage, true);
            }
            onComplete();
        };

        animation.gameObject.SetActive(true);
        animation.StartAnimation();
        SetStaticSymbolVisible(symbolImage, false);
    }

    private static void SetStaticSymbolVisible(Image image, bool visible)
    {
        // Change only the static graphic's alpha so its children and click handler stay active.
        image.DOKill();
        Color color = image.color;
        color.a = visible ? 1f : 0f;
        image.color = color;
    }

    private SkeletonGraphic GetBlbBullGraphic(int col, int row)
    {
        int index = col * gameManager.gameConfig.rowCount + row;
        return blbBullGraphics != null && index < blbBullGraphics.Length ? blbBullGraphics[index] : null;
    }

    private static Spine.TrackEntry PlayBlbBull(SkeletonGraphic graphic, Image symbolImage, string clipName, bool loop)
    {
        if (graphic == null) return null;

        graphic.gameObject.SetActive(true);
        graphic.Initialize(false);
        var clip = graphic.IsValid ? graphic.Skeleton.Data.FindAnimation(clipName) : null;
        if (clip == null)
        {
            graphic.gameObject.SetActive(false);
            return null;
        }

        graphic.Skeleton.SetToSetupPose();
        var track = graphic.AnimationState.SetAnimation(0, clip, loop);
        graphic.Update(0f);
        graphic.UpdateMesh();
        SetStaticSymbolVisible(symbolImage, false);
        return track;
    }

    private static void PlayBlbBullWin(SkeletonGraphic graphic, Image symbolImage, bool showInForeground,
        bool keepPlaying, System.Action onComplete)
    {
        // The Spine export names the trigger clip "action".
        var track = PlayBlbBull(graphic, symbolImage, "action", loop: keepPlaying);
        if (track == null)
        {
            onComplete();
            return;
        }

        track.Complete += OnFirstComplete;

        void OnFirstComplete(Spine.TrackEntry entry)
        {
            // A looping track reports each cycle. Only the first completion counts for the handoff.
            entry.Complete -= OnFirstComplete;
            if (!keepPlaying && !showInForeground)
            {
                StopBlbBull(graphic);
                SetStaticSymbolVisible(symbolImage, true);
            }
            onComplete();
        }
    }

    private static void StopBlbBull(SkeletonGraphic graphic)
    {
        if (graphic == null || !graphic.gameObject.activeSelf) return;

        if (graphic.IsValid) graphic.AnimationState.ClearTracks();
        graphic.gameObject.SetActive(false);
    }

    private void KillWinTweens(bool stopCoroutine = true)
    {
        HideBlbWinLines();

        if (stopCoroutine && winAnimationCoroutine != null)
        {
            StopCoroutine(winAnimationCoroutine);
            winAnimationCoroutine = null;
        }

        if (blbBullGraphics != null)
        {
            foreach (var graphic in blbBullGraphics)
            {
                StopBlbBull(graphic);
            }
        }

        // Stop all win animations and disable animation GameObjects
        if (winAnimationColumns != null)
        {
            foreach (var col in winAnimationColumns)
            {
                if (col?.rows != null)
                {
                    foreach (var animGO in col.rows)
                    {
                        if (animGO != null)
                        {
                            ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
                            if (imageAnim != null)
                            {
                                imageAnim.onLoopComplete = null;
                                if (imageAnim.rendererDelegate != null)
                                {
                                    imageAnim.rendererDelegate.DOKill();
                                    Color ac = imageAnim.rendererDelegate.color;
                                    imageAnim.rendererDelegate.color = new Color(ac.r, ac.g, ac.b, 1f);
                                }
                                imageAnim.StopAnimation();
                            }
                            if (animGO.activeSelf)
                            {
                                animGO.SetActive(false);
                            }
                        }
                    }
                }
            }
        }

        foreach (var restore in restoreBlbWinGraphics)
        {
            restore();
        }
        restoreBlbWinGraphics.Clear();

        // Restore all symbol image alphas to full opacity
        foreach (var reel in reelImagesList)
        {
            if (reel.images != null)
            {
                foreach (var image in reel.images)
                {
                    if (image != null)
                    {
                        image.DOKill();
                        image.transform.localScale = Vector3.one;
                        Color c = image.color;
                        image.color = new Color(c.r, c.g, c.b, 1f);
                    }
                }
            }
        }
    }

    #endregion


    
    internal List<List<int>> GetCurrentDisplayMatrix()
    {
        return currentDisplayMatrix;
    }

    internal bool IsSpinning()
    {
        return isSpinning;
    }


    private void KillAllTweens()
    {
        foreach (var tween in spinTweens)
        {
            tween?.Kill();
        }
        spinTweens.Clear();

        KillWinTweens();
    }

    #region Cleanup

    private void OnDisable()
    {
        if (gameManager?.gameConfig?.bonusWheel != null) AudioManager.Instance?.StopBlbReelSpinning();
    }

    private void OnDestroy()
    {
        KillAllTweens();
    }

    #endregion
}

[System.Serializable]
public class ReelImages
{
    public List<Image> images = new List<Image>(16);
}


[System.Serializable]
public class ColumnOverlays
{
    [Tooltip("Row 0 = top, Row 1, Row 2 = bottom")]
    public GameObject[] rows = new GameObject[3];
}