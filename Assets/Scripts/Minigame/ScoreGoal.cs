// ============================================================================
//  ScoreGoal
//  ---------
//  A single win-condition "objective" for the AZX minigame. The goal list is
//  authored in a ScriptableObject (AZXGoalConfig) and each goal represents:
//
//      "successfully make a selection whose sum == itemValue,
//       needAmount separate times."
//
//  The player must satisfy EVERY goal in the list; when the last one drops to
//  0 remaining, the round ends as a victory.
// ============================================================================

using UnityEngine;

/// <summary>
/// One collectible goal. A selection matches this goal when its sum equals
/// <see cref="itemValue"/>; each match consumes one of the <see cref="needAmount"/>.
/// </summary>
[System.Serializable]
public class ScoreGoal
{
    [Tooltip("Display name shown in the goal HUD (e.g. 'Pupuk').")]
    public string itemName = "Target";

    [Tooltip("The sum a selection must reach to count toward this goal (e.g. 20).")]
    public int itemValue = 10;

    [Tooltip("How many times this value must be made to complete the goal (e.g. 5).")]
    public int needAmount = 10;

    [Tooltip("Points awarded per cleared tile when this goal is matched. Leave 0 (or unset) to use the ScoreController's basePointsPerTile, which defaults to 100.")]
    public int pointsPerTile = 0;

    [Tooltip("Optional icon shown next to the goal in the HUD. Leave empty for text-only.")]
    public Sprite itemSprite;
}