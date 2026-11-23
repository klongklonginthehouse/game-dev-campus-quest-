using UnityEngine;

/// <summary>
/// National-anthem stance for the blocky student: right hand flat over the
/// heart, left arm straight at the side, body upright, chin slightly lifted,
/// with a slow breathing rise and a gentle sway.
///
/// There is no animation clip here on purpose. The pose is solved once from
/// three points in avatar space (shoulder, elbow, hand) and then held, because
/// a salute is a static posture, not a cycle. Only the breathing and sway
/// change per frame.
/// </summary>
public static class NationalAnthem
{
    // Match FirstPersonPlayer.ArmRestAngle so the resting left arm does not pop
    // when the pose releases.
    private const float LeftArmRestAngle = -6f;

    private const float BreathSeconds = 3.4f;   // one inhale/exhale at rest
    private const float SwaySeconds = 7.6f;

    // Solved once on first Play from these three avatar-space points.
    private static Quaternion rightShoulder = Quaternion.identity;
    private static Quaternion rightElbow = Quaternion.identity;
    private static bool poseBuilt;

    // Two independent clocks. A single wrapped phase would snap the breath mid
    // inhale whenever the sway loop restarted, because 7.6 is not a whole
    // number of 3.4 second breaths.
    private static float breathPhase;
    private static float swayPhase;

    public static bool IsPlaying { get; private set; }

    public static void Toggle()
    {
        if (IsPlaying)
            Stop();
        else
            Play();
    }

    public static void Play()
    {
        if (!poseBuilt)
            BuildPose();
        breathPhase = 0f;
        swayPhase = 0f;
        IsPlaying = true;
    }

    public static void Stop()
    {
        IsPlaying = false;
        breathPhase = 0f;
        swayPhase = 0f;
    }

    /// <summary>
    /// Rest pose of the right arm, solved from points measured against the
    /// avatar built in FirstPersonPlayer.BuildAvatar:
    ///   shoulder  (0.39, 1.33, 0.00)
    ///   elbow     (0.21, 1.14, 0.15)   upper arm hangs down, forward, inward
    ///   hand      (-0.06, 1.20, 0.23)  lands on the wearer's left chest
    /// The forearm is 0.349 long and the elbow-to-hand vector is 0.290, so the
    /// hand stops just proud of the chest face at z = 0.15 instead of sinking in.
    /// </summary>
    private static void BuildPose()
    {
        var shoulderPoint = new Vector3(0.39f, 1.33f, 0f);
        var elbowPoint = new Vector3(0.21f, 1.14f, 0.15f);
        var handPoint = new Vector3(-0.06f, 1.20f, 0.23f);

        Vector3 upperArm = (elbowPoint - shoulderPoint).normalized;
        Vector3 forearm = (handPoint - elbowPoint).normalized;

        // The arm hangs down its own local -Y, so aim that axis at the target.
        rightShoulder = Quaternion.FromToRotation(Vector3.down, upperArm);

        // The elbow is a child of the shoulder, so its aim has to be expressed
        // in the shoulder's frame or the forearm points at the ceiling.
        rightElbow = Quaternion.FromToRotation(
            Vector3.down, Quaternion.Inverse(rightShoulder) * forearm);

        poseBuilt = true;
    }

    /// <summary>
    /// Writes the stance and returns true when the caller should skip the walk
    /// cycle. Returns false when the emote is off.
    /// </summary>
    public static bool Apply(EmoteBones bones, float deltaTime)
    {
        if (!IsPlaying || bones == null)
            return false;
        if (!poseBuilt)
            BuildPose();

        breathPhase += deltaTime;
        if (breathPhase > BreathSeconds)
            breathPhase -= BreathSeconds;
        swayPhase += deltaTime;
        if (swayPhase > SwaySeconds)
            swayPhase -= SwaySeconds;

        // Degrees of motion. Kept small: a salute should read as still.
        float breath = Mathf.Sin(breathPhase / BreathSeconds * Mathf.PI * 2f) * 0.75f;
        float sway = Mathf.Sin(swayPhase / SwaySeconds * Mathf.PI * 2f) * 0.85f;

        bones.RightArm.localRotation = rightShoulder;
        bones.RightElbow.localRotation = rightElbow;

        bones.LeftArm.localRotation = Quaternion.Euler(0f, 0f, LeftArmRestAngle);
        bones.LeftElbow.localRotation = Quaternion.identity;

        bones.LeftLeg.localRotation = Quaternion.identity;
        bones.RightLeg.localRotation = Quaternion.identity;

        // Chest lifts on the inhale and the whole torso drifts a degree.
        bones.Torso.localRotation = Quaternion.Euler(breath * 0.5f, sway, 0f);
        bones.Head.localRotation = Quaternion.Euler(-2f - breath * 0.4f, -sway * 0.5f, 0f);
        bones.Root.localPosition = Vector3.zero;
        return true;
    }
}

/// <summary>
/// The transforms the anthem writes to. Populated once by
/// FirstPersonPlayer.Create and reused every frame.
/// </summary>
public sealed class EmoteBones
{
    public Transform Root;
    public Transform Torso;
    public Transform Head;
    public Transform LeftArm;
    public Transform RightArm;
    public Transform LeftElbow;
    public Transform RightElbow;
    public Transform LeftLeg;
    public Transform RightLeg;
}
