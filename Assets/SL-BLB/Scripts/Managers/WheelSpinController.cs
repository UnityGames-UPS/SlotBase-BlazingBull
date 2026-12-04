using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using DG.Tweening;
using System;
using TMPro;

public enum WheelSegmentType
{
    Multiplier,
    FreeGames
}

public enum BlbWheelWedgeColor
{
    Unassigned,
    Yellow,
    Red,
    Pink,
    Blue,
    Green
}

[Serializable]
public class WheelSegmentData
{
    public WheelSegmentType type;
    [Tooltip("Only for FreeGames type")] public string featureName; 
    public TextMeshProUGUI valueText;
    [Tooltip("Artwork color of this BLB wheel slice, used by the win popup.")]
    public BlbWheelWedgeColor blbWedgeColor;
    
    [HideInInspector] public double assignedValue;
    public int serverIndex = -1;

    // BLB supplies the label at runtime. Keep it for subsequent layout refreshes.
    [NonSerialized] internal string blbLabel;
}

public class WheelSpinController : MonoBehaviour
{
    [Header("Wheel Configuration")]
    [SerializeField] private RectTransform wheelRect;
    [SerializeField] private RectTransform arrowRect;

    [Header("Segments (CLOCKWISE ORDER)")]
    [SerializeField] private List<WheelSegmentData> segments = new List<WheelSegmentData>();

    [Header("Angle Settings")]
    [Tooltip("Angle where segment[0] center is located. 90 = Top.")]
    [SerializeField] private float startOffsetAngle = 90f;

    [Header("Text Alignment")]
    [SerializeField] private float textRadius = 250f;
    [SerializeField] private bool faceOutward = true;
    [Tooltip("Sprite asset for BLB wedge labels. Digits use indexes 0-9, and X uses index 10.")]
    [SerializeField] private TMP_SpriteAsset blbWedgeLabelSprites;

    [Header("Spin Settings")]
    [SerializeField] private float spinDuration = 5f;
    [SerializeField] private int extraSpins = 4;
    [SerializeField] private Ease spinEase = Ease.OutCubic;
    [Tooltip("Play the BLB rolling and landing cues for this wheel.")]
    [SerializeField] private bool useBlbGameplaySounds;
    [Tooltip("Fine-tune the landing position. Positive shifts clockwise.")]
    [SerializeField] private float alignmentOffset = 0f;

    private float segmentAngle;
    private bool isSpinning;
    private Tween spinTween;
    private int currentTargetIndex = -1;

    internal bool IsSpinning => isSpinning;
    internal List<WheelSegmentData> SegmentDataList => segments;

    private void Awake()
    {
        Initialize(segments.Count);
    }

    internal void Initialize(int segmentCount)
    {
        if (segmentCount <= 0) return;
        segmentAngle = 360f / segmentCount;
    }

    #region Segment Configuration

    /// <summary>
    /// Applies BLB init data to the wheel's clockwise segment list.
    /// </summary>
    internal bool ApplyBlbSegments(IReadOnlyList<BlbWheelSegment> serverSegments)
    {
        int segmentCount = segments?.Count ?? 0;
        if (segmentCount == 0 || serverSegments?.Count != segmentCount)
        {
            Debug.LogWarning($"[WheelSpin] BLB init supplied {serverSegments?.Count ?? 0} segments for {segmentCount} wheel slots.", this);
            return false;
        }

        // Validate all slots before applying any values so the wheel stays intact on bad input.
        for (int i = 0; i < segmentCount; i++)
        {
            var serverSegment = serverSegments[i];
            if (serverSegment == null || string.IsNullOrWhiteSpace(serverSegment.label) || segments[i]?.valueText == null)
            {
                Debug.LogWarning($"[WheelSpin] BLB segment {i} requires a server label and a wheel text reference.", this);
                return false;
            }
        }

        // Keep repeated multipliers in their original slots.
        for (int i = 0; i < segmentCount; i++)
        {
            var localSegment = segments[i];
            var serverSegment = serverSegments[i];
            localSegment.type = WheelSegmentType.Multiplier;
            localSegment.assignedValue = serverSegment.multiplier;
            localSegment.blbLabel = serverSegment.label;
        }

        Initialize(segmentCount);
        RefreshSegmentTexts(updateLayout: false);
        return true;
    }

    // Legacy CNY init data includes explicit slice indices and free-game awards.
    public void OverrideSegmentsWithData(List<USpinSegment> serverSegments)
    {
        if (serverSegments == null || segments == null) return;

        foreach (var serverSeg in serverSegments)
        {
            if (serverSeg.sliceIndex >= 0 && serverSeg.sliceIndex < segments.Count)
            {
                var localSeg = segments[serverSeg.sliceIndex];
                localSeg.serverIndex = serverSeg.sliceIndex;
                localSeg.blbLabel = null;
                
                if (serverSeg.type == "MULTIPLIER")
                {
                    localSeg.type = WheelSegmentType.Multiplier;
                    localSeg.assignedValue = serverSeg.multiplier;
                }
                else if (serverSeg.type == "FREE_GAMES")
                {
                    localSeg.type = WheelSegmentType.FreeGames;
                    localSeg.assignedValue = serverSeg.freeGames;
                }
            }
        }

        // Re-align and re-format texts based on the new data
        SetupSegmentTexts();
    }

    [ContextMenu("Setup Segment Texts")]
    public void SetupSegmentTexts()
    {
        RefreshSegmentTexts(updateLayout: true);
    }

    private void RefreshSegmentTexts(bool updateLayout)
    {
        if (segments == null || segments.Count == 0) return;
        
        float angleStep = 360f / segments.Count;
        
        for (int i = 0; i < segments.Count; i++)
        {
            var segment = segments[i];
            if (segment.valueText == null) continue;
            
            if (segment.blbLabel != null || (blbWedgeLabelSprites != null && segment.type == WheelSegmentType.Multiplier))
            {
                // Use the authored value for the scene preview until the backend supplies the label.
                string label = segment.blbLabel ?? segment.assignedValue.ToString(CultureInfo.InvariantCulture) + "X";
                SetBlbWedgeLabel(segment.valueText, label);
            }
            else if (segment.type == WheelSegmentType.Multiplier)
            {
                string valStr = "";
                if (segment.assignedValue > 0)
                {
                    valStr = segment.assignedValue.ToString() + "X";
                }
                else
                {
                    string currentText = segment.valueText.text != null ? segment.valueText.text.Replace("\n", "").Replace("X", "").Trim() : "";
                    if (string.IsNullOrEmpty(currentText) || currentText.Contains("Free") || currentText.Contains("<")) currentText = "20";
                    valStr = currentText + "X";
                }
                
                char[] chars = valStr.ToCharArray();
                segment.valueText.text = string.Join("\n", chars);
            }
            else if (segment.type == WheelSegmentType.FreeGames)
            {
                segment.valueText.text = "<size= 30>Free</size>\nG\nA\nM\nE\nS";
            }
            
            // BLB init updates the label values while keeping the scene's wedge alignment.
            if (!updateLayout) continue;

            // Position & Rotation
            float angle = startOffsetAngle - (i * angleStep) - alignmentOffset;
            float rad = angle * Mathf.Deg2Rad;
            
            Vector3 localDir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0);
            segment.valueText.rectTransform.localPosition = localDir * textRadius;
            
            float zRot = angle - 90f;
            if (!faceOutward) zRot += 180f; // Face inward
            
            segment.valueText.rectTransform.localRotation = Quaternion.Euler(0, 0, zRot);
        }
    }

    internal BlbWheelWedgeColor GetBlbWedgeColor(int stopIndex)
    {
        if (stopIndex < 0 || stopIndex >= segments.Count) return BlbWheelWedgeColor.Unassigned;
        return segments[stopIndex]?.blbWedgeColor ?? BlbWheelWedgeColor.Unassigned;
    }

    internal void SetBlbWedgeLabel(TMP_Text target, string label)
    {
        if (blbWedgeLabelSprites != null)
        {
            target.spriteAsset = blbWedgeLabelSprites;
            target.richText = true;
        }
        target.text = FormatBlbWedgeLabel(label);
    }

    private string FormatBlbWedgeLabel(string label)
    {
        if (blbWedgeLabelSprites == null) return string.Join("\n", label.ToCharArray());

        var lines = new string[label.Length];
        for (int i = 0; i < label.Length; i++)
        {
            char character = label[i];
            int spriteIndex;
            if (character >= '0' && character <= '9') spriteIndex = character - '0';
            else if (character == 'x' || character == 'X') spriteIndex = 10;
            else return string.Join("\n", label.ToCharArray());

            lines[i] = $"<sprite={spriteIndex}>";
        }
        return string.Join("\n", lines);
    }

    #endregion

    internal void SpinToIndex(int targetIndex, Action onComplete = null)
    {
        if (isSpinning) return;
        isSpinning = true;
        currentTargetIndex = targetIndex;
        if (!useBlbGameplaySounds) AudioManager.Instance?.PlayWheelStart();

        // 1. Calculate the angle for the target segment relative to the wheel's local zero
        float targetSegmentAngle = (targetIndex * segmentAngle) + alignmentOffset;
        float wheelLocalAngle = startOffsetAngle - targetSegmentAngle;
        
        // 2. Get the direction from the wheel center to the arrow
        // (arrow - wheel) gives the vector pointing toward the winning spot on the wheel's edge
        Transform parent = wheelRect.parent;
        Vector3 worldWinningDir = (arrowRect.position - wheelRect.position).normalized;
        Vector3 localWinningDir = parent != null ? parent.InverseTransformDirection(worldWinningDir) : worldWinningDir;
        
        if (localWinningDir.sqrMagnitude < 0.1f) localWinningDir = Vector3.right;
        
        float arrowAngle = Mathf.Atan2(localWinningDir.y, localWinningDir.x) * Mathf.Rad2Deg;
        
        // 3. The target local rotation for the wheel
        float finalTargetLocalRotation = arrowAngle - wheelLocalAngle;

        // 5. Calculate total rotation for Tweening
        float currentLocalRotation = wheelRect.localEulerAngles.z;
        
        // Find the absolute target rotation that is clockwise from current
        float targetAbs = finalTargetLocalRotation;
        while (targetAbs > currentLocalRotation) targetAbs -= 360f;
        
        // Add extra spins
        float totalRotation = targetAbs - (extraSpins * 360f);

        Debug.Log($"[WheelSpin] Target Index: {targetIndex}, Arrow Angle: {arrowAngle:F1}, Target Local Z: {finalTargetLocalRotation:F1}, Total Rotation: {totalRotation:F1}");

        spinTween = wheelRect.DORotate(
            new Vector3(0, 0, totalRotation),
            spinDuration,
            RotateMode.FastBeyond360
        ).SetEase(spinEase);

        if (useBlbGameplaySounds)
        {
            AudioManager.Instance?.PlayBlbWheelRolling();
        }
        else
        {
            // CNY ticks as each segment passes the pointer.
            float lastAngle = wheelRect.localEulerAngles.z;
            float accumulatedAngleChange = 0f;
            float anglePerSegment = segments != null && segments.Count > 0 ? 360f / segments.Count : 20f;
            spinTween.OnUpdate(() =>
            {
                float currentAngle = wheelRect.localEulerAngles.z;
                accumulatedAngleChange += Mathf.Abs(Mathf.DeltaAngle(lastAngle, currentAngle));
                if (accumulatedAngleChange >= anglePerSegment)
                {
                    accumulatedAngleChange %= anglePerSegment;
                    AudioManager.Instance?.PlayWheelSegmentTick();
                }
                lastAngle = currentAngle;
            });
        }

        spinTween.OnComplete(() =>
        {
            // Snap to the awarded slice before playing the landing cue and revealing the prize.
            wheelRect.localRotation = Quaternion.Euler(0, 0, finalTargetLocalRotation);
            spinTween = null;
            isSpinning = false;

            if (useBlbGameplaySounds)
            {
                AudioManager.Instance?.StopBlbWheelRolling();
                AudioManager.Instance?.PlayBlbWheelStop();
            }

            onComplete?.Invoke();
        });
    }

    private void OnDisable()
    {
        if (!isSpinning) return;

        spinTween?.Kill();
        spinTween = null;
        isSpinning = false;
        if (useBlbGameplaySounds) AudioManager.Instance?.StopBlbWheelRolling();
    }



    private void OnDrawGizmos()
    {
        DrawWheelGizmos(false);
    }

    private void OnDrawGizmosSelected()
    {
        DrawWheelGizmos(true);
    }

    private void DrawWheelGizmos(bool selected)
    {
        if (wheelRect == null) return;
        
        int count = (segments != null && segments.Count > 0) ? segments.Count : 18; // Default to 18 if list is empty
        float angleStep = 360f / count;
        Vector3 center = wheelRect.position;
        
        // Calculate radius based on RectTransform size and scale
        float radius = (wheelRect.rect.width > 0) ? (wheelRect.rect.width * 0.5f * wheelRect.lossyScale.x) : 100f;

        Gizmos.color = selected ? Color.white : new Color(1, 1, 1, 0.2f);
        Gizmos.DrawWireSphere(center, radius * 0.05f);

        for (int i = 0; i < count; i++)
        {
            float angle = startOffsetAngle - (i * angleStep) - alignmentOffset;
            float rad = angle * Mathf.Deg2Rad;
            // Local direction
            Vector3 localDir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0);
            // World direction
            Vector3 worldDir = wheelRect.rotation * localDir;
            
            if (selected)
            {
                if (currentTargetIndex != -1 && i == currentTargetIndex)
                    Gizmos.color = Color.magenta; // Winning segment
                else
                    Gizmos.color = (i == 0) ? Color.green : Color.red;

                Gizmos.DrawLine(center, center + worldDir * radius);
#if UNITY_EDITOR
                UnityEditor.Handles.Label(center + worldDir * radius * 1.05f, i.ToString());
#endif
            }
            else
            {
                Gizmos.color = new Color(1, 1, 1, 0.1f);
                Gizmos.DrawLine(center, center + worldDir * radius * 0.5f);
            }
        }

        if (arrowRect != null)
        {
            Gizmos.color = selected ? Color.yellow : new Color(1, 0.92f, 0.016f, 0.3f);
            Vector3 arrowPos = arrowRect.position;
            // Direction from wheel center to arrow (World Space for Gizmos)
            Vector3 worldWinningDir = (arrowPos - wheelRect.position).normalized;
            Vector3 endPos = wheelRect.position + worldWinningDir * radius;
            
            // Draw line from center to arrow position on edge
            Gizmos.DrawLine(wheelRect.position, endPos);
            
            if (selected)
            {
                // Draw arrow head
                float headSize = radius * 0.05f;
                Vector3 right = Vector3.Cross(worldWinningDir, Vector3.forward).normalized;
                Vector3 headLeft = endPos - worldWinningDir * headSize + right * headSize * 0.5f;
                Vector3 headRight = endPos - worldWinningDir * headSize - right * headSize * 0.5f;
                
                Gizmos.DrawLine(endPos, headLeft);
                Gizmos.DrawLine(endPos, headRight);
                Gizmos.DrawLine(headLeft, headRight);
            }
        }
    }
}
