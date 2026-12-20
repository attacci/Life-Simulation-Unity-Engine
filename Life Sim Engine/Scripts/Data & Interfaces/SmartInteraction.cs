using System;
using UnityEngine;

public enum NeedApplicationMode
{
    GradualOverTime,
    OnCompletion
}

[CreateAssetMenu(fileName = "New Smart Interaction", menuName = "Smart Social AI/Smart Interaction")]
public class SmartInteraction : ScriptableObject
{
    [Header("General")]
    public string ActionName = "New Interaction";

    [Header("Execution Timing")]
    [Tooltip("If true, runs indefinitely until another higher-utility offer interrupts it or its primary need hits 100.")]
    public bool IsContinuous = false;

    [Min(0.1f)]
    public float Duration = 3f;

    [Tooltip("Minimum interval in seconds before the same actor repeats this interaction.")]
    [Min(0f)]
    public float Cooldown = 0f;

    [Tooltip("When the NPC is doing this, how much should it want to keep doing it? (For example, if an NPC is sleeping, it shouldn't get up just to drink water because it is slightly thirsty.)")]
    [Min(0f)]
    public float activeCommitmentBonus = 0f;

    [Header("Needs")]
    public NeedApplicationMode ApplicationMode = NeedApplicationMode.GradualOverTime;
    public NeedDelta[] NeedEffects = Array.Empty<NeedDelta>();
    [Tooltip("Base score. Useful if you want to add need-independent interactions.")]
    public float BaseUtility = 0.0f;

    [Header("Animation")]
    public AnimationClip Clip;
    public AvatarMask Mask;
    [Min(0f)] public float BlendIn = 0.2f;
    [Min(0f)] public float BlendOut = 0.2f;
    public bool AlignToSlot = true;

    [Header("Custom Logic (Optional)")]
    public SmartActionBehavior CustomBehavior;



    public float GetAdvertisedChange(NeedType need)
    {
        if (NeedEffects == null) return 0f;

        float total = 0f;
        for (int i = 0; i < NeedEffects.Length; i++)
        {
            if (NeedEffects[i].Need == need)
            {
                total += NeedEffects[i].TotalChange;
            }
        }
        return total;
    }

    private void OnValidate()
    {
        if (Duration < 0.1f) Duration = 0.1f;
        if (Cooldown < 0f) Cooldown = 0f;
        if (BlendIn < 0f) BlendIn = 0f;
        if (BlendOut < 0f) BlendOut = 0f;
    }

}
