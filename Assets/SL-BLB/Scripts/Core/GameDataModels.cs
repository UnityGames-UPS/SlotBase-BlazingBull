using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

#region Server Communication Models

[Serializable]
public class InitData
{
    public string id = "initData";
    public ServerGameData gameData;
    public ServerFeatures features;
    public ServerUIData uiData;
    public ServerPlayer player;
    public JackpotData jackpotData;
}

[Serializable]
public class JackpotData
{
    public JackpotValues values;//jackpotfeature

}

[Serializable]
public class JackpotValues
{
    public string miniJackpot;
    public string minorJackpot;
    public string majorJackpot;
    public string grandJackpot;
}

[Serializable]
public class JackpotSyncData
{
    public string gameId;
    public JackpotValues values;
}

[Serializable]
public class ServerGameData
{
    public List<List<int>> lines;
    public List<double> bets;
    public double creditDivisor = 5;
    public int totalLines;

    // Blazing Bull uses the same bet index in both lists.
    public List<double> lineBets;
    public List<double> totalBets;
}

[Serializable]
public class ServerFeatures
{
    public USpinFeature uSpin;
    public MoneyBagFeature moneyBag;
    public FreeGamesFeature freeGames;
    public int betMultiplier;
    public int maxWinMultiplier;
    public int minWinMultiplier;

    // Blazing Bull init features.
    [JsonProperty("double")]
    public BlbDoubleFeature doubleFeature;
    public Dictionary<string, double> pays;
    public BlbBonusWheelFeature bonusWheel;
}

[Serializable]
public class BlbDoubleFeature
{
    public double factor;
}

[Serializable]
public class BlbBonusWheelFeature
{
    public int symbolId;
    public int minOnPayline;
    public bool prizesKnown;

    // Keep payload order because repeated multipliers occupy separate slices.
    public List<BlbWheelSegment> segments;
}

[Serializable]
public class BlbWheelSegment
{
    public double multiplier;
    public string label;
}

[Serializable]
public class USpinFeature
{
    public bool enabled;
    public int minTrigger;
    public int symbolId;
    public List<USpinSegment> segments;
}

[Serializable]
public class USpinSegment
{
    public int sliceIndex;
    public string type;
    public double multiplier;
    public int freeGames;
}

[Serializable]
public class MoneyBagFeature
{
    public bool enabled;
    public int minTrigger;
    public int symbolId;
    public int bagCount;
}

[Serializable]
public class FreeGamesFeature
{
    public bool enabled;
    public double payMultiplier;
    public int maxTotalFreeGames;
}

[Serializable]
public class ExtraSpinsData
{
    [JsonProperty("2")] public int _2; // Keep for safety/compatibility with UI
    [JsonProperty("3")] public int _3;
    [JsonProperty("4")] public int _4;
    [JsonProperty("5")] public int _5;
}

[Serializable]
public class ServerUIData
{
    public PaylineData paylines;
}

[Serializable]
public class PaylineData
{
    public List<ServerSymbolInfo> symbols;
}

[Serializable]
public class ServerSymbolInfo
{
    public int id;
    public string name;
    public List<double> multiplier; // Keep for fallback compatibility
    public List<double> payout;
    public string description;
    public int minMatch;

    // Blazing Bull paytable metadata.
    public string group;
    public string kind;
    public bool doubled;
}


[Serializable]
public class ServerPlayer
{
    public double balance;
}

// ============================================================================
// FIXED: Server Response Models - Must match actual server JSON structure
// ============================================================================

[Serializable]
public class ServerSpinResponse
{
    public string id = "ResultData";
    public bool success;
    public List<List<string>> matrix; // Root level matrix sent by server
    public ServerPlayerBalance player;
    public ServerPayload payload;
}

[Serializable]
public class ServerPlayerBalance
{
    public double? balance; // Nullable because server sends null
}

[Serializable]
public class ServerPayload
{
    public List<List<string>> reels;        // Keep for fallback compatibility
    public double totalWin;                  // Keep for fallback compatibility
    public int scatterCount;
    public bool scatterTriggered;
    public bool isRoundOver;                 // True when free spin round is over
    public double totalRoundWin;             // Total round win (at payload level when isRoundOver)

    public double winAmount;                 // Shared cash win for the spin.

    // Blazing Bull paid-spin fields.
    public double lineWin;
    public double totalBet;
    public bool capped;
    public List<ServerBlbLineWin> lineWins;
    public ServerBlbBonusWheelResult bonusWheel;

    // Legacy CNY fields.
    public double grandTotalWin;
    public double netReturnRatio;
    public List<ServerWaysWin> waysWins;
    public ServerUSpinResult uSpin;
    public ServerMoneyBagResult moneyBag;
    public ServerFreeGamesResult freeGames;
}

[Serializable]
public class ServerBlbLineWin
{
    public int lineIndex;                    // Zero-based index into the init paylines.
    public int lineNumber;                   // One-based number shown to the player.
    public string category;
    public List<int> symbolIds;
    public List<ServerPosition> positions;
    public int matchCount;
    public double baseMultiplier;
    public int doubleCount;
    public double lineMultiplier;
    public double win;                       // Server-calculated cash payout for this line.
}

[Serializable]
public class ServerBlbBonusWheelResult
{
    public bool triggered;
    public List<int> lineIndexes;           // Zero-based indexes into the init paylines.
    public List<ServerPosition> positions;  // Cells that triggered the wheel across those paylines.
    public int stopIndex = -1;             // Zero-based index into the init wheel segments.
    public double? multiplier;
    public string label;
    public double? win;                    // Server-calculated wheel payout.
    public bool prizesKnown;
}

[Serializable]
public class ServerWaysWin
{
    public int symbolId;
    public int matchCount;
    public int waysCount;
    public List<ServerPosition> matchedPositions;
    public double basePayout;
    public double appliedMultiplier;
    public double winInCredits;
    public double winInCash;
    public string winType;
}

[Serializable]
public class ServerPosition
{
    public int row;
    public int col;
}

[Serializable]
public class ServerUSpinResult
{
    public bool triggered;
    public ServerUSpinResultDetail result;
}

[Serializable]
public class ServerUSpinResultDetail
{
    public int sliceIndex;
    public string type;
    public double multiplierAwarded;
    public int freeGamesAwarded;
    public double winInCash;
}

[Serializable]
public class ServerMoneyBagResult
{
    public bool triggered;
    public ServerMoneyBagResultDetail result;
}

[Serializable]
public class ServerMoneyBagResultDetail
{
    public int pickedIndex;
    public List<int> revealed;
    public int creditsAwarded;
    public double winInCash;
}

[Serializable]
public class ServerFreeGamesResult
{
    public bool triggered;
    public int totalAwarded;
    public int played;
    public double totalFreeGamesWin;
}

// ============================================================================
// Client-Side Spin Request
// ============================================================================

[Serializable]
public class SpinRequest
{
    public string type = "SPIN";
    public SpinPayload payload;
}

[Serializable]
public class SpinPayload
{
    public int betIndex;
    public bool isFreeSpin;
}

[Serializable]
public class JackpotOpenRequest
{
    public string type = "JACKPOT_OPEN";
    public JackpotOpenPayload payload = new JackpotOpenPayload();
}

[Serializable]
public class JackpotOpenPayload
{
  public string tier;
}


#endregion

#region Game Configuration (Client Side Converted)

[Serializable]
public class GameConfig
{
    public int reelCount = 5;
    public int rowCount = 3;
    public int symbolCount = 13;
    public int paylineCount = 243;
    public List<List<int>> paylines;
    public List<double> availableBets;
    public List<SymbolInfo> symbols;

    // Wild configuration
    public int wildSymbolId = 10;      // Base wild (10)

    // Scatter configuration
    public int scatterSymbolId = 11;   // USpin is ID 11

    public int betMultiplier = 1;      // CNY is cash-bet based, multiplier default is 1
    public double creditDivisor = 25;  // Credit divisor sent in initData
    public int maxWinMultiplier = 10000;
    public int minWinMultiplier = 10;
    public int initialFreeSpins = 12;
    public ExtraSpinsData extraSpinsData; // Keep to avoid compilation error in UI

    // Legacy CNY wheel configuration.
    public List<USpinSegment> uSpinSegments;

    // Blazing Bull init configuration. availableBets holds the per-line bets.
    public List<double> totalBets;
    public double doubleFactor;
    public Dictionary<string, double> payMultipliers;
    public BlbBonusWheelFeature bonusWheel;
}

[Serializable]
public class SymbolInfo
{
    public int id;
    public string name;
    public List<double> multipliers;
    public bool isWild;
    public bool isScatter;
    public int wildMultiplier = 1;
    public int minMatch;

    // Blazing Bull rules and symbol card content.
    public string group;
    public string kind;
    public bool doubled;
    public string description;
}

#endregion

#region Player & Game State (Client Side)

[Serializable]
public class PlayerData
{
    public double balance;
    public int currentBetIndex;
}

[Serializable]
public class SpinResult
{
    public List<List<int>> resultMatrix;  // Client uses int matrix
    public double winAmount;
    public double grandTotalWin;
    public List<WinLine> winLines;
    public PlayerData playerData;

    // Server-authoritative Blazing Bull paid-spin details.
    public double lineWin;
    public double totalBet;
    public bool capped;
    public BlbBonusWheelResult blbBonusWheel; // Assigned when the server returns a usable wheel award.

    public FreeSpinData freeSpinData;
    public ScatterData scatterData;
    public OverlayScatterData overlayScatterData; // Keep for safety/UI compilation
    public Dictionary<string, int> stickyWilds;  // Keep for safety/UI compilation

    // Server-authoritative free spin state
    public int serverSpinsRemaining;
    public int serverSpinsUsed;
    public int serverTotalSpins;
    public double serverTotalRoundWin;
    public bool isRoundOver;
    
    // Server-authoritative wheel data
    public USpinResultData uSpinData;
    public MoneyBagResultData moneyBagData;

    public double GetMoneyBagWin()
    {
        return (moneyBagData != null && moneyBagData.triggered) ? moneyBagData.winInCash : 0;
    }

    public double GetUSpinCashWin()
    {
        return (uSpinData != null && uSpinData.triggered && uSpinData.type == "MULTIPLIER") ? uSpinData.winInCash : 0;
    }

    public double GetTotalFeatureDeferredWins()
    {
        return GetMoneyBagWin() + GetUSpinCashWin();
    }
}

[Serializable]
public class WinLine
{
    public int lineId;
    public int symbolId;         // Legacy CNY symbol ID. BLB uses landed cell IDs.
    public List<int> positions;  // Flat positions: row * reel count + col.
    public double winAmount;
}

[Serializable]
public class BlbBonusWheelResult
{
    public List<int> lineIndexes;
    public List<int> positions; // Flat positions: row * reel count + col.
    public int stopIndex;
    public double multiplier;
    public string label;
    public double winAmount;
    public bool prizesKnown;
}

[Serializable]
public class FreeSpinData
{
    public bool isTriggered;
    public int spinsAwarded;
    public int remainingSpins;
    public bool isBought;
}

[Serializable]
public class ScatterData
{
    public bool isTriggered;
    public int scatterCount;
    public double winAmount;
}

[Serializable]
public class OverlayScatterData
{
    public bool isTriggered;
    public int count;
    public int extraSpins;
    public List<List<int>> positions;
}

[Serializable]
public class USpinResultData
{
    public bool triggered;
    public int sliceIndex;
    public string type;
    public double multiplierAwarded;
    public int freeGamesAwarded;
    public double winInCash;
}

[Serializable]
public class MoneyBagResultData
{
    public bool triggered;
    public int pickedIndex;
    public List<int> revealed;
    public int creditsAwarded;
    public double winInCash;
}

#endregion

#region Platform Communication

[Serializable]
public class AuthData
{
    public string token;
    public string socketURL;
    public string nameSpace;
}

#endregion

#region Enums

public enum GameState
{
    Initializing,
    Idle,
    Spinning,
    Stopping,
    ShowingWin,
    FreeSpinMode
}

public enum SpinSpeed
{
    Normal,
    Turbo,
    QuickSpin
}

public enum WinPopupType
{
    RegularWin,         // Normal credit win (multiplier < 500x)
    BigWin,             // Big win (multiplier >= 500x)
    FreeSpinTrigger,    // Free spins awarded from wheel
    MoneyBagCollect,    // Money bag feature collect
    FreeSpinComplete    // All free spins completed
}

#endregion

#region Helper Classes for Conversion

/// <summary>
/// Converts server data to client GameConfig
/// </summary>
public static class InitDataConverter
{
    // Legacy CNY init mapping retained during the Blazing Bull migration.
    internal static GameConfig ConvertToGameConfig(InitData serverData)
    {
        var config = new GameConfig
        {
            reelCount = 5,
            rowCount = (serverData.gameData.totalLines == 243) ? 3 : (serverData.gameData.totalLines == 1024 ? 4 : 3),
            symbolCount = serverData.uiData.paylines.symbols.Count,
            paylineCount = serverData.gameData.totalLines,
            paylines = serverData.gameData.lines,
            availableBets = serverData.gameData.bets,
            creditDivisor = (serverData.gameData != null && serverData.gameData.creditDivisor > 0) ? serverData.gameData.creditDivisor : 25,
            symbols = new List<SymbolInfo>()
        };

        foreach (var serverSymbol in serverData.uiData.paylines.symbols)
        {
            var symbolInfo = new SymbolInfo
            {
                id = serverSymbol.id,
                name = serverSymbol.name,
                multipliers = new List<double>(),
                isWild = serverSymbol.name.ToLower().Contains("wild"),
                isScatter = serverSymbol.name.ToLower().Contains("scatter") || 
                            serverSymbol.name.ToLower().Contains("uspin") || 
                            serverSymbol.name.ToLower().Contains("moneybag"),
                minMatch = serverSymbol.minMatch
            };

            // Store raw payout values for info page
            if (serverSymbol.payout != null)
            {
                for (int i = serverSymbol.payout.Count - 1; i >= 0; i--)
                {
                    symbolInfo.multipliers.Add(serverSymbol.payout[i]);
                }
            }
            config.symbols.Add(symbolInfo);

            if (symbolInfo.isWild)
            {
                config.wildSymbolId = symbolInfo.id;
            }
            if (symbolInfo.isScatter && symbolInfo.name.ToLower().Contains("uspin"))
            {
                config.scatterSymbolId = symbolInfo.id;
            }
        }

        if (serverData.features != null)
        {
            config.betMultiplier = serverData.features.betMultiplier > 0 ? serverData.features.betMultiplier : 1;
            config.maxWinMultiplier = serverData.features.maxWinMultiplier;
            config.minWinMultiplier = serverData.features.minWinMultiplier;

            if (serverData.features.freeGames != null)
            {
                config.initialFreeSpins = serverData.features.freeGames.maxTotalFreeGames;
            }

            if (serverData.features.uSpin != null && serverData.features.uSpin.segments != null)
            {
                config.uSpinSegments = serverData.features.uSpin.segments;
            }
        }

        return config;
    }

    /// <summary>
    /// Converts the Blazing Bull game:init payload to the client configuration.
    /// </summary>
    internal static GameConfig ConvertBlbGameConfig(InitData serverData)
    {
        if (serverData == null) throw new ArgumentNullException(nameof(serverData));

        const int rowsPerReel = 3;
        var game = serverData.gameData;
        var features = serverData.features;
        var symbols = serverData.uiData?.paylines?.symbols;
        var wheel = features?.bonusWheel;

        if (game?.lines == null || game.lines.Count == 0 || game.lines.Count != game.totalLines)
        {
            throw new ArgumentException("Blazing Bull init requires paylines matching totalLines.", nameof(serverData));
        }

        // Each payline specifies one row index per reel.
        int reelCount = game.lines[0]?.Count ?? 0;
        if (reelCount == 0 || game.lines.Any(line =>
            line == null || line.Count != reelCount || line.Any(row => row < 0 || row >= rowsPerReel)))
        {
            throw new ArgumentException("Blazing Bull paylines must have consistent reel counts and valid row indices.", nameof(serverData));
        }

        // The controls and total stake both use the selected bet index.
        if (game.lineBets == null || game.totalBets == null ||
            game.lineBets.Count == 0 || game.lineBets.Count != game.totalBets.Count)
        {
            throw new ArgumentException("Blazing Bull init requires paired lineBets and totalBets.", nameof(serverData));
        }

        if (symbols == null || symbols.Count == 0 || symbols.Any(symbol => symbol == null))
        {
            throw new ArgumentException("Blazing Bull init requires symbol metadata.", nameof(serverData));
        }

        if (wheel?.segments == null || wheel.segments.Count == 0)
        {
            throw new ArgumentException("Blazing Bull init requires bonus wheel segments.", nameof(serverData));
        }

        return new GameConfig
        {
            reelCount = reelCount,
            rowCount = rowsPerReel,
            symbolCount = symbols.Count,
            paylineCount = game.totalLines,
            paylines = game.lines,
            availableBets = game.lineBets,
            totalBets = game.totalBets,
            creditDivisor = game.creditDivisor,
            doubleFactor = features.doubleFeature?.factor ?? 1,
            payMultipliers = features.pays,
            bonusWheel = wheel,

            // BLB has no wild. The existing bonus visual hook uses the SPIN symbol ID.
            wildSymbolId = -1,
            scatterSymbolId = wheel.symbolId,
            initialFreeSpins = 0,

            symbols = symbols.Select(symbol => new SymbolInfo
            {
                id = symbol.id,
                name = symbol.name,
                group = symbol.group,
                kind = symbol.kind,
                doubled = symbol.doubled,
                description = symbol.description
            }).ToList()
        };
    }

    internal static PlayerData ConvertToPlayerData(ServerPlayer serverPlayer, int defaultBetIndex = 0)
    {
        return new PlayerData
        {
            balance = serverPlayer.balance,
            currentBetIndex = defaultBetIndex
        };
    }

    /// <summary>
    /// Converts a successful Blazing Bull paid spin, including any wheel award, to the client result.
    /// </summary>
    internal static SpinResult ConvertBlbSpinResult(ServerSpinResponse serverResponse, GameConfig gameConfig)
    {
        if (serverResponse == null) throw new ArgumentNullException(nameof(serverResponse));
        if (gameConfig == null) throw new ArgumentNullException(nameof(gameConfig));

        var payload = serverResponse.payload;
        if (!serverResponse.success || payload == null || serverResponse.player?.balance == null)
        {
            throw new ArgumentException("Blazing Bull result requires a successful spin, payload, and settled balance.", nameof(serverResponse));
        }

        if (gameConfig.reelCount <= 0 || gameConfig.rowCount <= 0 || gameConfig.symbolCount <= 0)
        {
            throw new ArgumentException("Blazing Bull result requires valid reel, row, and symbol counts from init.", nameof(gameConfig));
        }

        // The server sends rows, while SlotView reads one column per reel.
        var serverRows = serverResponse.matrix;
        if (serverRows == null || serverRows.Count != gameConfig.rowCount ||
            serverRows.Any(row => row == null || row.Count != gameConfig.reelCount))
        {
            throw new ArgumentException("Blazing Bull result matrix must match the grid dimensions from init.", nameof(serverResponse));
        }

        return new SpinResult
        {
            resultMatrix = TransposeResultMatrix(serverRows, gameConfig.reelCount, gameConfig.symbolCount),
            winAmount = payload.winAmount,
            lineWin = payload.lineWin,
            totalBet = payload.totalBet,
            capped = payload.capped,
            winLines = ConvertBlbWinningLines(payload.lineWins, gameConfig),
            blbBonusWheel = ConvertBlbBonusWheelResult(payload.bonusWheel, gameConfig),
            playerData = new PlayerData { balance = serverResponse.player.balance.Value }
        };
    }

    private static List<WinLine> ConvertBlbWinningLines(List<ServerBlbLineWin> serverLines, GameConfig gameConfig)
    {
        var winLines = new List<WinLine>(serverLines?.Count ?? 0);
        if (serverLines == null) return winLines;

        foreach (var line in serverLines)
        {
            if (line == null || line.lineIndex < 0 || line.lineIndex >= gameConfig.paylineCount ||
                line.positions == null || line.positions.Count == 0)
            {
                throw new ArgumentException("Blazing Bull winning line requires a valid line index and at least one cell.", nameof(serverLines));
            }

            var positions = new List<int>(line.positions.Count);
            foreach (var position in line.positions)
            {
                if (!IsBlbPositionOnGrid(position, gameConfig))
                {
                    throw new ArgumentException($"Blazing Bull line {line.lineIndex} contains a cell outside the grid.", nameof(serverLines));
                }

                positions.Add(FlattenBlbPosition(position, gameConfig));
            }

            winLines.Add(new WinLine
            {
                lineId = line.lineIndex,
                symbolId = -1, // A BLB line can contain several different symbols.
                positions = positions,
                winAmount = line.win
            });
        }

        return winLines;
    }

    private static BlbBonusWheelResult ConvertBlbBonusWheelResult(ServerBlbBonusWheelResult serverWheel, GameConfig gameConfig)
    {
        if (serverWheel?.triggered != true) return null;

        // Keep the paid spin and settled balance usable if the wheel cannot be presented.
        int segmentCount = gameConfig.bonusWheel?.segments?.Count ?? 0;
        if (serverWheel.stopIndex < 0 || serverWheel.stopIndex >= segmentCount)
        {
            UnityEngine.Debug.LogWarning("[BLB] Bonus wheel result has a stop index outside the configured wheel.");
            return null;
        }

        if (serverWheel.lineIndexes == null || serverWheel.lineIndexes.Count == 0 ||
            serverWheel.lineIndexes.Any(index => index < 0 || index >= gameConfig.paylineCount) ||
            serverWheel.positions == null || serverWheel.positions.Count == 0 ||
            serverWheel.positions.Any(position => !IsBlbPositionOnGrid(position, gameConfig)))
        {
            UnityEngine.Debug.LogWarning("[BLB] Bonus wheel result is missing valid trigger paylines or grid positions.");
            return null;
        }

        double multiplier = serverWheel.multiplier ?? double.NaN;
        double winAmount = serverWheel.win ?? double.NaN;
        if (double.IsNaN(multiplier) || double.IsInfinity(multiplier) || multiplier < 0 ||
            double.IsNaN(winAmount) || double.IsInfinity(winAmount) || winAmount < 0)
        {
            UnityEngine.Debug.LogWarning("[BLB] Bonus wheel result is missing a valid multiplier or payout.");
            return null;
        }

        return new BlbBonusWheelResult
        {
            lineIndexes = serverWheel.lineIndexes.Distinct().ToList(),
            positions = serverWheel.positions.Select(position => FlattenBlbPosition(position, gameConfig)).Distinct().ToList(),
            stopIndex = serverWheel.stopIndex,
            multiplier = multiplier,
            label = serverWheel.label,
            winAmount = winAmount,
            // Awarded results can still carry false, so keep the flag as metadata.
            prizesKnown = serverWheel.prizesKnown
        };
    }

    private static bool IsBlbPositionOnGrid(ServerPosition position, GameConfig gameConfig)
    {
        return position != null && position.row >= 0 && position.row < gameConfig.rowCount &&
            position.col >= 0 && position.col < gameConfig.reelCount;
    }

    private static int FlattenBlbPosition(ServerPosition position, GameConfig gameConfig)
    {
        return position.row * gameConfig.reelCount + position.col;
    }

    /// <summary>
    /// Converts a legacy CNY server response to the client spin result.
    /// </summary>
    internal static SpinResult ConvertServerResponseToSpinResult(ServerSpinResponse serverResponse, double currentBalance, double betAmount, GameConfig gameConfig)
    {
        double winAmountVal = serverResponse.payload.winAmount > 0 ? serverResponse.payload.winAmount : serverResponse.payload.totalWin;
        double totalPay = (gameConfig != null && gameConfig.creditDivisor > 0) ? betAmount * gameConfig.creditDivisor : betAmount * 25;
        double newBalance = serverResponse.player?.balance ?? CalculateNewBalance(currentBalance, totalPay, winAmountVal);

        int spinsRemaining = 0;
        int spinsUsed = 0;
        int totalSpins = 0;
        double totalRoundWin = 0;
        bool isRoundOver = false;

        if (serverResponse.payload.freeGames != null)
        {
            spinsRemaining = serverResponse.payload.freeGames.totalAwarded - serverResponse.payload.freeGames.played;
            spinsUsed = serverResponse.payload.freeGames.played;
            totalSpins = serverResponse.payload.freeGames.totalAwarded;
            totalRoundWin = serverResponse.payload.freeGames.totalFreeGamesWin;
            isRoundOver = serverResponse.payload.freeGames.played >= serverResponse.payload.freeGames.totalAwarded && serverResponse.payload.freeGames.totalAwarded > 0;
        }
        else
        {
            isRoundOver = serverResponse.payload.isRoundOver;
            totalRoundWin = serverResponse.payload.totalRoundWin;
        }

        double grandTotalWinVal = serverResponse.payload.grandTotalWin > 0 
            ? serverResponse.payload.grandTotalWin 
            : (winAmountVal + (serverResponse.payload.moneyBag != null && serverResponse.payload.moneyBag.result != null ? serverResponse.payload.moneyBag.result.winInCash : 0) + (serverResponse.payload.uSpin != null && serverResponse.payload.uSpin.result != null ? serverResponse.payload.uSpin.result.winInCash : 0));

        var result = new SpinResult
        {
            resultMatrix = ConvertReelsToMatrix(serverResponse.payload.reels, serverResponse.matrix, serverResponse.payload.waysWins, gameConfig),
            winAmount = winAmountVal,
            grandTotalWin = grandTotalWinVal,
            winLines = ConvertWinningLines(serverResponse.payload.waysWins, gameConfig),

            playerData = new PlayerData
            {
                balance = newBalance,
                currentBetIndex = 0
            },

            freeSpinData = (serverResponse.payload.freeGames != null && serverResponse.payload.freeGames.triggered)
                ? new FreeSpinData
                {
                    isTriggered = true,
                    spinsAwarded = serverResponse.payload.freeGames.totalAwarded,
                    remainingSpins = serverResponse.payload.freeGames.totalAwarded - serverResponse.payload.freeGames.played,
                    isBought = false
                }
                : null,

            scatterData = serverResponse.payload.scatterTriggered
                ? new ScatterData
                {
                    isTriggered = true,
                    scatterCount = serverResponse.payload.scatterCount,
                    winAmount = 0
                }
                : null,

            overlayScatterData = null,
            stickyWilds = null,

            serverSpinsRemaining = spinsRemaining,
            serverSpinsUsed = spinsUsed,
            serverTotalSpins = totalSpins,
            serverTotalRoundWin = totalRoundWin,
            isRoundOver = isRoundOver,
            
            uSpinData = (serverResponse.payload.uSpin != null && serverResponse.payload.uSpin.triggered && serverResponse.payload.uSpin.result != null)
                ? new USpinResultData
                {
                    triggered = true,
                    sliceIndex = serverResponse.payload.uSpin.result.sliceIndex,
                    type = serverResponse.payload.uSpin.result.type,
                    multiplierAwarded = serverResponse.payload.uSpin.result.multiplierAwarded,
                    freeGamesAwarded = serverResponse.payload.uSpin.result.freeGamesAwarded,
                    winInCash = serverResponse.payload.uSpin.result.winInCash
                }
                : null,
                
            moneyBagData = (serverResponse.payload.moneyBag != null && serverResponse.payload.moneyBag.triggered && serverResponse.payload.moneyBag.result != null)
                ? new MoneyBagResultData
                {
                    triggered = true,
                    pickedIndex = serverResponse.payload.moneyBag.result.pickedIndex,
                    revealed = serverResponse.payload.moneyBag.result.revealed,
                    creditsAwarded = serverResponse.payload.moneyBag.result.creditsAwarded,
                    winInCash = serverResponse.payload.moneyBag.result.winInCash
                }
                : null
        };

        return result;
    }

    private static List<List<int>> ConvertReelsToMatrix(List<List<string>> serverReels, List<List<string>> serverMatrix, List<ServerWaysWin> waysWins, GameConfig gameConfig)
    {
        var sourceReels = serverMatrix ?? serverReels;
        int rowCount = gameConfig != null ? gameConfig.rowCount : 3;

        if (sourceReels == null || sourceReels.Count == 0)
        {
            UnityEngine.Debug.LogError("Invalid server reels/matrix: sourceReels is null or empty");
            return GenerateDefaultMatrix(rowCount);
        }

        return TransposeResultMatrix(sourceReels, sourceReels[0].Count);
    }

    private static List<List<int>> TransposeResultMatrix(List<List<string>> sourceReels, int reelCount, int? blbSymbolCount = null)
    {
        int rowCount = sourceReels.Count;
        var matrix = new List<List<int>>(reelCount);

        for (int col = 0; col < reelCount; col++)
        {
            var column = new List<int>(rowCount);
            for (int row = 0; row < rowCount; row++)
            {
                if (col >= sourceReels[row].Count)
                {
                    UnityEngine.Debug.LogError($"Invalid server data at row {row}, col {col}");
                    column.Add(0);
                    continue;
                }

                string symbolStr = sourceReels[row][col];
                if (!int.TryParse(symbolStr, out int symbolId) ||
                    (blbSymbolCount.HasValue && (symbolId < 0 || symbolId >= blbSymbolCount.Value)))
                {
                    if (blbSymbolCount.HasValue)
                    {
                        throw new ArgumentException($"Blazing Bull result has an invalid symbol ID at row {row}, column {col}.", nameof(sourceReels));
                    }

                    UnityEngine.Debug.LogError($"Failed to parse symbol: {symbolStr}");
                    column.Add(0);
                    continue;
                }

                column.Add(symbolId);
            }
            matrix.Add(column);
        }

        return matrix;
    }

    private static List<List<int>> GenerateDefaultMatrix(int rowCount)
    {
        var matrix = new List<List<int>>();
        for (int col = 0; col < 5; col++)
        {
            var column = new List<int>();
            for (int row = 0; row < rowCount; row++)
            {
                column.Add(0);
            }
            matrix.Add(column);
        }
        return matrix;
    }

    private static List<WinLine> ConvertWinningLines(List<ServerWaysWin> serverWaysWins, GameConfig gameConfig)
    {
        var winLines = new List<WinLine>();
        if (serverWaysWins == null) return winLines;

        int index = 0;
        foreach (var waysWin in serverWaysWins)
        {
            var flatPositions = new List<int>();
            if (waysWin.matchedPositions != null)
            {
                foreach (var pos in waysWin.matchedPositions)
                {
                    int flatIndex = pos.row * 5 + pos.col;
                    flatPositions.Add(flatIndex);
                }
            }

            winLines.Add(new WinLine
            {
                lineId = index++,
                symbolId = waysWin.symbolId,
                positions = flatPositions,
                winAmount = waysWin.winInCash
            });
        }

        return winLines;
    }

    private static double CalculateNewBalance(double currentBalance, double totalPay, double winAmount)
    {
        return currentBalance + winAmount;
    }
}

#endregion
