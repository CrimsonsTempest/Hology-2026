// ============================================================================
//  AZXGoalConfig
//  -------------
//  ScriptableObject holding the ordered list of goals the player must satisfy
//  to win the AZX minigame.
//
//  Create one via Assets > Create > AZX > Goal Config. Assign it to the
//  ScoreController's "goalConfig" field. When no asset is assigned (or the list
//  is empty) ScoreController falls back to the classic "10 amounts of 10" goal.
// ============================================================================

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The goal list definition for the AZX minigame. See <see cref="ScoreGoal"/>.
/// </summary>
[CreateAssetMenu(menuName = "AZX/Goal Config", fileName = "AZXGoalConfig")]
public class AZXGoalConfig : ScriptableObject
{
    [Tooltip(
        "Ordered objectives. A selection matches a goal when its sum equals " +
        "the goal's itemValue; after needAmount such selections the goal is done. " +
        "The round is won once every goal is done. " +
        "Leave empty to fall back to a single '10 amounts of 10' goal.")]

    public List<ScoreGoal> goals = new List<ScoreGoal>();

    [SerializeField] public DayPlantStats dayPlantStats;

    /// <summary>True when there is nothing to do because the list is empty.</summary>
    public bool IsEmpty => goals == null || goals.Count == 0;



}

[System.Serializable]
public struct DayPlantStats
{
    public float ph;
    public float moist;
    public float light;
}