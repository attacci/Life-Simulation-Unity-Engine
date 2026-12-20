using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class NeedState
{
    public NeedType Need;

    [Range(0f, 100f)]
    public float CurrentValue = 80f;

    [Tooltip("Points lost per second during normal simulation time.")]
    [Min(0f)]
    public float DecayPerSecond = 0.25f;

    [Tooltip("Optional curve mapping deficit (0 = full/100, 1 = empty/0) to urgency multiplier.")]
    public AnimationCurve UrgencyCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
}

public class NeedSystem : MonoBehaviour
{
    [SerializeField]
    private List<NeedState> _needs = new List<NeedState>
    {
        new NeedState { Need = NeedType.Hunger, CurrentValue = 80f, DecayPerSecond = 0.20f },
        new NeedState { Need = NeedType.Thirst, CurrentValue = 80f, DecayPerSecond = 0.30f },
        new NeedState { Need = NeedType.Energy, CurrentValue = 85f, DecayPerSecond = 0.15f },
        new NeedState { Need = NeedType.Social, CurrentValue = 75f, DecayPerSecond = 0.18f },
        new NeedState { Need = NeedType.Fun,    CurrentValue = 75f, DecayPerSecond = 0.22f }
    };

    public event Action<NeedType, float, float> OnNeedChanged; // (need, oldValue, newValue)
    public event Action<NeedType, float> OnNeedCritical;     // (need, currentValue)

    [SerializeField] private float _criticalThreshold = 20f;

    private readonly Dictionary<NeedType, NeedState> _lookup = new Dictionary<NeedType, NeedState>();

    private void Awake()
    {
        RebuildLookup();
    }

    private void RebuildLookup()
    {
        _lookup.Clear();
        for (int i = 0; i < _needs.Count; i++)
        {
            var entry = _needs[i];
            if (entry != null && !_lookup.ContainsKey(entry.Need))
                _lookup.Add(entry.Need, entry);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        for (int i = 0; i < _needs.Count; i++)
        {
            var state = _needs[i];
            if (state == null || state.DecayPerSecond <= 0f) continue;

            ModifyNeed(state.Need, -state.DecayPerSecond * dt);
        }

        
    }

    public float GetNeedValue(NeedType need)
    {
        if (_lookup.TryGetValue(need, out var state))
            return state.CurrentValue;

        return 50f;
    }

    /// <summary>
    /// Returns urgency in [0..1], where 0 means completely satisfied (100)
    /// and 1 means depleted (0), shaped by the need's response curve.
    /// </summary>
    public float GetUrgency(NeedType need)
    {
        if (!_lookup.TryGetValue(need, out var state))
            return 0f;

        float deficit = 1f - Mathf.Clamp01(state.CurrentValue / 100f);
        float curved = state.UrgencyCurve != null
            ? state.UrgencyCurve.Evaluate(deficit)
            : deficit;

        Debug.Log($"{need}'s urgency is {curved}");
        return Mathf.Clamp01(curved);
    }

    public void ModifyNeed(NeedType need, float delta)
    {
        if (!_lookup.TryGetValue(need, out var state))
            return;

        float oldValue = state.CurrentValue;
        float newValue = Mathf.Clamp(oldValue + delta, 0f, 100f);

        if (Mathf.Approximately(oldValue, newValue))
            return;

        state.CurrentValue = newValue;
        OnNeedChanged?.Invoke(need, oldValue, newValue);

        if (oldValue > _criticalThreshold && newValue <= _criticalThreshold)
        {
            OnNeedCritical?.Invoke(need, newValue);
        }
    }

    private void OnValidate()
    {
        for (int i = 0; i < _needs.Count; i++)
        {
            if (_needs[i] == null) continue;
            _needs[i].CurrentValue = Mathf.Clamp(_needs[i].CurrentValue, 0f, 100f);
            if (_needs[i].DecayPerSecond < 0f)
                _needs[i].DecayPerSecond = 0f;
        }
    }
}