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

    [Header("Legacy CNY Symbol Sprites")]
    [SerializeField] private Sprite spriteLantern;           // ID: 0
    [SerializeField] private Sprite spriteHammer;            // ID: 1
    [SerializeField] private Sprite spriteMoneyPouch;         // ID: 2
    [SerializeField] private Sprite spriteCoin;              // ID: 3
    [SerializeField] private Sprite spriteA;                 // ID: 4
    [SerializeField] private Sprite spriteK;                 // ID: 5
    [SerializeField] private Sprite spriteQ;                 // ID: 6
    [SerializeField] private Sprite spriteJ;                 // ID: 7
    [SerializeField] private Sprite spriteTen;               // ID: 8
    [SerializeField] private Sprite spriteNine;              // ID: 9
    [SerializeField] private Sprite spriteWild;              // ID: 10
    [SerializeField] private Sprite spriteUSpin;             // ID: 11
    [SerializeField] private Sprite spriteMoneyBag;          // ID: 12

    // Internal array built from named sprites
    private Sprite[] symbolSprites;
    private bool UsesBlbSymbols => gameManager?.gameConfig?.bonusWheel != null;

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

    [Header("Legacy CNY Win Animation Sprites")]
    [Tooltip("Animation sprite arrays for symbols. USpin = ID 11")]
    [SerializeField] private List<Sprite> animSpritesUSpin;           // ID: 11

    // Internal array of animation sprite lists
    private List<Sprite>[] animationSpriteArrays;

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

    [Header("Win Animation Settings")]
    [SerializeField] private float winPopDuration = 0.4f;
    [SerializeField] private int winPopRepeat = 3;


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
    [SerializeField] private float winAnimationDuration = 3.0f; // Total duration each win symbol animation plays
    [SerializeField] private float winSymbolLoopDuration = 1.5f;
    [SerializeField] private int winSymbolLoopCount = 3;
    [Tooltip("Delay between enabling winBox overlay and starting the ImageAnimation - for sync timing")]
    [SerializeField] private float winLineBoxToAnimationDelay = 0.05f;

    [Header("Phase 1 Total Win Presentation")]
    [SerializeField] private TMPro.TMP_Text phase1TotalWinText;

    [Header("Win Box Overlays — Col 0..4  (each has 3 rows: 0=top .. 2=bottom)")]
    [SerializeField] private ColumnOverlays[] winBoxColumns = new ColumnOverlays[5];

    [Header("Win Animation Objects — Col 0..4  (each has 3 rows, contains ImageAnimation component)")]
    [Tooltip("GameObject references for win animations. Each should have an ImageAnimation component attached.")]
    [SerializeField] private ColumnOverlays[] winAnimationColumns = new ColumnOverlays[5];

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
    private List<Tween> winTweens = new List<Tween>();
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
    private const int DefaultWinReelCount = 5; // Legacy CNY grid width before init.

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
        DisableColumns(winBoxColumns);
        DisableColumns(winAnimationColumns);
        HideBlbWinLines();
        HidePhase1TotalWinText();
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

    private static GameObject WinBox(ColumnOverlays[] cols, int col, int row)
        => (col >= 0 && col < cols?.Length && cols[col]?.rows != null && row >= 0 && row < cols[col].rows.Length)
            ? cols[col].rows[row] : null;

    private void BuildSymbolSpriteArray()
    {
        // The array index is the server symbol ID for the selected game.
        bool useBlbSymbols = UsesBlbSymbols;
        if (useBlbSymbols)
        {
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

            // Frame sets use the same server IDs as the static sprites.
            blbWinFramesById = new[]
            {
                null,
                blbFramesSevenRed, blbFramesSevenRedDouble,
                blbFramesSevenGreen, blbFramesSevenGreenDouble,
                blbFramesSevenBlue, blbFramesSevenBlueDouble,
                blbFramesBar5, blbFramesBar5Double,
                blbFramesBar, blbFramesBarDouble
            };
        }
        else
        {
            // Legacy CNY sprite order.
            symbolSprites = new[]
            {
                spriteLantern, spriteHammer, spriteMoneyPouch, spriteCoin,
                spriteA, spriteK, spriteQ, spriteJ, spriteTen, spriteNine,
                spriteWild, spriteUSpin, spriteMoneyBag
            };
        }

        // BLB ID 0 can render as a blank without a sprite asset.
        for (int i = useBlbSymbols ? 1 : 0; i < symbolSprites.Length; i++)
        {
            if (symbolSprites[i] == null)
            {
                Debug.LogError($"[SlotView] Symbol sprite at index {i} is not assigned in inspector!");
            }
        }

        // Legacy CNY uses this frame table for the U SPIN feature.
        animationSpriteArrays = new List<Sprite>[13];
        animationSpriteArrays[11] = animSpritesUSpin;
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

        // The server config is available now, so select the matching sprite map.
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

        if (UsesBlbSymbols)
        {
            // Extend the pattern beyond the landed rows. The reel mask clips the buffer sprites.
            int lastVisibleImageIndex = FirstVisibleImageIndex + rowCount - 1;
            FillBlbBuffer(reel.images, FirstVisibleImageIndex, -1, visibleSymbolIds[0] == BlbBlankSymbolId);
            FillBlbBuffer(reel.images, lastVisibleImageIndex, 1, visibleSymbolIds[rowCount - 1] == BlbBlankSymbolId);
        }
        else
        {
            // Legacy CNY buffers use random filler on both sides.
            for (int i = 0; i < FirstVisibleImageIndex; i++)
            {
                SetSymbolImage(reel.images[i], GetFillerSprite());
            }

            for (int i = FirstVisibleImageIndex + rowCount; i < reel.images.Count; i++)
            {
                SetSymbolImage(reel.images[i], GetFillerSprite());
            }
        }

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

        if (UsesBlbSymbols)
        {
            // Resize with the sprite so Bull SPIN keeps its larger artwork as it moves between rows.
            float symbolSize = sprite != null && sprite == blbSpriteSpin ? blbSpinSymbolSize : blbSymbolSize;
            image.rectTransform.sizeDelta = Vector2.one * symbolSize;

            // The rectangles overlap adjacent blanks, so only real symbols in visible rows receive clicks.
            image.raycastTarget = isPayingRow && sprite != null && sprite != blbSpriteBlank;
        }
    }

    private Sprite GetFillerSprite()
    {
        // BLB IDs 1–10 are regular filler. The buffer inserts blank ID 0 separately.
        int symbolId = UsesBlbSymbols ? Random.Range(1, 11) : Random.Range(0, 10);
        return GetSymbolSprite(symbolId);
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
        if (UsesBlbSymbols && symbolId == BlbBlankSymbolId) return symbolSprites[BlbBlankSymbolId];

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

        if (UsesBlbSymbols && reelCycleCount.Count > 0)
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

        // The old top image moves to index 1. Insert its opposite at the new top for BLB.
        bool useBlbSymbols = UsesBlbSymbols;
        Sprite blankSprite = useBlbSymbols ? GetSymbolSprite(BlbBlankSymbolId) : null;
        Sprite nextSprite = useBlbSymbols && reel.images[0].sprite != blankSprite ? blankSprite : GetFillerSprite();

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
                if (UsesBlbSymbols)
                {
                    PlayBlbReelStopCue(resultMatrix[col]);
                    PlayStopAnimationsForColumn(col);
                }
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

        if (UsesBlbSymbols)
        {
            // The final reel's idle must start before the win presentation clears Bull idles.
            yield return new WaitUntil(() => reelsStillSettling == 0);
        }
        else
        {
            float lastReelDelay = (reelCycleCount.Count - 1) * stagger;
            float stopDuration = isQuickStop ? quickStopDuration : stopOvershootDuration + stopSettleDuration;
            yield return new WaitForSeconds(lastReelDelay + stopDuration);
        }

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

        if (UsesBlbSymbols)
        {
            // Play the cue as the final symbols lock in, before the reel bounces.
            PlayBlbReelStopCue(targetSymbols);
        }
        else
        {
            // CNY plays a stop cue as symbols lock in and an extra hit for a wild.
            AudioManager.Instance?.PlayReelStop();
            int wildId = gameManager?.gameConfig?.wildSymbolId ?? 10;
            if (currentDisplayMatrix != null && columnIndex < currentDisplayMatrix.Count &&
                currentDisplayMatrix[columnIndex].Contains(wildId))
            {
                AudioManager.Instance?.PlayReelStop();
            }
        }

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
        if (audio == null) return;

        audio.StopBlbReelSpinning();
        int bullId = gameManager.gameConfig.bonusWheel.symbolId;
        audio.PlayReelStop(landedSymbols.Contains(bullId));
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
                    if (UsesBlbSymbols) PlayBlbReelStopCue(resultMatrix[col]);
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
        if (bonusWheel != null)
        {
            var landedSymbols = currentDisplayMatrix[col];

            for (int row = 0; row < landedSymbols.Count; row++)
            {
                if (landedSymbols[row] != bonusWheel.symbolId) continue;

                var graphic = GetBlbBullGraphic(col, row);
                Image symbolImage = reelImagesList[col].images[FirstVisibleImageIndex + row];
                PlayBlbBull(graphic, symbolImage, "idle", loop: true);
            }
            return;
        }

        // Legacy CNY landing animation.
        for (int row = 0; row < currentDisplayMatrix[col].Count; row++)
        {
            int symId = currentDisplayMatrix[col][row];
            int wildId = gameManager?.gameConfig != null ? gameManager.gameConfig.wildSymbolId : 10;
            bool isWild = (symId == wildId);
            
            if (isWild)
            {
                AnimateSymbolSingleLoop(col, row, 1);
            }
        }
    }

    internal void AnimateAllScatters(int loopCount)
    {
        if (currentDisplayMatrix == null) return;

        // Clear any individual hit animations before starting the collective one
        KillWinTweens();

        int actualScatterId = gameManager?.gameConfig != null ? gameManager.gameConfig.scatterSymbolId : -1;
        if (actualScatterId < 0) return;
        
        for (int col = 0; col < reelCycleCount.Count && col < currentDisplayMatrix.Count; col++)
        {
            for (int row = 0; row < currentDisplayMatrix[col].Count; row++)
            {
                if (currentDisplayMatrix[col][row] == actualScatterId)
                {
                    AnimateSymbolSingleLoop(col, row, loopCount);
                }
            }
        }
    }

    internal void AnimateUSpinWin(System.Action onComplete = null)
    {
        if (currentDisplayMatrix == null)
        {
            onComplete?.Invoke();
            return;
        }

        KillWinTweens();
        AudioManager.Instance?.PlayWinLinePhase1Start();

        List<ImageAnimation> activeUSpinAnims = new List<ImageAnimation>();
        int completedCount = 0;
        int targetLoops = 2; // Exactly 2 loops of full animation

        for (int col = 0; col < reelCycleCount.Count; col++)
        {
            if (col >= currentDisplayMatrix.Count) continue;
            for (int row = 0; row < currentDisplayMatrix[col].Count; row++)
            {
                if (currentDisplayMatrix[col][row] == 11) // USpin Symbol ID
                {
                    EnableWinBox(col, row);
                    
                    var animGO = WinBox(winAnimationColumns, col, row);
                    if (animGO != null)
                    {
                        ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
                        int imageIndex = 2 + row;
                        Image symbolImage = (col < reelImagesList.Count && reelImagesList[col].images != null && imageIndex < reelImagesList[col].images.Count)
                            ? reelImagesList[col].images[imageIndex]
                            : null;

                        if (imageAnim != null)
                        {
                            activeUSpinAnims.Add(imageAnim);

                            List<Sprite> animSprites = animationSpriteArrays[11];
                            imageAnim.textureArray = animSprites;
                            imageAnim.doLoopAnimation = true;

                            animGO.SetActive(true);
                            Image animRenderer = imageAnim.rendererDelegate != null ? imageAnim.rendererDelegate : animGO.GetComponent<Image>();
                            if (animRenderer != null)
                            {
                                animRenderer.DOKill();
                                Color c = animRenderer.color;
                                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
                            }
                            if (symbolImage != null)
                            {
                                symbolImage.DOKill();
                                symbolImage.DOFade(0f, 0.2f);
                            }

                            imageAnim.onLoopComplete = (loopCount) =>
                            {
                                if (loopCount >= targetLoops)
                                {
                                    imageAnim.onLoopComplete = null;
                                    imageAnim.StopAnimation();
                                    animGO.SetActive(false);

                                    if (symbolImage != null)
                                    {
                                        symbolImage.DOKill();
                                        symbolImage.DOFade(1f, 0.2f);
                                    }

                                    completedCount++;
                                    if (completedCount >= activeUSpinAnims.Count)
                                    {
                                        onComplete?.Invoke();
                                    }
                                }
                            };

                            imageAnim.StartAnimation();
                        }
                    }
                }
            }
        }

        if (activeUSpinAnims.Count == 0)
        {
            onComplete?.Invoke();
        }
    }

    internal void AnimateMoneyBagWin()
    {
        if (currentDisplayMatrix == null) return;

        KillWinTweens();
        AudioManager.Instance?.PlayWinLinePhase1Start();

        for (int col = 0; col < reelCycleCount.Count; col++)
        {
            if (col >= currentDisplayMatrix.Count) continue;
            for (int row = 0; row < currentDisplayMatrix[col].Count; row++)
            {
                if (currentDisplayMatrix[col][row] == 12) // MoneyBag Symbol ID
                {
                    EnableWinBox(col, row);
                }
            }
        }
    }

    private void AnimateSymbolSingleLoop(int column, int row, int loopCount = 1)
    {
        if (column >= reelImagesList.Count) return;

        var reel = reelImagesList[column];
        if (reel.images == null || reel.images.Count != 7) return;

        int imageIndex = 2 + row;
        if (imageIndex >= reel.images.Count) return;

        Image symbolImage = reel.images[imageIndex];
        if (symbolImage == null) return;

        var animGO = WinBox(winAnimationColumns, column, row);
        if (animGO == null) return;

        ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
        if (imageAnim == null) return;

        int symbolId = currentDisplayMatrix[column][row];
        if (symbolId < 0 || symbolId >= animationSpriteArrays.Length) return;

        List<Sprite> animSprites = animationSpriteArrays[symbolId];
        if (animSprites == null || animSprites.Count == 0) return;

        imageAnim.textureArray = animSprites;

        Color originalColor = new Color(symbolImage.color.r, symbolImage.color.g, symbolImage.color.b, 1f);

        Sequence seq = DOTween.Sequence();
        
        seq.AppendCallback(() => {
            animGO.SetActive(true);
            Image animRenderer = imageAnim.rendererDelegate;
            if (animRenderer != null)
            {
                animRenderer.DOKill();
                Color c = animRenderer.color;
                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }
            symbolImage.DOKill();
            symbolImage.DOFade(0f, 0.2f);
            
            imageAnim.StartAnimation();
        });

        seq.AppendInterval(winSymbolLoopDuration * loopCount);

        seq.AppendCallback(() => {
            Image animRenderer = imageAnim != null ? imageAnim.rendererDelegate : null;

            if (animRenderer != null)
            {
                animRenderer.DOKill();
                Color c = animRenderer.color;
                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }

            if (imageAnim != null) imageAnim.StopAnimation();
            if (animGO != null) animGO.SetActive(false);

            if (symbolImage != null)
            {
                symbolImage.DOKill();
                symbolImage.DOFade(originalColor.a, 0.2f);
            }
        });

        winTweens.Add(seq);
    }

    #endregion

    #region Win Line Animation

    internal void ShowWinLineAnimation(List<WinLine> winLines, System.Action onComplete,
        BlbBonusWheelResult bonusWheel = null)
    {
        // A wheel-only result has trigger cells even when the paid line list is empty.
        if (!UsesBlbSymbols) bonusWheel = null;
        if (bonusWheel == null && (winLines == null || winLines.Count == 0))
        {
            onComplete?.Invoke();
            return;
        }

        if (winAnimationCoroutine != null) StopCoroutine(winAnimationCoroutine);
        winAnimationCoroutine = StartCoroutine(PlayTwoPhaseWinLines(winLines ?? new List<WinLine>(), onComplete, bonusWheel));
    }

    private IEnumerator PlayTwoPhaseWinLines(List<WinLine> winLines, System.Action onComplete, BlbBonusWheelResult bonusWheel)
    {
        bool useBlbSymbols = UsesBlbSymbols;

        // Quick Stop can request the win presentation while a reel is still settling.
        if (useBlbSymbols && isSpinning)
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

        // BLB shows its total win in the bottom bar. CNY also shows it over the reels.
        if (!useBlbSymbols)
        {
            double totalWinAmount = 0;
            foreach (var winLine in winLines)
            {
                totalWinAmount += winLine.winAmount;
            }
            if (totalWinAmount <= 0 && gameManager != null && gameManager.lastResult != null)
            {
                totalWinAmount = gameManager.lastResult.winAmount;
            }

            ShowPhase1TotalWin(totalWinAmount);
        }

        // The Bull cue takes priority when any winning cell is a Bull or the wheel triggered.
        bool playBullCue = useBlbSymbols && (bonusWheel != null || HasBlbBullWin(allWinPositions));
        AudioManager.Instance?.PlayWinLinePhase1Start(playBullCue);

        // Bonus winners keep looping behind the wheel after the first pass signals completion.
        bool hasWinAnimation = true;
        bool keepPlaying = bonusWheel != null;
        yield return AnimateWinPositions(allWinPositions, () => hasWinAnimation = false, keepPlaying: keepPlaying);

        if (keepPlaying)
        {
            winAnimationCoroutine = null;
            onComplete?.Invoke();
            yield break;
        }

        KillWinTweens(false);
        HideAllWinLineTexts();
        HidePhase1TotalWinText();

        // Invoke onComplete immediately after Phase 1 so game logic (Free Spins / Autoplay / Win complete) can proceed
        onComplete?.Invoke();

        // Skip Phase 2 if in Free Spins, Autoplay, or if a Special Feature (USpin, MoneyBag, Scatter trigger) was triggered
        bool hasSpecialFeature = (gameManager != null && gameManager.lastResult != null && (
            (gameManager.lastResult.uSpinData != null && gameManager.lastResult.uSpinData.triggered) ||
            (gameManager.lastResult.moneyBagData != null && gameManager.lastResult.moneyBagData.triggered) ||
            (gameManager.lastResult.freeSpinData != null && gameManager.lastResult.freeSpinData.isTriggered)
        ));

        bool skipPhase2 = (gameManager != null && (gameManager.isInFreeSpins || gameManager.isAutoPlaying)) || hasSpecialFeature;
        if (!hasWinAnimation || skipPhase2)
        {
            yield break;
        }

        yield return ReplayWinLines(winLines, useBlbSymbols);
    }

    /// <summary>
    /// Clears the background win animations after the wheel popup fades.
    /// Manual spins also replay the paid and wheel-triggering paylines.
    /// </summary>
    internal void FinishBlbBonusWheelWinLines(SpinResult result, bool replayIndividualLines)
    {
        if (!UsesBlbSymbols || result?.blbBonusWheel == null) return;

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

        winAnimationCoroutine = StartCoroutine(ReplayWinLines(replayLines, useBlbSymbols: true));
    }

    // Phase 2 is shared by the regular replay and the replay after a BLB wheel award.
    private IEnumerator ReplayWinLines(List<WinLine> winLines, bool useBlbSymbols)
    {
        while (true)
        {
            foreach (var winLine in winLines)
            {
                if (winLine.positions == null || winLine.positions.Count == 0) continue;

                KillWinTweens(false);
                HideAllWinLineTexts();

                bool showInForeground = useBlbSymbols && ShowBlbWinLine(winLine.lineId);

                // CNY shows each line's payout on its first winning cell.
                if (!useBlbSymbols && winLines.Count > 1 &&
                    TryGetWinCell(winLine.positions[0], out int firstCol, out int firstRow))
                {
                    ShowWinLineTextOnIcon(firstCol, firstRow, winLine.winAmount);
                }

                // Animate win line symbols and wait for their ImageAnimation loops to complete
                yield return AnimateWinPositions(winLine.positions, showInForeground: showInForeground);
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
        int reelCount = config?.reelCount ?? DefaultWinReelCount;
        int rowCount = config?.rowCount ?? 3;
        col = -1;
        row = -1;
        if (position < 0 || reelCount <= 0) return false;

        // Reverse the row-major encoding used by the result converters.
        col = position % reelCount;
        row = position / reelCount;
        return row < rowCount;
    }

    private IEnumerator AnimateWinPositions(IEnumerable<int> flatPositions, System.Action onNoBlbAnimation = null,
        bool showInForeground = false, bool keepPlaying = false)
    {
        if (flatPositions == null) yield break;
        if (UsesBlbSymbols)
        {
            yield return AnimateBlbWinPositions(flatPositions, onNoBlbAnimation, showInForeground, keepPlaying);
            yield break;
        }

        int loopCountTarget = (gameManager != null && (gameManager.isInFreeSpins || gameManager.isAutoPlaying)) ? 1 : winSymbolLoopCount;

        List<ImageAnimation> activeAnims = new List<ImageAnimation>();
        int completedCount = 0;
        bool isCompleted = false;

        foreach (int flatIndex in flatPositions)
        {
            if (!TryGetWinCell(flatIndex, out int col, out int row)) continue;

            EnableWinBox(col, row);

            if (col >= reelImagesList.Count) continue;
            var reel = reelImagesList[col];
            if (reel.images == null || reel.images.Count != 7) continue;

            int imageIndex = 2 + row;
            if (imageIndex >= reel.images.Count) continue;

            Image symbolImage = reel.images[imageIndex];
            if (symbolImage == null) continue;

            var animGO = WinBox(winAnimationColumns, col, row);
            if (animGO == null) continue;

            ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
            if (imageAnim == null) continue;

            if (col >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[col].Count) continue;
            int symbolId = currentDisplayMatrix[col][row];
            if (symbolId < 0 || symbolId >= animationSpriteArrays.Length) continue;

            List<Sprite> animSprites = animationSpriteArrays[symbolId];
            if (animSprites == null || animSprites.Count == 0) continue;

            imageAnim.textureArray = animSprites;
            imageAnim.doLoopAnimation = true;

            animGO.SetActive(true);
            Image animRenderer = imageAnim.rendererDelegate != null ? imageAnim.rendererDelegate : animGO.GetComponent<Image>();
            if (animRenderer != null)
            {
                animRenderer.DOKill();
                Color c = animRenderer.color;
                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }

            symbolImage.DOKill();
            symbolImage.DOFade(0f, 0.2f);

            activeAnims.Add(imageAnim);

            imageAnim.onLoopComplete = (currentLoop) =>
            {
                if (currentLoop >= loopCountTarget)
                {
                    imageAnim.onLoopComplete = null;
                    imageAnim.StopAnimation();
                    if (animGO != null) animGO.SetActive(false);

                    if (symbolImage != null)
                    {
                        symbolImage.DOKill();
                        symbolImage.DOFade(1f, 0.2f);
                    }

                    completedCount++;
                    if (completedCount >= activeAnims.Count)
                    {
                        isCompleted = true;
                    }
                }
            };
        }

        if (winLineBoxToAnimationDelay > 0)
        {
            yield return new WaitForSeconds(winLineBoxToAnimationDelay);
        }

        foreach (var imageAnim in activeAnims)
        {
            imageAnim.StartAnimation();
        }

        if (activeAnims.Count > 0)
        {
            yield return new WaitUntil(() => isCompleted);
        }
        else
        {
            yield return new WaitForSeconds(winSymbolLoopDuration);
        }
    }

    private IEnumerator AnimateBlbWinPositions(IEnumerable<int> flatPositions, System.Action onNoAnimation,
        bool showInForeground, bool keepPlaying)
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
            var frameAnimation = WinBox(winAnimationColumns, col, row)?.GetComponent<ImageAnimation>();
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

    private void ShowWinLineTextOnIcon(int col, int row, double winAmount)
    {
        if (col < 0 || col >= reelImagesList.Count) return;
        var reel = reelImagesList[col];
        if (reel.images == null) return;
        int imageIndex = 2 + row;
        if (imageIndex >= reel.images.Count) return;

        Image symbolImage = reel.images[imageIndex];
        if (symbolImage == null) return;

        Transform textTransform = symbolImage.transform.Find("WinLineText");
        if (textTransform != null)
        {
            var tmpText = textTransform.GetComponent<TMPro.TMP_Text>();
            if (tmpText != null)
            {
                tmpText.text = winAmount.ToString("0.###");
            }
            AnimateTextScaleAppear(textTransform);
        }
    }

    private void HideAllWinLineTexts()
    {
        if (reelImagesList == null) return;
        foreach (var reel in reelImagesList)
        {
            if (reel.images != null)
            {
                foreach (var image in reel.images)
                {
                    if (image != null)
                    {
                        Transform textTransform = image.transform.Find("WinLineText");
                        if (textTransform != null)
                        {
                            textTransform.DOKill();
                            textTransform.localScale = Vector3.one;
                            textTransform.gameObject.SetActive(false);
                        }
                    }
                }
            }
        }
    }

    private void ShowPhase1TotalWin(double totalWinAmount)
    {
        if (phase1TotalWinText != null)
        {
            phase1TotalWinText.text = totalWinAmount.ToString("0.###");
            AnimateTextScaleAppear(phase1TotalWinText.transform);
        }
    }

    private void HidePhase1TotalWinText()
    {
        if (phase1TotalWinText != null)
        {
            phase1TotalWinText.transform.DOKill();
            phase1TotalWinText.transform.localScale = Vector3.one;
            phase1TotalWinText.gameObject.SetActive(false);
        }
    }

    private void AnimateTextScaleAppear(Transform textTransform, float popScale = 1.2f, float durationUp = 0.15f, float durationDown = 0.10f)
    {
        if (textTransform == null) return;
        textTransform.DOKill();
        textTransform.localScale = Vector3.zero;
        textTransform.gameObject.SetActive(true);

        Sequence seq = DOTween.Sequence();
        seq.Append(textTransform.DOScale(popScale, durationUp).SetEase(Ease.OutQuad));
        seq.Append(textTransform.DOScale(1.0f, durationDown).SetEase(Ease.InQuad));
        winTweens.Add(seq);
    }
    private void EnableWinBox(int col, int row)
    {
        var go = WinBox(winBoxColumns, col, row);
        if (go)
        {
            go.SetActive(true);
        }
        else
        {
            Debug.LogError($"[EnableWinBox] WinBox GameObject is NULL at col: {col}, row: {row}");
        }
    }

    private void DisableWinBox(int col, int row)
    {
        var go = WinBox(winBoxColumns, col, row);
        if (go) go.SetActive(false);
    }

    private void ResetSymbolScale(int col, int row)
    {
        if (col >= reelImagesList.Count) return;
        var reel = reelImagesList[col];
        if (reel.images == null) return;
        int imageIndex = 2 + row;
        if (imageIndex >= reel.images.Count) return;
        if (reel.images[imageIndex] != null)
        {
            reel.images[imageIndex].DOKill();
            reel.images[imageIndex].transform.localScale = Vector3.one;
            // Restore alpha to full opacity
            Color c = reel.images[imageIndex].color;
            reel.images[imageIndex].color = new Color(c.r, c.g, c.b, 1f);
        }

        // Also ensure the corresponding animation object is disabled
        var animGO = WinBox(winAnimationColumns, col, row);
        if (animGO != null)
        {
            ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
            if (imageAnim != null)
            {
                if (imageAnim.rendererDelegate != null) imageAnim.rendererDelegate.DOKill();
                imageAnim.StopAnimation();
            }
            animGO.SetActive(false);
        }
    }


    private void AnimateWinSymbol(int column, int row)
    {

        if (column >= reelImagesList.Count)
        {
            Debug.LogError($"[AnimateWinSymbol] Invalid column {column}, max is {reelImagesList.Count - 1}");
            return;
        }

        var reel = reelImagesList[column];
        if (reel.images == null || reel.images.Count != 7)
        {
            Debug.LogError($"[AnimateWinSymbol] Reel {column} has invalid images list");
            return;
        }

        int imageIndex = 2 + row;
        if (imageIndex >= reel.images.Count)
        {
            Debug.LogError($"[AnimateWinSymbol] Image index {imageIndex} out of range for reel {column}");
            return;
        }

        Image symbolImage = reel.images[imageIndex];
        if (symbolImage == null)
        {
            Debug.LogError($"[AnimateWinSymbol] Symbol image is NULL at col: {column}, row: {row}, imageIndex: {imageIndex}");
            return;
        }



        // Get the animation GameObject for this position
        var animGO = WinBox(winAnimationColumns, column, row);
        if (animGO == null)
        {
            Debug.LogError($"[AnimateWinSymbol] Animation GameObject is NULL at col: {column}, row: {row}");
            return;
        }

        // Get the ImageAnimation component
        ImageAnimation imageAnim = animGO.GetComponent<ImageAnimation>();
        if (imageAnim == null)
        {
            Debug.LogError($"[AnimateWinSymbol] ImageAnimation component not found on animation object at col: {column}, row: {row}");
            return;
        }

        // Get the current symbol ID at this position
        if (column >= currentDisplayMatrix.Count || row >= currentDisplayMatrix[column].Count)
        {
            Debug.LogError($"[AnimateWinSymbol] Invalid matrix position col: {column}, row: {row}");
            return;
        }

        int symbolId = currentDisplayMatrix[column][row];
        
        // Validate symbolId
        if (symbolId < 0 || symbolId >= animationSpriteArrays.Length)
        {
            Debug.LogError($"[AnimateWinSymbol] Invalid symbolId {symbolId} at col: {column}, row: {row}");
            return;
        }

        // Get the animation sprite array for this symbol
        List<Sprite> animSprites = animationSpriteArrays[symbolId];
        if (animSprites == null || animSprites.Count == 0)
        {
            // Expected for most symbols now
            return;
        }

        // Set the sprite array on the ImageAnimation component
        imageAnim.textureArray = animSprites;

        Color originalColor = new Color(symbolImage.color.r, symbolImage.color.g, symbolImage.color.b, 1f);

        Sequence seq = DOTween.Sequence();
        
        seq.AppendCallback(() => {
            animGO.SetActive(true);
            Image animRenderer = imageAnim.rendererDelegate;
            if (animRenderer != null)
            {
                animRenderer.DOKill();
                Color c = animRenderer.color;
                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }
            symbolImage.DOKill();
            symbolImage.DOFade(0f, 0.2f);
        });

        if (winLineBoxToAnimationDelay > 0)
        {
            seq.AppendInterval(winLineBoxToAnimationDelay);
        }

        seq.AppendCallback(() => {
            imageAnim.StartAnimation();
        });

        int loopCount = (gameManager != null && (gameManager.isInFreeSpins || gameManager.isAutoPlaying)) ? 1 : winSymbolLoopCount;
        seq.AppendInterval(winSymbolLoopDuration * loopCount);

        seq.AppendCallback(() => {
            Image animRenderer = imageAnim != null ? imageAnim.rendererDelegate : null;

            if (animRenderer != null)
            {
                animRenderer.DOKill();
                Color c = animRenderer.color;
                animRenderer.color = new Color(c.r, c.g, c.b, 1f);
            }

            if (imageAnim != null) imageAnim.StopAnimation();
            if (animGO != null) animGO.SetActive(false);

            if (symbolImage != null)
            {
                symbolImage.DOKill();
                symbolImage.DOFade(originalColor.a, 0.2f);
            }
        });

        winTweens.Add(seq);
    }

    private void KillWinTweens(bool stopCoroutine = true)
    {
        HideBlbWinLines();

        foreach (var tween in winTweens)
        {
            tween?.Kill();
        }
        winTweens.Clear();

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

        DisableColumns(winBoxColumns);
        HideAllWinLineTexts();
        HidePhase1TotalWinText();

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
        if (UsesBlbSymbols) AudioManager.Instance?.StopBlbReelSpinning();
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