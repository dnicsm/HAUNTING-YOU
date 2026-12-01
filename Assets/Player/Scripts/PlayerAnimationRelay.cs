using UnityEngine;

public class PlayerAnimationRelay : MonoBehaviour
{
    private PlayerController playerController;

    private void Awake()
    {
        playerController = GetComponentInParent<PlayerController>();

        Debug.Log(
            "Animation Relay found PlayerController: " +
            (playerController != null)
        );
    }

    public void AnimationEvent_EndJump()
    {
        playerController?.AnimationEvent_EndJump();
    }

    public void AnimationEvent_EndDodge()
    {
        playerController?.AnimationEvent_EndDodge();
    }

    public void AnimationEvent_DeathFinished()
    {
        Debug.Log("Death animation event reached!");

        playerController?.AnimationEvent_DeathFinished();
    }
}