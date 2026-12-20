using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class InteractionOffer
{
    public SmartInteraction Interaction;
    public bool Enabled = true;

    [Tooltip("Optional: Restrict this interaction to specific slot indices. Leave empty to allow any open slot.")]
    public List<int> AllowedSlotIndices = new List<int>();
}

public readonly struct ResolvedOffer
{
    public readonly SmartObject Target;
    public readonly SmartInteraction Interaction;
    public readonly InteractionSlot Slot;
    public readonly bool IsPriority;

    public ResolvedOffer(SmartObject target, SmartInteraction interaction, InteractionSlot slot, bool isPriority)
    {
        Target = target;
        Interaction = interaction;
        Slot = slot;
        IsPriority = isPriority;
    }
}

public class SmartObject : MonoBehaviour
{
    [Header("Classification & Perception")]
    [Tooltip("Priority offers (e.g., alarms, accident, etc.) bypass the normal top-10 candidate cap.")]
    [SerializeField] private bool _isPriorityBroadcast;

    [Tooltip("Maximum distance at which actors can perceive this object's offers.")]
    [Min(0.5f)]
    [SerializeField] private float _advertiseRadius = 15f;

    [Header("Offers & Physical Slots")]
    [SerializeField] private List<InteractionOffer> _offers = new List<InteractionOffer>();
    [SerializeField] private List<InteractionSlot> _slots = new List<InteractionSlot>();

    // Optional provider for living actors (NPCs/Player) to advertise relationship-based social offers
    private Func<IAiActor, IEnumerable<SmartInteraction>> _dynamicOfferProvider;

    public bool IsPriorityBroadcast
    {
        get => _isPriorityBroadcast;
        set
        {
            if (_isPriorityBroadcast == value) return;
            _isPriorityBroadcast = value;
            if (isActiveAndEnabled)
            {
                SmartObjectRegistry.Unregister(this);
                SmartObjectRegistry.Register(this);
            }
        }
    }

    public float AdvertiseRadius => _advertiseRadius;
    public IReadOnlyList<InteractionSlot> Slots => _slots;

    private void OnEnable()
    {
        SmartObjectRegistry.Register(this);
    }

    private void OnDisable()
    {
        ForceReleaseAllSlots();
        SmartObjectRegistry.Unregister(this);
    }

    public void SetDynamicOfferProvider(Func<IAiActor, IEnumerable<SmartInteraction>> provider)
    {
        _dynamicOfferProvider = provider;
    }

    public void SetOfferEnabled(SmartInteraction interaction, bool isEnabled)
    {
        for (int i = 0; i < _offers.Count; i++)
        {
            if (_offers[i].Interaction == interaction)
            {
                _offers[i].Enabled = isEnabled;
                return;
            }
        }
    }

    /// <summary>
    /// Appends all valid (Interaction, Slot) pairs for the evaluating actor into a caller-owned buffer.
    /// Zero GC allocations on the static offer path.
    /// </summary>
    
    public void GetValidOffersFor(IAiActor actor, List<ResolvedOffer> results)
    {
        if (actor == null || actor.Transform == null || !isActiveAndEnabled) return;
        if (_slots.Count == 0) return;

        float sqrRadius = _advertiseRadius * _advertiseRadius;
        if ((actor.Transform.position -transform.position).sqrMagnitude > sqrRadius)
                return;

        // 1. Evaluate static Inspector-configured offers
        for (int i = 0; i < _offers.Count; i++)
        {
            var offer = _offers[i];
            if (!offer.Enabled || offer.Interaction == null) continue;

            var allowed = (offer.AllowedSlotIndices != null && offer.AllowedSlotIndices.Count > 0) ? offer.AllowedSlotIndices : null;

            if (TryFindBestSlot(actor, offer.Interaction, allowed, out var slot))
            {
                results.Add(new ResolvedOffer(this, offer.Interaction, slot, _isPriorityBroadcast));
            }
        }

        if (_dynamicOfferProvider != null)
        {
            var dynamicInteractions = _dynamicOfferProvider(actor);
            if (dynamicInteractions == null) return;

            foreach(var interaction in dynamicInteractions)
            {
                if (interaction == null) continue;

                if (TryFindBestSlot(actor, interaction, null, out var slot))
                {
                    results.Add(new ResolvedOffer(this, interaction, slot, _isPriorityBroadcast));
                }
            }
        }
    }

    private bool TryFindBestSlot(IAiActor actor, SmartInteraction interaction, List<int> allowedIndices, out InteractionSlot bestSlot)
    {
        bestSlot = null;
        float bestSqrDist = float.MaxValue;
        Vector3 actorPos = actor.Transform.position;

        int count = allowedIndices != null ? allowedIndices.Count : _slots.Count;
        for (int i = 0; i < count; i++)
        {
            int slotIndex = allowedIndices != null ? allowedIndices[i] : i;
            if (slotIndex < 0 || slotIndex >= _slots.Count) continue;

            var slot = _slots[slotIndex];
            if (slot == null || slot.Anchor == null || !slot.IsAvailableFor(actor)) continue;


            if (interaction.CustomBehavior != null && !interaction.CustomBehavior.CanExecute(actor, this, slot))
            {
                continue;
            }

            float sqrDist = (slot.WorldPosition - actorPos).sqrMagnitude;
            if(sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                bestSlot = slot;
            }
        }

        return bestSlot != null;
    }

    public void ForceReleaseAllSlots()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i]?.Release();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = _isPriorityBroadcast ? new Color(1f, 0.25f, 0.25f, 0.25f) : new Color(0.2f, 0.8f, 1f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, _advertiseRadius);

        if (_slots == null) return;
        for (int i = 0; i < _slots.Count; i++)
        {
            var slot = _slots[i];
            if (slot == null || slot.Anchor == null) continue;

            Gizmos.color = slot.IsAvailable ? Color.green : Color.red;
            Gizmos.DrawSphere(slot.Anchor.position, 0.18f);
            Gizmos.DrawRay(slot.Anchor.position, slot.Anchor.forward * 0.6f);
        }
    }
}
