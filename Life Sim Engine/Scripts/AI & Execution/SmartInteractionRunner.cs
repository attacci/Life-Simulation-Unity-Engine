using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public class SmartInteractionRunner : MonoBehaviour
{
    [Header("Arrival & Alignment")]
    [SerializeField] private float _arrivalTolerance = 0.25f;
    [SerializeField] private float _alignDuration = 0.15f;

    private IAiActor _actor;
    private Coroutine _activeRoutine;

    private SmartObject _currentTarget;
    private SmartInteraction _currentInteraction;
    private InteractionSlot _currentSlot;
    private int _animToken;
    private bool _hasEnteredInteraction;

    public bool IsBusy => _activeRoutine != null;
    public SmartObject CurrentTarget => _currentTarget;
    public SmartInteraction CurrentInteraction => _currentInteraction;

    private void Awake()
    {
        _actor = GetComponent<IAiActor>();
        if (_actor == null)
            Debug.LogError($"{name}: SmartInteractionRunner requires an IAiActor component on the same GameObject.", this);
    }
    
    /// Starts executing a validated, slot-reserved interaction.
    /// Cancels any active interaction cleanly before starting the new one.
    ///

    public void Execute(SmartObject target, SmartInteraction interaction, InteractionSlot slot)
    {
        if (_actor == null || target == null || interaction == null || slot == null)
            return;

        CancelCurrent();

        _currentTarget = target;
        _currentInteraction = interaction;
        _currentSlot = slot;
        _hasEnteredInteraction = false;

        _activeRoutine = StartCoroutine(RunRoutine());
    }

    /// Interrupts the current interaction (for example, when a priority event occurs)
    /// and runs full cleanup.
    /// 
    public void CancelCurrent()
    {
        if (_activeRoutine != null)
        {
            StopCoroutine(_activeRoutine);
            _activeRoutine = null;
        }

        FinishCleanup(completed: false);
    }

    private IEnumerator RunRoutine()
    {
        // Phase 1: Navigate to the slot anchor
        Vector3 destination = _currentSlot.WorldPosition;
        _actor.MoveTo(destination);

        while (!_actor.HasReachedDestination(destination, _arrivalTolerance))
        {
            // Abort safely if the target object disappeared mid-walk
            if (_currentTarget == null || !_currentTarget.isActiveAndEnabled)
            {
                _activeRoutine = null;
                FinishCleanup(completed: false);
                yield break;
            }

            // Refresh destination in case the SmartObject is another moving actor
            destination = _currentSlot.WorldPosition;
            _actor.MoveTo(destination);
            yield return null;
        }

        _actor.StopMovement();

        // Phase 2: Smoothly align position & rotation to the slot anchor if requested
        if (_currentInteraction.AlignToSlot && _currentSlot.Anchor != null)
        {
            yield return AlignToAnchorRoutine(_currentSlot.Anchor, _alignDuration);
        }

        // Re-check preconditions right before starting in case world state changed while walking
        if (_currentInteraction.CustomBehavior != null && !_currentInteraction.CustomBehavior.CanExecute(_actor, _currentTarget, _currentSlot))
        {
            _activeRoutine = null;
            FinishCleanup(completed: false);
            yield break;
        }

        // Phase 3: Enter interaction, start animation and invoke OnEnter
        _hasEnteredInteraction = true;

        AnimationClip clip = _currentSlot.SlotClipOverride != null ? _currentSlot.SlotClipOverride : _currentInteraction.Clip;

        if (_actor.AnimationManager != null && clip != null)
        {
            _animToken = _actor.AnimationManager.PlayInteractionClip(clip, _currentInteraction.Mask, _currentInteraction.BlendIn);
        }

        _currentInteraction.CustomBehavior?.OnEnter(_actor, _currentTarget, _currentSlot);

        // Phase 4: Tick duration, gradual needs and OnTick

        if (_currentInteraction.IsContinuous)
        {
            while (true)
            {
                if (_currentTarget == null || !_currentTarget.isActiveAndEnabled)
                {
                    _activeRoutine = null;
                    FinishCleanup(completed: false);
                    yield break;
                }

                float dt = Time.deltaTime;
                // For continuous actions, TotalChange acts as "Change Per Second"
                ApplyNeeds(dt);
                _currentInteraction.CustomBehavior?.OnTick(_actor, _currentTarget, _currentSlot, dt, 0f);

                // Auto-exit once all restored needs reach full capacity (100)
                if (AreAllRestoredNeedsFull())
                    break;

                yield return null;
            }
        }
        else
        {
            float duration = Mathf.Max(0.1f, _currentInteraction.Duration);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (_currentTarget == null || !_currentTarget.isActiveAndEnabled)
                {
                    _activeRoutine = null;
                    FinishCleanup(completed: false);
                    yield break;
                }

                float dt = Time.deltaTime;
                elapsed += dt;
                float normalizedTime = Mathf.Clamp01(elapsed / duration);

                if (_currentInteraction.ApplicationMode == NeedApplicationMode.GradualOverTime)
                {
                    ApplyNeeds(dt / duration);
                }

                _currentInteraction.CustomBehavior?.OnTick(_actor, _currentTarget, _currentSlot, dt, normalizedTime);

                yield return null;
            }
        }

        // Phase 5: Completion payout & cleanup
        if (_currentInteraction.ApplicationMode == NeedApplicationMode.OnCompletion)
        {
            ApplyNeeds(1f);
        }

        _activeRoutine = null;
        FinishCleanup(completed: true);
    }

private IEnumerator AlignToAnchorRoutine(Transform anchor, float duration)
{
    Vector3 startPos = _actor.Transform.position;
    Quaternion startRot = _actor.Transform.rotation;

    // Lock Y to the actor's current grounded height so it never jumps to the anchor's Y
    Vector3 targetPos = new Vector3(anchor.position.x, startPos.y, anchor.position.z);

    // Optional: only rotate on the Y axis too, so tilted anchors don't tip the NPC over
    Vector3 flatForward = anchor.forward;
    flatForward.y = 0f;
    Quaternion targetRot = flatForward.sqrMagnitude > 0.001f
        ? Quaternion.LookRotation(flatForward)
        : startRot;

    if (duration <= 0.001f)
    {
        _actor.Transform.SetPositionAndRotation(targetPos, targetRot);
        yield break;
    }

    float elapsed = 0f;

    while (elapsed < duration)
    {
        elapsed += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
        _actor.Transform.SetPositionAndRotation(
            Vector3.Lerp(startPos, targetPos, t),
            Quaternion.Slerp(startRot, targetRot, t)
        );
        yield return null;
    }

    _actor.Transform.SetPositionAndRotation(targetPos, targetRot);
}

    private void ApplyNeeds(float scale)
    {
        var effects = _currentInteraction.NeedEffects;
        if (effects == null) return;

        for (int i = 0; i < effects.Length; i++)
        {
            _actor.ModifyNeed(effects[i].Need, effects[i].TotalChange * scale);
        }
    }

    private void FinishCleanup(bool completed)
    {
        if (_currentInteraction == null && _currentSlot == null) return;

        _actor?.StopMovement();

        if (_hasEnteredInteraction)
        {
            _currentInteraction?.CustomBehavior?.OnExit(_actor, _currentTarget, _currentSlot, completed);

            if (_actor?.AnimationManager != null && _currentInteraction != null)
            {
                _actor.AnimationManager.StopInteractionClip(_animToken, _currentInteraction.BlendOut);
            }
        }

        _currentSlot?.Release(_actor);

        _currentTarget = null;
        _currentInteraction = null;
        _currentSlot = null;
        _hasEnteredInteraction = false;
    }

    private void OnDisable()
    {
        CancelCurrent();
    }

    private bool AreAllRestoredNeedsFull()
    {
        if (_currentInteraction == null || _actor == null)
            return true;

        var effects = _currentInteraction.NeedEffects;
        if (effects == null || effects.Length == 0)
            return false; // No need effects (e.g., pure idle/guarding) stays continuous until interrupted

        bool hasAnyRestoringEffect = false;

        for (int i = 0; i < effects.Length; i++)
        {
            if (effects[i].TotalChange > 0f)
            {
                hasAnyRestoringEffect = true;

                if (_actor.GetNeedValue(effects[i].Need) < 99.9f)
                    return false;
            }
        }

        return hasAnyRestoringEffect;
    }
}
