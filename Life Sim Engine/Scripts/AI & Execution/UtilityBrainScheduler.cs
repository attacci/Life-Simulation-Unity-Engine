using UnityEngine;
using System.Collections.Generic;

public class UtilityBrainScheduler : MonoBehaviour
{
    public static UtilityBrainScheduler Instance { get; private set; }

    [Tooltip("Maximum number of NPC brains evaluated per frame.")]
    [Min(1)]
    [SerializeField] private int _brainsPerFrame = 6;

    private readonly List<UtilityBrain> _brains = new List<UtilityBrain>(128);
    private int _cursor;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void Register(UtilityBrain brain)
    {
        if (brain != null && !_brains.Contains(brain))
            _brains.Add(brain);
    }

    public void Unregister(UtilityBrain brain)
    {
        int index = _brains.IndexOf(brain);
        if (index < 0) return;

        _brains.RemoveAt(index);
        if(_brains.Count == 0)
        {
            _cursor = 0;
        }
        else if (index < _cursor)
        {
            _cursor--;
        }
    }

    private void Update()
    {
        int count = _brains.Count;
        if (count == 0) return;

        int budget = Mathf.Min(_brainsPerFrame, count);
        int evaluated = 0;
        int safetySteps = 0;

        while (evaluated < budget && safetySteps < count)
        {
            if (_cursor >= count)
                _cursor = 0;

            var brain = _brains[_cursor];
            _cursor++;
            safetySteps++;

            if (brain != null && brain.isActiveAndEnabled && brain.IsReadyToThink())
            {
                brain.EvaluateAndAct();
                evaluated++;
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
