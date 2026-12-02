using Spine.Unity;
using UnityEngine;

[DisallowMultipleComponent]
public class BullSpineTest : MonoBehaviour
{
    [SerializeField] private SkeletonGraphic bullGraphic;

    public bool CanPlay => Application.isPlaying && bullGraphic != null &&
                           bullGraphic.isActiveAndEnabled && bullGraphic.IsValid;

    public void PlayIdle()
    {
        Play("idle", loop: true);
    }

    public void PlayTrigger()
    {
        // The Bull export calls its trigger clip "action".
        Play("action", loop: false);
    }

    public void Stop()
    {
        if (!CanPlay) return;

        bullGraphic.AnimationState.ClearTracks();
        bullGraphic.Skeleton.SetToSetupPose();

        // Refresh the canvas mesh immediately after restoring the setup pose.
        bullGraphic.Update(0f);
        bullGraphic.UpdateMesh();
    }

    private void Play(string animationName, bool loop)
    {
        if (!CanPlay) return;

        bullGraphic.AnimationState.SetAnimation(0, animationName, loop);
    }
}
