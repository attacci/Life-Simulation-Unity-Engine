using System.Collections.Generic;
using System;
using UnityEngine;

[Serializable]
public struct PersonalityNeedWeight
{
    public NeedType Need;
    [Min(0f)] public float Weight;
}

public class UtilityBrain : MonoBehaviour
{
    [Header("Timing & Candidate Cap")]
    [Tooltip("Minimum seconds between routine evaluations for this NPC.")]
    [Min(0.1f)]
    [SerializeField] private float _thinkInterval = 0.75f;

    [Tooltip("Max number of non-priority candidate offers scored per evaluation.")]
    [Min(1)]
    [SerializeField] private int _maxStandardCandidates = 10;

    [Header("Scoring & Stickiness")]
    [Tooltip("Small bonus so the NPC doesn't drop a good current action for a barely-better one.")]
    [SerializeField] private float _currentActionStickiness = 0.15f;

    [Tooltip("How strongly distance reduces an offer's utility score.")]
    [SerializeField] private float _distancePenaltyPerMeter = 0.02f;

    [Tooltip("Offers scoring below this threshold are ignored so NPCs don't obsessively top up near-full needs.")]
    [SerializeField] private float _minimumUtilityThreshold = 4.0f;

    [SerializeField]
    private PersonalityNeedWeight[] _needWeights =
    {
        new PersonalityNeedWeight { Need = NeedType.Hunger, Weight = 1.0f},
        new PersonalityNeedWeight { Need = NeedType.Thirst, Weight = 1.1f},
        new PersonalityNeedWeight { Need = NeedType.Energy, Weight = 1.0f},
        new PersonalityNeedWeight { Need = NeedType.Social, Weight = 1.0f},
        new PersonalityNeedWeight { Need = NeedType.Fun, Weight = 1.0f}
    };

    private IAiActor _actor;
    private SmartInteractionRunner _runner;

    int cycle;

    // Reusable buffers to avoid per-tick GC allocations
    private readonly List<ResolvedOffer> _rawOffers = new List<ResolvedOffer>(32);
    private readonly List<ResolvedOffer> _cappedStandardOffers = new List<ResolvedOffer>(16);
    private readonly Dictionary<SmartInteraction, float> _cooldownEndTimes = new Dictionary<SmartInteraction, float>();

    private float _nextThinkTime;

    private List<ResolvedOffer> OfferHistory = new List<ResolvedOffer>();

    private void Awake()
    {
        _actor = GetComponent<IAiActor>();
        _runner = GetComponent<SmartInteractionRunner>();
    }

    private void Start()
    {
        UtilityBrainScheduler.Instance?.Register(this);
    }

    private void OnDisable()
    {
        UtilityBrainScheduler.Instance?.Unregister(this);
    }

    public bool IsReadyToThink()
    {
        return Time.time >= _nextThinkTime;
    }

    /// Can be called by the scheduler or externally (e.g., on an urgent world alert)
    /// to force an immediate decision
    /// 

    public void EvaluateAndAct(bool forceImmediate = false)
    {
        if (!forceImmediate && Time.time < _nextThinkTime)
            return;

        _nextThinkTime = Time.time + _thinkInterval;

        if (_actor == null || _runner == null || _actor.Transform == null)
            return;

        _rawOffers.Clear();
        _cappedStandardOffers.Clear();

        // 1. Always collect all valid Priority Broadcast offers first (no top-10 cap)
        var priorityList = SmartObjectRegistry.PriorityObjects;
        for (int i = 0; i < priorityList.Count; i++)
        {
            priorityList[i].GetValidOffersFor(_actor, _rawOffers);
        }

        // Partition priority offers vs. standard offers
        int priorityCount = 0;
        for (int i = 0; i < _rawOffers.Count; i++)
        {
            if (_rawOffers[i].IsPriority)
                priorityCount++;
        }



        // 2. Collect standard offers and cap to top ~10 closest offers before heavy scoring
        var standardOfferBuffer = new List<ResolvedOffer>(32);
        var standardList = SmartObjectRegistry.StandardObjects;
        for (int i = 0; i < standardList.Count; i++)
        {
            standardList[i].GetValidOffersFor(_actor, standardOfferBuffer);
        }

        CapStandardCandidates(standardOfferBuffer, _maxStandardCandidates, _cappedStandardOffers);

        // Merge priority offers + capped standard offers into _rawOffers for unified scoring
        List<ResolvedOffer> finalCandidates = new List<ResolvedOffer>(priorityCount + _cappedStandardOffers.Count);
        for (int i = 0; i < _rawOffers.Count; i++)
        {
            if (_rawOffers[i].IsPriority)
                finalCandidates.Add(_rawOffers[i]);
        }
        for(int i = 0; i < _cappedStandardOffers.Count; i++)
        {
            finalCandidates.Add(_cappedStandardOffers[i]);
        }

        Debug.Log($"[{name}] RawPriority={priorityCount} | RawStandard={_cappedStandardOffers.Count} | AfterCap={_cappedStandardOffers.Count} | Final={finalCandidates.Count}");

        // 3. Score candidates and attempt slot reservation on the highest-scoring valid choice
        TryCommitToBestOffer(finalCandidates);
    }

    private void CapStandardCandidates(List<ResolvedOffer> candidates, int cap, List<ResolvedOffer> output)
    {
        // Filter out interactions currently on cooldown
        float now = Time.time;
        List<ResolvedOffer> eligible = new List<ResolvedOffer>(candidates.Count);
        for (int i = 0; i < candidates.Count; i++)
        {
            var offer = candidates[i];

            bool isCurrentAction = _runner != null && _runner.IsBusy &&
                _runner.CurrentTarget == offer.Target &&
                _runner.CurrentInteraction == offer.Interaction;

            if (!isCurrentAction && _cooldownEndTimes.TryGetValue(offer.Interaction, out float readyTime) && now < readyTime)
                continue;

            eligible.Add(offer);
        }

        // Sort nearest first so distant low-value props don't crowd out nearby options
        Vector3 origin = _actor.Transform.position;
        eligible.Sort((a, b) =>
        {
            float distA = (a.Slot.WorldPosition - origin).sqrMagnitude;
            float distB = (b.Slot.WorldPosition - origin).sqrMagnitude;
            return distA.CompareTo(distB);
        });

        int take = Mathf.Min(cap, eligible.Count);
        for (int i = 0; i < take; i++)
        {
            output.Add(eligible[i]);
        }
    }

    private void TryCommitToBestOffer(List<ResolvedOffer> candidates)
    {
        cycle += 1;
        // Sort descending by utility score so we can fall back cleanly if a slot was just taken
        candidates.Sort((a, b) => ScoreOffer(b).CompareTo(ScoreOffer(a)));

        //Debug.Log($"[{name}] Active={(_runner.IsBusy ? _runner.CurrentInteraction.ActionName : "None")} | #1={candidates[0].Interaction.ActionName} ({ScoreOffer(candidates[0]):F1}) | #2={(candidates.Count > 1 ? $"{candidates[1].Interaction.ActionName} ({ScoreOffer(candidates[1]):F1})" : "None")}");

        if (candidates.Count > 0)
        {
            foreach (ResolvedOffer offer in candidates)
            {
                Debug.Log($"Cycle {cycle} | {offer.Interaction.ActionName} ({ScoreOffer(offer):F1})");
            }
        } else
        {
            Debug.Log($"Cycle {cycle} didn't present any candidates.");
        }

        for (int i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];

            // Ignore trivial need top-ups unless it's a priority broadcast
            if (!candidate.IsPriority && ScoreOffer(candidate) < _minimumUtilityThreshold)
                break; // Since candidates are sorted descending, everything after this is also below threshold

            // If already running this exact interaction on this target/slot, keep going
            if(_runner.IsBusy && _runner.CurrentTarget == candidate.Target && _runner.CurrentInteraction == candidate.Interaction)
            {
                return;
            }

            if (candidate.Slot.TryReserve(_actor))
            {
                if (candidate.Interaction.Cooldown > 0f)
                {
                    _cooldownEndTimes[candidate.Interaction] = Time.time + candidate.Interaction.Cooldown;
                }

                _runner.Execute(candidate.Target, candidate.Interaction, candidate.Slot);
                OfferHistory.Add(candidate);
                return;
            }
        }

        ;
    }

    private float ScoreOffer(ResolvedOffer offer)
    {
        float score = 0f;
        float contribution = 0f;

        score += offer.Interaction.BaseUtility;

        // Priority broadcasts get a strong baseline boost so emergencies trump routine needs
        if (offer.IsPriority)
            score += 100f;


        // Need urgency contribution: lower need value (e.g., 15/100) => higher urgency (0..1)
        var effects = offer.Interaction.NeedEffects;
        if (effects != null)
        {
            for (int i = 0; i < effects.Length; i++)
            {
                float currentNeed = Mathf.Clamp(_actor.GetNeedValue(effects[i].Need), 0f, 100f);
                float deficitRatio = 1f - (currentNeed / 100f);
                float weight = GetNeedWeight(effects[i].Need);
                contribution = effects[i].TotalChange * deficitRatio * weight;
                score += effects[i].TotalChange * deficitRatio * weight;
            }
        }

        // Distance penalty
        float distance = Vector3.Distance(_actor.Transform.position, offer.Slot.WorldPosition);
        score -= distance * _distancePenaltyPerMeter;

        // Stickiness bonus if this matches the currently active interacton
        if (_runner.IsBusy && _runner.CurrentInteraction == offer.Interaction)
            score += offer.Interaction.activeCommitmentBonus;

        //Debug.Log($"{offer.Interaction.ActionName} got a score of {score}\nNeed urgency contribution: {contribution}\nDistance penalty: {distance}\nStickiness bonus: {_currentActionStickiness}");

        return score;
    }

    private float GetNeedWeight(NeedType need)
    {
        for(int i = 0; i < _needWeights.Length; i++)
        {
            if (_needWeights[i].Need == need)
                return _needWeights[i].Weight;
        }

        return 1f;
    }
}
