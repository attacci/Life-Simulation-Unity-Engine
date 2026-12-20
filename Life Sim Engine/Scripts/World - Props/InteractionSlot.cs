using System;
using UnityEngine;

[Serializable]
public class InteractionSlot
{
    [Tooltip("Readable label for debugging and Inspector organization (e.g., Left Seat, Spout A).")]
    public string SlotName = "Slot";

    [Tooltip("World anchor defining where the actor stands/sits and which way they face.")]
    public Transform Anchor;

    [Tooltip("If true, unlimited actors can use this slot at once (ideal for crowds or witnessing events).")]
    public bool AllowMultipleObservers;

    [Tooltip("Optional animation clip override when this slot differs from the interaction's default clip.")]
    public AnimationClip SlotClipOverride;

    public IAiActor ReservedBy { get; private set; }

    public bool IsOccupied => !AllowMultipleObservers && ReservedBy != null;

    public bool IsAvailable => AllowMultipleObservers || ReservedBy == null;

    public Vector3 WorldPosition => Anchor != null ? Anchor.position : Vector3.zero;

    public Quaternion WorldRotation => Anchor != null ? Anchor.rotation : Quaternion.identity;

    /// <summary>
    /// Attempts to claim this slot for an actor.
    /// Returns true if already reserved by that same actor or if shared observers are enabled.
    /// </summary>
    
    public bool TryReserve(IAiActor actor)
    {
        if (actor == null) return false;
        if (AllowMultipleObservers) return true;
        if (ReservedBy == actor) return true;

        if (ReservedBy == null)
        {
            ReservedBy = actor;
            return true;
        }

        return ReservedBy == actor;
    }

    ///<summary>
    ///Releases the reservation. If an actor is passed, only that actor (or a force release with null) can clear it.
    ///</summary>
    
    public void Release(IAiActor actor = null)
    {
        if (AllowMultipleObservers) return;

        if(actor == null || ReservedBy == actor)
        {
            ReservedBy = null;
        }
    }

    public bool IsAvailableFor(IAiActor actor)
    {
        return ReservedBy == null || ReservedBy == actor;
    }
}
