using UnityEngine;
using System.Collections.Generic;

public class SmartObjectRegistry : MonoBehaviour
{
    private static readonly List<SmartObject> _standardObjects = new List<SmartObject>(128);
    private static readonly List<SmartObject> _priorityObjects = new List<SmartObject>(16);

    public static IReadOnlyList<SmartObject> StandardObjects => _standardObjects;
    public static IReadOnlyList<SmartObject> PriorityObjects => _priorityObjects;

    public static void Register(SmartObject smartObject)
    {
        if (smartObject == null) return;

        var targetList = smartObject.IsPriorityBroadcast ? _priorityObjects : _standardObjects;
        if (!targetList.Contains(smartObject))
        {
            targetList.Add(smartObject);
        }
    }

    public static void Unregister(SmartObject smartObject)
    {
        if (smartObject == null) return;

        _priorityObjects.Remove(smartObject);
        _standardObjects.Remove(smartObject);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _standardObjects.Clear();
        _priorityObjects.Clear();
    }
}
