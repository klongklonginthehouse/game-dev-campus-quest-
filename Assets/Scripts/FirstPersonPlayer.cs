using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// CharacterController-based movement with a first-person / third-person
/// camera toggle. Input is read from the Input System devices because the
/// project runs with activeInputHandler = 1. In third person a blocky SNSU
/// student avatar with a speed-driven walk cycle is shown; in first person
/// the avatar is hidden so the body never clips into the near plane.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public sealed class FirstPersonPlayer : MonoBehaviour
{
    private const float WalkSpeed = 5.5f;
    private const float SprintSpeed = 8.5f;
    private const float JumpHeight = 1.15f;
    private const float Gravity = -22f;
    private const float LookSensitivity = 0.12f;

    private const float EyeHeight = 1.62f;
    private const float ThirdPersonDistance = 4.5f;
    private const float ThirdPersonPivotHeight = 1.6f;
    private const float ThirdPersonRise = 0.35f;

    // Camera feel. The horizontal orbit is rigid (no lag), so the only things
    // filtered are the vertical follow (ground-contact jitter) and the collision
    // distance (wall pull-in), which are the two that actually jump frame to frame.
    private const float CameraCollisionRadius = 0.22f;
    private const float CameraPullInTime = 0.02f;
    private const float CameraPullOutTime = 0.10f;
    private const float CameraVerticalFollowTime = 0.08f;
    private const float CameraMinDistance = 0.35f;
    private const float CameraCastBackoff = 0.5f;

    // Resting A-pose lean: arms hang slightly away from the torso.
    private const float ArmRestAngle = StudentRig.ArmRestAngle;

    // Pressing the middle mouse button swings the third-person camera around to
    // look the character in the face; the offset is the same orbit, half a turn.
    private const float FrontViewYaw = 180f;

    private CharacterController controller;
    private Camera playerCamera;
    private QuestGame game;
    private StudentBody rig;
    private EmoteBones emoteBones;
    private GraduationGown gown;
    private float walkPhase;
    private float graduationPhase;
    // Footfall tracking: the stride is loudest where the legs pass each other, so
    // the cycle triggers on each zero crossing of the leg swing rather than on a
    // timer that drifts out of sync when speed changes.
    private float lastStrideSin;
    private int strideSide;
    private bool thirdPerson;
    private bool frontView;
    private float yaw;
    private float pitch;
    private float verticalVelocity;
    private float cameraDistance = ThirdPersonDistance;
    private float cameraDistanceVelocity;
    private float followHeight;
    private float followHeightVelocity;

    public static FirstPersonPlayer Create(QuestGame game, Vector3 spawn)
    {
        var body = new GameObject("Player");
        body.transform.position = spawn;

        var controller = body.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 0.9f, 0f);
        controller.stepOffset = 0.35f;
        controller.slopeLimit = 50f;

        var player = body.AddComponent<FirstPersonPlayer>();
        player.game = game;
        player.controller = controller;

        var camera = Camera.main;
        if (camera == null)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }

        camera.transform.SetParent(body.transform, false);
        camera.transform.localPosition = new Vector3(0f, EyeHeight, 0f);
        camera.transform.localRotation = Quaternion.identity;
        camera.fieldOfView = 76f;
        camera.nearClipPlane = 0.05f;
        player.playerCamera = camera;

        player.rig = StudentRig.Build(body.transform, "Avatar", StudentLook.Player);
        player.rig.Root.gameObject.SetActive(false);
        player.gown = GraduationGown.Attach(player.rig);
        player.emoteBones = new EmoteBones
        {
            Root = player.rig.Root,
            Torso = player.rig.Torso,
            Head = player.rig.Head,
            LeftArm = player.rig.LeftArm,
            RightArm = player.rig.RightArm,
            LeftElbow = player.rig.LeftElbow,
            RightElbow = player.rig.RightElbow,
            LeftLeg = player.rig.LeftLeg,
            RightLeg = player.rig.RightLeg
        };

        player.yaw = body.transform.eulerAngles.y;
        return player;
    }

    public void ResetToSpawn(Vector3 spawn)
    {
        controller.enabled = false;
        transform.position = spawn;
        transform.rotation = Quaternion.identity;
        controller.enabled = true;

        yaw = 0f;
        pitch = 0f;
        verticalVelocity = 0f;
        walkPhase = 0f;
        graduationPhase = 0f;
        if (gown != null)
            gown.Remove();
        NationalAnthem.Stop();
        if (rig != null)
        {
            rig.LeftArm.localRotation = Quaternion.Euler(0f, 0f, -ArmRestAngle);
            rig.RightArm.localRotation = Quaternion.Euler(0f, 0f, ArmRestAngle);
            rig.LeftElbow.localRotation = Quaternion.identity;
            rig.RightElbow.localRotation = Quaternion.identity;
            rig.LeftLeg.localRotation = Quaternion.identity;
            rig.RightLeg.localRotation = Quaternion.identity;
            rig.Torso.localRotation = Quaternion.identity;
            rig.Head.localRotation = Quaternion.identity;
            rig.Root.localPosition = Vector3.zero;
        }

        // Play Again has to come back to a fresh run's view, not leave the player
        // in the toga's third-person front view: reset the mode, which also drops
        // the front-view half turn and hides the avatar again.
        SetThirdPerson(false);
    }

    private void Update()
    {
        // The graduation beat owns the avatar for a couple of seconds: input is
        // dead, the pose is scripted, and the camera keeps orbiting so the player
        // can actually look at the toga they just earned.
        if (game.CurrentState == QuestGame.State.Graduation)
        {
            verticalVelocity = 0f;
            AnimateGraduation();
            UpdateCamera();
            return;
        }

        if (game.CurrentState != QuestGame.State.Playing
            && game.CurrentState != QuestGame.State.Briefing)
        {
            verticalVelocity = 0f;
            return;
        }

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.vKey.wasPressedThisFrame)
                SetThirdPerson(!thirdPerson);

            if (keyboard.fKey.wasPressedThisFrame)
            {
                NationalAnthem.Toggle();
                // The avatar is hidden in first person, so saluting from that
                // view would be a no-op the player can't see. Pop out to third.
                if (NationalAnthem.IsPlaying && !thirdPerson)
                    SetThirdPerson(true);
            }

            float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            Vector3 direction = new Vector3(x, 0f, z).normalized;

            // A held posture cannot survive a walk cycle, so any movement input
            // drops the stance instead of dragging a frozen body across the lawn.
            if (NationalAnthem.IsPlaying && direction.sqrMagnitude > 0f)
                NationalAnthem.Stop();

            bool sprinting = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            float speed = sprinting ? SprintSpeed : WalkSpeed;
            Vector3 movement = (transform.right * direction.x + transform.forward * direction.z) * speed;

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -1f;

            if (controller.isGrounded && keyboard.spaceKey.wasPressedThisFrame)
                verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);

            verticalVelocity += Gravity * Time.deltaTime;
            movement.y = verticalVelocity;
            controller.Move(movement * Time.deltaTime);
        }

        var mouse = Mouse.current;
        if (mouse != null)
        {
            // Middle mouse flips the orbit between the back view and the
            // character's front view. Only meaningful in third person.
            if (thirdPerson && mouse.middleButton.wasPressedThisFrame)
                SetFrontView(!frontView);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * LookSensitivity;
                pitch -= delta.y * LookSensitivity;
                pitch = Mathf.Clamp(pitch, -80f, 80f);

                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        Vector3 planar = controller.velocity;
        planar.y = 0f;
        AnimateAvatar(planar.magnitude);
        UpdateCamera();
    }

    /// <summary>
    /// Puts the toga on, pops out to third person and swings the camera round to
    /// the front, so the change is on screen instead of hidden behind the player's
    /// own eyes. Called once, from the gate.
    /// </summary>
    public void PlayGraduation()
    {
        graduationPhase = 0f;

        if (gown != null)
            gown.Wear();

        SetThirdPerson(true);
        SetFrontView(true);
    }

    /// <summary>
    /// Held graduation pose: feet together, arms clear of the robe, chin up, and a
    /// slow breath so the reveal is not a statue. Replaces the walk cycle for as
    /// long as the graduation state lasts.
    /// </summary>
    private void AnimateGraduation()
    {
        if (rig == null)
            return;

        graduationPhase += Time.deltaTime;
        float breath = Mathf.Sin(graduationPhase * 1.8f);

        rig.LeftLeg.localRotation = Quaternion.identity;
        rig.RightLeg.localRotation = Quaternion.identity;
        rig.LeftArm.localRotation = Quaternion.Euler(breath * 0.6f, 0f, -ArmRestAngle - 5f);
        rig.RightArm.localRotation = Quaternion.Euler(-breath * 0.6f, 0f, ArmRestAngle + 5f);
        rig.LeftElbow.localRotation = Quaternion.identity;
        rig.RightElbow.localRotation = Quaternion.identity;
        rig.Torso.localRotation = Quaternion.Euler(breath * 0.9f, 0f, 0f);
        rig.Head.localRotation = Quaternion.Euler(-4f + breath * 0.7f, 0f, 0f);
        rig.Root.localPosition = Vector3.zero;
    }

    private void SetThirdPerson(bool enabled)
    {
        thirdPerson = enabled;
        if (rig != null)
            rig.Root.gameObject.SetActive(thirdPerson);

        // Leaving third person drops the front view so the next toggle starts
        // from the normal over-the-shoulder framing.
        if (!thirdPerson)
            frontView = false;

        SnapCamera();
    }

    private void SetFrontView(bool enabled)
    {
        frontView = enabled;

        // Snap to the flipped spot instead of orbiting through the character's
        // body, which would clip the lens through the torso for half a second.
        SnapCamera();
    }

    /// <summary>
    /// Camera orientation for the current look angles. The front view is the same
    /// orbit with a half-turn added, so mouse look still steers it normally.
    /// </summary>
    private Quaternion CameraRotation()
    {
        return Quaternion.Euler(pitch, yaw + (frontView ? FrontViewYaw : 0f), 0f);
    }

    /// <summary>
    /// Orbit centre: rigid on X/Z so the view does not swim while you look
    /// around, filtered on Y so the ground snap cannot shake the lens.
    /// </summary>
    private Vector3 CameraPivot()
    {
        return new Vector3(transform.position.x,
            followHeight + ThirdPersonPivotHeight + ThirdPersonRise,
            transform.position.z);
    }

    /// <summary>
    /// Furthest the camera can sit without pushing through geometry. A sphere cast
    /// is used instead of a ray so a single grazing edge cannot pop the result; the
    /// sphere radius also keeps the near plane clear of the wall it stops on.
    /// </summary>
    private static float ComputeCameraDistance(Vector3 pivot, Vector3 forward)
    {
        Vector3 start = pivot - forward * CameraCastBackoff;

        if (Physics.SphereCast(start, CameraCollisionRadius, -forward, out RaycastHit hit,
                ThirdPersonDistance - CameraCastBackoff, ~0, QueryTriggerInteraction.Ignore))
        {
            return Mathf.Clamp(CameraCastBackoff + hit.distance, CameraMinDistance, ThirdPersonDistance);
        }

        return ThirdPersonDistance;
    }

    /// <summary>
    /// Drops the camera onto a clean state on switches and respawns, so nothing
    /// eases across the scene from wherever it happened to be.
    /// </summary>
    private void SnapCamera()
    {
        followHeight = transform.position.y;
        followHeightVelocity = 0f;
        cameraDistance = ComputeCameraDistance(CameraPivot(), CameraRotation() * Vector3.forward);
        cameraDistanceVelocity = 0f;
        UpdateCamera();
    }

    private void UpdateCamera()
    {
        if (playerCamera == null)
            return;

        if (!thirdPerson)
        {
            playerCamera.transform.localPosition = new Vector3(0f, EyeHeight, 0f);
            playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            return;
        }

        // The CharacterController pushes itself into the ground every frame to stay
        // grounded, which leaves a sub-millimetre position wobble. Filtering Y only
        // removes that without adding any lag to the look itself.
        followHeight = Mathf.SmoothDamp(followHeight, transform.position.y,
            ref followHeightVelocity, CameraVerticalFollowTime, 40f, Time.deltaTime);

        Quaternion rotation = CameraRotation();
        Vector3 forward = rotation * Vector3.forward;
        Vector3 pivot = CameraPivot();
        float target = ComputeCameraDistance(pivot, forward);

        // Pull in fast so a wall never shows its inside, ease out slowly so the
        // lens never pops back. Both directions are filtered, otherwise a wall
        // grazed at a shallow angle makes the distance jitter every frame.
        float smoothTime = target < cameraDistance ? CameraPullInTime : CameraPullOutTime;
        cameraDistance = Mathf.SmoothDamp(cameraDistance, target,
            ref cameraDistanceVelocity, smoothTime);

        playerCamera.transform.position = pivot - forward * cameraDistance;
        playerCamera.transform.rotation = rotation;
    }

    /// <summary>
    /// Swings the limbs around their hip/shoulder pivots. The cycle frequency
    /// rises with speed and the amplitude falls to zero when standing still,
    /// so the rig settles into a neutral pose instead of freezing mid-stride.
    /// </summary>
    private void AnimateAvatar(float horizontalSpeed)
    {
        if (rig == null)
            return;

        // The anthem owns every pivot while it holds, so the walk cycle must not
        // fight it. Applying returns false when the stance is off.
        if (NationalAnthem.Apply(emoteBones, Time.deltaTime))
            return;

        float amplitude = Mathf.Clamp01(horizontalSpeed / WalkSpeed);
        if (amplitude > 0.05f)
        {
            float cadence = Mathf.Lerp(7f, 12f, Mathf.InverseLerp(WalkSpeed, SprintSpeed, horizontalSpeed));
            walkPhase += Time.deltaTime * cadence;
        }

        float swing = Mathf.Sin(walkPhase) * 45f * amplitude;

        rig.LeftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
        rig.RightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        rig.LeftArm.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, -ArmRestAngle);
        rig.RightArm.localRotation = Quaternion.Euler(swing * 0.8f, 0f, ArmRestAngle);

        // Clear anything the anthem left behind on the pivots the walk cycle
        // does not otherwise touch.
        rig.LeftElbow.localRotation = Quaternion.identity;
        rig.RightElbow.localRotation = Quaternion.identity;
        rig.Torso.localRotation = Quaternion.identity;
        rig.Head.localRotation = Quaternion.identity;

        // Small vertical bob on the whole rig, twice per stride.
        float bob = Mathf.Abs(Mathf.Sin(walkPhase)) * 0.045f * amplitude;
        rig.Root.localPosition = new Vector3(0f, bob, 0f);

        PlayFootsteps(amplitude);
    }

    /// <summary>
    /// A step lands every time the swinging legs pass each other, which is where
    /// the sine crosses zero. Alternating the sample side keeps consecutive
    /// footfalls from sounding identical, and scaling by speed means a sprint is
    /// both faster and heavier than a walk.
    /// </summary>
    private void PlayFootsteps(float amplitude)
    {
        if (game == null || amplitude < 0.12f)
        {
            lastStrideSin = Mathf.Sin(walkPhase);
            return;
        }

        float current = Mathf.Sin(walkPhase);
        bool crossed = (lastStrideSin <= 0f && current > 0f) || (lastStrideSin >= 0f && current < 0f);
        lastStrideSin = current;

        if (!crossed)
            return;

        strideSide++;
        game.Audio?.PlayFootstep(strideSide, Mathf.Lerp(0.10f, 0.20f, amplitude));
    }
}
