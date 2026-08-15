// ============================================================================
//  ScoreGoal
//  ---------
//  A single win-condition "objective" for the AZX minigame. The goal list is
//  authored in a ScriptableObject (AZXGoalConfig) and each goal represents:
//
//      "successfully make a selection whose sum == itemValue,
//       needAmount separate times."
//
//  The player must satisfy EVERY goal in the list; the round ends as a victory
//  once every goal's full count has been reached.
// ============================================================================

using UnityEngine;

/// <summary>
/// One collectible goal. A selection matches this goal when its sum equals
/// <see cref="itemValue"/>; each match counts toward the goal's total
/// (<see cref="PercentageNeedAmount"/>).
/// </summary>
[System.Serializable]
public class ScoreGoal
{
    [Tooltip("Display name shown in the goal HUD (e.g. 'Pupuk').")]
    public string itemName = "Target";

    [Tooltip("The sum a selection must reach to count toward this goal (e.g. 20).")]
    public int itemValue = 10;

    [Tooltip("Total number of matches required to complete the goal, shown as the 'out of' total in the goal HUD (e.g. 10).")]
    public int PercentageNeedAmount = 10;
    public int RegisterValue=2;

    [Tooltip("Points awarded per cleared tile when this goal is matched. Leave 0 (or unset) to use the ScoreController's basePointsPerTile, which defaults to 100.")]
    public int pointsPerTile = 0;

    [Tooltip("Optional icon shown next to the goal in the HUD. Leave empty for text-only.")]
    public Sprite itemSprite;

    /// <summary>
    /// Total number of matches required to complete this goal. Alias for
    /// <see cref="PercentageNeedAmount"/>, kept so the goal logic reads naturally.
    /// </summary>
    public int TotalAmount => PercentageNeedAmount;
}