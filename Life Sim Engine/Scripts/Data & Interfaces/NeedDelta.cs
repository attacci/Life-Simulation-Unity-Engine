using System;
using UnityEngine;

[Serializable]
public struct NeedDelta
{
    [Tooltip("Which drive this interaction modifies.")]
    public NeedType Need;

    [Tooltip("Total change across the full interaction (positive restores, negative drains).")]
    public float TotalChange;
    
}
