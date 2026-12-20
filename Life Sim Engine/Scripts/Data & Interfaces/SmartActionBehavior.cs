using UnityEngine;

public abstract class SmartActionBehavior : ScriptableObject
{
    /// <summary>
    /// Checked during candidate filtering before an NPC commits to this offer.
    /// Return false if preconditions fail (e.g., broken object, blocked line of sight).
    /// </summary>
    
    public virtual bool CanExecute(IAiActor actor, SmartObject target, InteractionSlot slot)
    {
        return true;
    }

    ///<summary>
    /// Runs once right after the actor arrives/aligns and the interaction begins.
    /// Ideal for spawning props, starting particle effects, or locking extra states.
    ///</summary>
    
    public virtual void OnEnter(IAiActor actor, SmartObject target, InteractionSlot slot)
    {

    }

    /// <summary>
    /// Runs every frame while the interaction is active.
    /// normalizedTime is clamped 0..1 across the interaction's duration.
    /// </summary>
    
    public virtual void OnTick(IAiActor actor, SmartObject target, InteractionSlot slot, float deltaTime, float normalizedTime)
    {

    }

    /// <summary>
    /// Guaranteed to run when the interaction ends-whether completed normally
    /// (completed = true) or interrupted/canceled (completed = false).
    /// Always clean up props, particles, and temporary state here.
    /// </summary>
    
    public virtual void OnExit(IAiActor actor, SmartObject target, InteractionSlot slot, bool completed)
    {

    }
}
