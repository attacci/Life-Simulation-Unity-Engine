using System;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NeedSystem))]
[RequireComponent(typeof(NavMeshAgent))]
public class BasicAiActor : MonoBehaviour, IAiActor
{
    [SerializeField] private string _actorId;

    private NeedSystem _needSystem;
    private NavMeshAgent _agent;
    private NpcAnimationManager _animationManager;

    public string ActorId => _actorId;
    public Transform Transform => transform;
    public NpcAnimationManager AnimationManager => _animationManager;

    private void Awake()
    {
        if (string.IsNullOrWhiteSpace(_actorId))
            _actorId = $"{gameObject.name}_{Guid.NewGuid().ToString("N").Substring(0, 6)}";

        _needSystem = GetComponent<NeedSystem>();
        _agent = GetComponent<NavMeshAgent>();
        _animationManager = GetComponent<NpcAnimationManager>(); // Optional during no-animation tests
    }

    public void ModifyNeed(NeedType need, float amount)
    {
        _needSystem.ModifyNeed(need, amount);
    }

    public float GetNeedValue(NeedType need)
    {
        return _needSystem.GetNeedValue(need);
    }

    public bool MoveTo(Vector3 destination)
    {
        if (_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            return false;

        _agent.isStopped = false;
        return _agent.SetDestination(destination);
    }

    public void StopMovement()
    {
        if (_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            return;

        _agent.isStopped = true;
        _agent.ResetPath();
    }

    public bool HasReachedDestination(Vector3 destination, float tolerance = 0.25f)
    {
        if (_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            return false;

        // Wait until NavMeshAgent finishes calculating the path
        if (_agent.pathPending)
            return false;

        // Check actual remaining path distance first
        if (_agent.remainingDistance <= Mathf.Max(tolerance, _agent.stoppingDistance))
        {
            if (!_agent.hasPath || _agent.velocity.sqrMagnitude <= 0.01f)
                return true;
        }

        // Fallback planar distance check in case the slot anchor is slightly off-mesh
        Vector3 flatPos = new Vector3(transform.position.x, 0f, transform.position.z);
        Vector3 flatDest = new Vector3(destination.x, 0f, destination.z);
        return Vector3.Distance(flatPos, flatDest) <= tolerance;
    }
}