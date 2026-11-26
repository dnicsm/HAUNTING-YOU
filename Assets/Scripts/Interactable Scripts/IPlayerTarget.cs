using UnityEngine;

public interface IPlayerTarget
{
    Transform Transform { get; }

    bool IsAirborne { get; }

    bool IsInvulnerable { get; }

    void TakeDamage(float amount, bool bypassShield = false, bool isFire = false);

    void TakeContinuousDamage(float amount, bool bypassShield = false);

    void BreakShield();

    bool AddShield(float amount);
    bool RestoreHealth(float amount);
    bool RestoreSanity(float amount);

    void ModifySanity(float amount);
    void AddItem(string itemName);
    bool HasItem(string itemName);
    void ApplySlip(float duration);
    void ApplyPush(Vector2 force);
    void InvertControls(float duration);
    void InvertGravity(float duration);
    void TeleportTo(Vector3 position);
}
