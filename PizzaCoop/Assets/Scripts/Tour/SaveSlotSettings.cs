using UnityEngine;

/// <summary>
/// The save slots (story 037): how many the slot picker offers. Each slot is its own file, <c>progress-N.json</c>
/// (<see cref="SavedProgress"/>). Assets/Data/SaveSlots.asset, set on the SlotPicker prefab.
/// </summary>
[CreateAssetMenu(fileName = "SaveSlots", menuName = "PizzaRush/Tour/Save Slots")]
public class SaveSlotSettings : ScriptableObject
{
    [Tooltip("How many save slots the slot picker shows, one card each. Lowering it hides the last slots' files, it never deletes them.")]
    [SerializeField, Range(1, 9)] private int slotCount = 3;

    /// <summary>How many save slots the slot picker shows.</summary>
    public int SlotCount => slotCount;
}
