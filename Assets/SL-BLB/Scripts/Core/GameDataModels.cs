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
    // The server uses "double", which is a C# keyword.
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
    public string description;
    public string group;
    public string kind;
    public bool doubled;
}


[Serializable]
public class ServerPlayer
{
    public double balance;
}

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
    public double winAmount;
    public double lineWin;
    public double totalBet;
    public bool capped;
    public List<ServerBlbLineWin> lineWins;
    public ServerBlbBonusWheelResult bonusWheel;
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
public class ServerPosition
{
    public int row;
    public int col;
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
    public int reelCount;
    public int rowCount = 3;
    public int symbolCount;
    public int paylineCount;
    public List<List<int>> paylines;

    // The same index selects the line bet and total stake.
    public List<double> availableBets;
    public List<double> totalBets;
    public List<SymbolInfo> symbols;

    public double doubleFactor;
    public Dictionary<string, double> payMultipliers;
    public BlbBonusWheelFeature bonusWheel;
}

[Serializable]
public class SymbolInfo
{
    public int id;
    public string name;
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
    public List<List<int>> resultMatrix; // Reel columns, each ordered top to bottom.
    public double winAmount;
    public List<WinLine> winLines;
    public PlayerData playerData;

    // Server-authoritative Blazing Bull paid-spin details.
    public double lineWin;
    public double totalBet;
    public bool capped;
    public BlbBonusWheelResult blbBonusWheel; // Assigned when the server returns a usable wheel award.
}

[Serializable]
public class WinLine
{
    public int lineId;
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
    ShowingWin
}

public enum SpinSpeed
{
    Normal,
    Turbo,
    QuickSpin
}

#endregion

#region Helper Classes for Conversion

/// <summary>
/// Converts BLB server payloads to client game data.
/// </summary>
public static class InitDataConverter
{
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
            doubleFactor = features.doubleFeature?.factor ?? 1,
            payMultipliers = features.pays,
            bonusWheel = wheel,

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

    private static List<List<int>> TransposeResultMatrix(List<List<string>> serverRows, int reelCount, int symbolCount)
    {
        int rowCount = serverRows.Count;
        var matrix = new List<List<int>>(reelCount);

        for (int col = 0; col < reelCount; col++)
        {
            var column = new List<int>(rowCount);
            for (int row = 0; row < rowCount; row++)
            {
                if (!int.TryParse(serverRows[row][col], out int symbolId) || symbolId < 0 || symbolId >= symbolCount)
                {
                    throw new ArgumentException($"Blazing Bull result has an invalid symbol ID at row {row}, column {col}.", nameof(serverRows));
                }

                column.Add(symbolId);
            }
            matrix.Add(column);
        }

        return matrix;
    }

}

#endregion
