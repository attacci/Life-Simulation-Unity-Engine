using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

[RequireComponent(typeof(Animator))]
public class NpcAnimationManager : MonoBehaviour
{
    private Animator _animator;
    private PlayableGraph _graph;
    private AnimationLayerMixerPlayable _layerMixer;
    private AnimationClipPlayable _activeClipPlayable;

    private int _actionToken;
    private float _currentWeight;
    private float _targetWeight;
    private float _blendSpeed;
    private bool _hasActiveClip;
    private bool _isInitialized;

    private void Awake()
    {
        InitializeGraph();
    }

    private void InitializeGraph()
    {
        if (_isInitialized) return;

        _animator = GetComponent<Animator>();
        if (_animator == null || _animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning($"{name}: NpcAnimationManager requires an Animator with an assigned RuntimeAnimatorController.", this);
            return;
        }

        _graph = PlayableGraph.Create($"{name}_SmartAnimGraph");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

        var output = AnimationPlayableOutput.Create(_graph, "Animation", _animator);
        _layerMixer = AnimationLayerMixerPlayable.Create(_graph, 2);

        // Input 0: Base locomotion AnimationController (Idle, Walk, Run)
        var controllerPlayable = AnimatorControllerPlayable.Create(_graph, _animator.runtimeAnimatorController);
        _layerMixer.ConnectInput(0, controllerPlayable, 0);
        _layerMixer.SetInputWeight(0, 1f);

        // Input 1: Reserved for dynamic SmartObject interaction clips
        _layerMixer.SetInputWeight(1, 0f);

        output.SetSourcePlayable(_layerMixer);
        _graph.Play();
        _isInitialized = true;
        
    }

    /// <summary>
    /// Blends an interaction AnimationClip over base locomotion.
    /// Returns an action token used to safely stop or blend out this specific playback
    /// </summary>
    public int PlayInteractionClip(AnimationClip clip, AvatarMask mask = null, float blendIn = 0.2f)
    {
        if (!_isInitialized) InitializeGraph();
        _actionToken++;

        if (!_isInitialized || clip == null)
            return _actionToken;

        CleanupClipPlayable();

        _activeClipPlayable = AnimationClipPlayable.Create(_graph, clip);
        _activeClipPlayable.SetApplyFootIK(_animator.isHuman);
        _activeClipPlayable.SetTime(0.0);

        _layerMixer.ConnectInput(1, _activeClipPlayable, 0);

        if (mask != null)
            _layerMixer.SetLayerMaskFromAvatarMask(1, mask);
        else
            _layerMixer.SetLayerMaskFromAvatarMask(1, new AvatarMask());

        _hasActiveClip = true;
        _currentWeight = 0f;
        _targetWeight = 1f;
        _blendSpeed = blendIn > 0.001f ? 1f / blendIn : 1000f;
        _layerMixer.SetInputWeight(1, 0f);

        return _actionToken;
    }

    /// Smoothly blends out the interaction clip if the provided token still matches the active action.
    /// 

    public void StopInteractionClip(int token, float blendOut = 0.2f)
    {
        if (!_isInitialized || !_hasActiveClip) return;

        // Ignore stale stop calls if a newer interaction already took over
        if (token != _actionToken) return;

        _targetWeight = 0f;
        _blendSpeed = blendOut > 0.001f ? 1f / blendOut : 1000f;
    }

    private void Update()
    {
        if (!_isInitialized || !_hasActiveClip) return;

        _currentWeight = Mathf.MoveTowards(_currentWeight, _targetWeight, _blendSpeed * Time.deltaTime);
        _layerMixer.SetInputWeight(1, _currentWeight);

        if (_targetWeight <= 0f && _currentWeight <= 0.001f)
        {
            CleanupClipPlayable();
        }
    }

    private void CleanupClipPlayable()
    {
        if (!_hasActiveClip) return;

        _layerMixer.SetInputWeight(1, 0f);
        _layerMixer.DisconnectInput(1);

        if (_activeClipPlayable.IsValid())
        {
            _activeClipPlayable.Destroy();
        }

        _hasActiveClip = false;
        _currentWeight = 0f;
    }

    private void OnDestroy()
    {
        if (_graph.IsValid())
        {
            _graph.Destroy();
        }
    }
}
