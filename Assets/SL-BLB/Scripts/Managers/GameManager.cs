using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] internal SocketIOManager socketManager;
    [SerializeField] internal UIManager uiManager;
    [SerializeField] private PopupManager popupManager;
    [SerializeField] private SlotView slotView;
    [SerializeField] private WheelSpinController blbWheelController;

    [Header("Spin Settings")]
    [SerializeField] private float normalSpinDuration = 3.5f;
    [SerializeField] private float turboSpinDuration = 2.0f;
    [SerializeField] private float quickSpinCycleDuration = 0.8f;

    internal GameConfig gameConfig;
    internal PlayerData playerData;
    internal SpinResult lastResult;

    internal GameState currentState;
    internal SpinSpeed currentSpinSpeed;

    internal int currentBetIndex;
    internal double currentBetAmount;

    internal bool isAutoPlaying;
    internal int autoPlayTotalRounds;
    internal int autoPlayRemainingRounds;

    internal bool isInitialized;
    internal bool initializationFailed;

    private Coroutine spinCoroutine;
    private bool stopRequested;
    internal bool IsPresentingBlbBonusWheel { get; private set; }

    #region Initialization

    private void Start()
    {
        currentState = GameState.Initializing;
        currentSpinSpeed = SpinSpeed.Normal;
        isInitialized = false;
        initializationFailed = false;
    }

    internal void OnInitDataReceived(GameConfig config, PlayerData player, List<List<int>> initialMatrix)
    {
        gameConfig = config;
        playerData = player;
        currentBetIndex = playerData.currentBetIndex;
        UpdateBetAmount();

        if (initialMatrix != null && slotView != null)
        {
            slotView.SetInitialMatrix(initialMatrix);
        }

        // Apply the init labels to the BLB wheel even while its screen is inactive.
        if (gameConfig.bonusWheel != null)
        {
            if (blbWheelController != null)
            {
                blbWheelController.ApplyBlbSegments(gameConfig.bonusWheel.segments);
            }
            else
            {
                Debug.LogWarning("[GameManager] BLB bonus wheel controller is not assigned.", this);
            }
        }

        isInitialized = true;
        currentState = GameState.Idle;

        uiManager.OnGameInitialized();
    }

    #endregion

    #region Bet Management

    internal void IncreaseBet()
    {
        if (currentState != GameState.Idle || isAutoPlaying) return;
        if (gameConfig == null || gameConfig.availableBets == null || gameConfig.availableBets.Count == 0) return;

        int maxIndex = gameConfig.availableBets.Count - 1;
        int nextIndex = currentBetIndex + 1;
        if (nextIndex > maxIndex)
        {
            nextIndex = 0;
        }

        if (nextIndex == maxIndex)
        {
            AudioManager.Instance?.PlayMaxBetReached();
        }
        else
        {
            AudioManager.Instance?.PlayBetPlusMinus();
        }

        SetBetIndex(nextIndex);
    }

    internal void DecreaseBet()
    {
        if (currentState != GameState.Idle || isAutoPlaying) return;
        if (gameConfig == null || gameConfig.availableBets == null || gameConfig.availableBets.Count == 0) return;

        int maxIndex = gameConfig.availableBets.Count - 1;
        int nextIndex = currentBetIndex - 1;
        if (nextIndex < 0)
        {
            nextIndex = maxIndex;
        }

        if (nextIndex == maxIndex)
        {
            AudioManager.Instance?.PlayMaxBetReached();
        }
        else
        {
            AudioManager.Instance?.PlayBetPlusMinus();
        }

        SetBetIndex(nextIndex);
    }

    internal void SetBetIndex(int index)
    {
        currentBetIndex = index;
        UpdateBetAmount();
        uiManager.UpdateBetDisplay();
        if (slotView != null) slotView.OnBetChanged();
    }

    private void UpdateBetAmount()
    {
        currentBetAmount = gameConfig.availableBets[currentBetIndex];
    }

    #endregion

    #region Spin Control
    
    internal void RequestSpin(bool fromSpinButton = false)
    {
        if (currentState != GameState.Idle) return;
        if (!socketManager.isConnected) return;

        double totalPay = GetTotalPay();
        if (playerData.balance < totalPay)
        {
            if (popupManager != null)
            {
                popupManager.ShowInsufficientFundsError();
            }
            return;
        }

        StartSpin(fromSpinButton);
    }

    internal void RequestStop()
    {
        if (currentState == GameState.Spinning)
        {
            if (isAutoPlaying)
            {
                StopAutoPlay();
            }
            else
            {
                stopRequested = true;
                uiManager.DisableSpinButtonDuringStop();
            }
        }
    }

    private void StartSpin(bool fromSpinButton)
    {
        if (lastResult != null)
        {
            ProcessSpinResult();
        }

        lastResult = null;
        currentState = GameState.Spinning;
        stopRequested = false;

        // Show the balance after the stake is deducted while the reels spin.
        playerData.balance = System.Math.Max(0, playerData.balance - GetTotalPay());

        uiManager.OnSpinStarted(fromSpinButton);

        if (slotView != null)
        {
            slotView.StartSpin();
        }

        socketManager.SendSpinRequest(currentBetIndex, isFreeSpin: false);

        if (spinCoroutine != null)
            StopCoroutine(spinCoroutine);
        spinCoroutine = StartCoroutine(SpinRoutine());
    }

    private IEnumerator SpinRoutine()
    {
        float spinDuration = GetSpinDuration();
        float elapsed = 0f;

        while (elapsed < spinDuration && !stopRequested)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Player pressed Stop manually — hold for 0.5s so the reels keep
        // spinning briefly before snapping, giving clear visual feedback.
        if (stopRequested)
        {
            yield return new WaitForSeconds(0.5f);
        }

        while (lastResult == null)
        {
            yield return null;
        }

        currentState = GameState.Stopping;

        if (slotView != null && lastResult.resultMatrix != null)
        {
            if (currentSpinSpeed == SpinSpeed.QuickSpin || stopRequested)
            {
                if (CanPresentBlbBonusWheel(lastResult) || ShouldPresentBlbPaidWin(lastResult))
                {
                    // Start the win presentation when the last reel actually settles.
                    SpinResult result = lastResult;
                    slotView.QuickStop(result.resultMatrix, () =>
                    {
                        if (currentState == GameState.Stopping && lastResult == result)
                        {
                            OnReelsStoppedComplete();
                        }
                    });
                    yield break;
                }

                slotView.QuickStop(lastResult.resultMatrix);

                // Wait for the snap animation to settle before processing result
                float quickStopWaitTime = 0.5f;
                yield return new WaitForSeconds(quickStopWaitTime);

                OnReelsStoppedComplete();
            }
            else
            {
                slotView.StopSpin(lastResult.resultMatrix, OnReelsStoppedComplete);
            }
        }
        else
        {
            OnReelsStoppedComplete();
        }
    }

    private void OnReelsStoppedComplete()
    {
        if (CanPresentBlbBonusWheel(lastResult))
        {
            spinCoroutine = StartCoroutine(PresentBlbBonusWheel(lastResult));
            return;
        }

        if (lastResult?.playerData != null)
        {
            playerData = lastResult.playerData;
        }

        if (slotView != null && ShouldPresentBlbPaidWin(lastResult))
        {
            // Reveal the settled balance after all winning lines finish animating together.
            currentState = GameState.ShowingWin;
            uiManager.OnBlbPaidWinAnimationStarted(lastResult.winAmount);
            slotView.ShowWinLineAnimation(lastResult.winLines, OnBlbPaidWinAnimationComplete);
            return;
        }

        uiManager.OnSpinStopping(lastResult);
        currentState = GameState.Idle;
        if (isAutoPlaying)
        {
            spinCoroutine = StartCoroutine(DelayBeforeNextRound());
        }
        else
        {
            ProcessSpinResult();
        }
    }

    #region BLB Bonus Wheel

    private bool CanPresentBlbBonusWheel(SpinResult result)
    {
        return gameConfig?.bonusWheel != null && result?.blbBonusWheel != null &&
            result.playerData != null && slotView != null && blbWheelController != null &&
            uiManager.HasBlbBonusWheelPresentation;
    }

    private IEnumerator PresentBlbBonusWheel(SpinResult result)
    {
        // Keep the spin's replay choice if Autoplay ends while the wheel is open.
        bool replayIndividualLines = !isAutoPlaying;
        IsPresentingBlbBonusWheel = true;
        currentState = GameState.ShowingWin;
        uiManager.OnBlbBonusWheelAnimationStarted(result.lineWin);

        bool openingAnimationDone = false;
        slotView.ShowWinLineAnimation(result.winLines, () => openingAnimationDone = true, result.blbBonusWheel);
        yield return new WaitUntil(() => openingAnimationDone);

        yield return uiManager.PlayBlbBonusWheel(blbWheelController, result);

        // The server has already settled the wheel award. Reveal that balance after the popup fades.
        playerData = result.playerData;
        uiManager.UpdateBalanceDisplay();
        slotView.FinishBlbBonusWheelWinLines(result, replayIndividualLines);

        IsPresentingBlbBonusWheel = false;
        spinCoroutine = null;
        ProcessSpinResult();
    }

    #endregion

    private bool ShouldPresentBlbPaidWin(SpinResult result)
    {
        return gameConfig?.bonusWheel != null &&
            result != null && result.winAmount > 0 && result.winLines?.Count > 0;
    }

    private void OnBlbPaidWinAnimationComplete()
    {
        // A disconnect can end the presentation before the reel animation callback.
        if (currentState != GameState.ShowingWin) return;

        currentState = GameState.Stopping;
        if (isAutoPlaying)
        {
            // Reveal the balance before the existing delay to the next autoplay spin.
            uiManager.UpdateBalanceDisplay();
            spinCoroutine = StartCoroutine(DelayBeforeNextRound());
        }
        else
        {
            ProcessSpinResult();
        }
    }

    private IEnumerator DelayBeforeNextRound()
    {
        float delayTime = currentSpinSpeed == SpinSpeed.QuickSpin ? 0.3f : 0.5f;
        yield return new WaitForSeconds(delayTime);

        ProcessSpinResult();
    }

    private float GetSpinDuration()
    {
        return currentSpinSpeed switch
        {
            SpinSpeed.Normal => normalSpinDuration,
            SpinSpeed.Turbo => turboSpinDuration,
            SpinSpeed.QuickSpin => quickSpinCycleDuration,
            _ => normalSpinDuration
        };
    }

    internal void OnSpinResultReceived(SpinResult result)
    {
        lastResult = result;
    }

    private void ProcessSpinResult()
    {
        playerData = lastResult.playerData;

        uiManager.OnSpinCompleted(lastResult);

        lastResult = null;

        if (isAutoPlaying)
        {
            if (autoPlayTotalRounds != -1)
            {
                autoPlayRemainingRounds--;
            }

            uiManager.UpdateAutoPlayCount();

            if (autoPlayTotalRounds != -1 && autoPlayRemainingRounds <= 0)
            {
                currentState = GameState.Idle;
                StopAutoPlay();
            }
            else
            {
                // Before requesting the next spin, verify the player can still afford it.
                // If not, stop autoplay (restores all UI) then show the popup.
                double totalPay = GetTotalPay();
                if (playerData.balance < totalPay)
                {
                    currentState = GameState.Idle;
                    StopAutoPlay();
                    if (popupManager != null) popupManager.ShowInsufficientFundsError();
                }
                else
                {
                    currentState = GameState.Idle;
                    RequestSpin();
                }
            }
        }
        else
        {
            currentState = GameState.Idle;
        }
    }

    #endregion

    #region Spin Speed Control

    internal void SetSpinSpeed(SpinSpeed speed)
    {
        currentSpinSpeed = speed;
    }

    #endregion



    #region Auto Play

    internal void StartAutoPlay(int rounds)
    {
        if (currentState != GameState.Idle) return;

        // Check balance BEFORE locking any UI — if insufficient, show popup and bail.
        double totalPay = GetTotalPay();
        if (playerData.balance < totalPay)
        {
            if (popupManager != null) popupManager.ShowInsufficientFundsError();
            return;
        }

        isAutoPlaying = true;
        autoPlayTotalRounds = rounds;
        autoPlayRemainingRounds = rounds;

        uiManager.OnAutoPlayStarted();
        RequestSpin();
    }

    internal void StopAutoPlay()
    {
        isAutoPlaying = false;
        autoPlayRemainingRounds = 0;

        uiManager.OnAutoPlayStopped();
    }

    #endregion

    #region Connection Events

    internal void OnBalanceSyncReceived(double balance)
    {
        if (playerData == null) return;

        playerData.balance = balance;
        if (gameConfig?.bonusWheel != null && lastResult?.playerData != null)
        {
            // Keep finalization from restoring an older balance after a server sync.
            lastResult.playerData.balance = balance;
        }

        // A BLB balance sync can arrive before the reels settle. Keep the on-screen post-bet amount until presentation.
        bool isBlbSpinInFlight = gameConfig?.bonusWheel != null && IsSpinning();
        if (currentState != GameState.ShowingWin && !isBlbSpinInFlight) uiManager?.UpdateBalanceDisplay();
    }

    internal void OnDisconnected()
    {
        if (IsPresentingBlbBonusWheel)
        {
            // The wheel result is already here. Let the local presentation finish and stop future bets.
            if (isAutoPlaying) StopAutoPlay();
            return;
        }

        AudioManager.Instance?.StopBlbReelSpinning();
        bool wasShowingWin = currentState == GameState.ShowingWin;
        if (spinCoroutine != null)
        {
            StopCoroutine(spinCoroutine);
            spinCoroutine = null;
        }

        if (isAutoPlaying)
        {
            StopAutoPlay();
        }

        currentState = GameState.Idle;
        if (wasShowingWin)
        {
            // The paid result is already settled. Release the HUD before reconnecting.
            lastResult = null;
            uiManager.OnSpinCompleted();
        }

        // Note: The disconnection popup is shown by SocketIOManager.OnSocketDisconnected()
        // to avoid duplicates. GameManager only cleans up state here.
    }

    internal void ExitGame()
    {
        AudioManager.Instance?.StopBlbReelSpinning();
        socketManager.CloseSocket();

    }

    #endregion

    #region Helper Methods

    internal double GetTotalPay()
    {
        // BLB provides the total stake at the same index as the line bet.
        return gameConfig.totalBets[currentBetIndex];
    }

    /// <summary>
    /// Calculates the displayed BLB payout for one qualifying line at the selected line bet.
    /// </summary>
    internal bool TryGetLinePayout(string payoutKey, out double payout)
    {
        payout = 0;
        if (string.IsNullOrEmpty(payoutKey) || gameConfig?.payMultipliers == null ||
            !gameConfig.payMultipliers.TryGetValue(payoutKey, out double multiplier))
        {
            return false;
        }

        payout = currentBetAmount * multiplier;
        return true;
    }

    internal bool CanAffordBet()
    {
        double totalPay = GetTotalPay();
        return playerData.balance >= totalPay;
    }

    internal bool IsSpinning()
    {
        return currentState == GameState.Spinning || currentState == GameState.Stopping;
    }

    #endregion
}