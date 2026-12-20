using UnityEngine;

public interface IAiActor
{
    string ActorId { get; }
    Transform Transform { get; }
    NpcAnimationManager AnimationManager { get; }

    void ModifyNeed(NeedType need, float amount);
    float GetNeedValue(NeedType need);
    bool MoveTo(Vector3 destination);
    void StopMovement();
    bool HasReachedDestination(Vector3 destination, float tolerance = 0.25f);



}
