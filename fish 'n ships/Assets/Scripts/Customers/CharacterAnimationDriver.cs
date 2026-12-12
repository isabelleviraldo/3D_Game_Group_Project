using UnityEngine;

public class CharacterAnimationDriver : MonoBehaviour
{
    public Animator animator;

    [Header("Customer behavior")]
    public bool seated = true;
    public bool alwaysHoldArms = true;

    [Header("Player behavior")]
    public bool holdOnlyWhenCarrying = false;

    [Header("Animator")]
    public string idleStateName = "Idle";
    public string runTriggerName = "run";
    public string idleTriggerName = "idle";

    [Header("Arm pose offsets")]
    public Vector3 leftUpperArmOffset = new Vector3(-55f, 0f, -25f);
    public Vector3 rightUpperArmOffset = new Vector3(-55f, 0f, 25f);
    public Vector3 leftForeArmOffset = new Vector3(-35f, 0f, 0f);
    public Vector3 rightForeArmOffset = new Vector3(-35f, 0f, 0f);

    public float poseSpeed = 12f;

    private PlayerCarry playerCarry;
    private Vector3 lastPosition;
    private bool wasMoving;

    private Transform leftUpperArm;
    private Transform rightUpperArm;
    private Transform leftForeArm;
    private Transform rightForeArm;

    private Quaternion leftUpperBase;
    private Quaternion rightUpperBase;
    private Quaternion leftForeBase;
    private Quaternion rightForeBase;

    private void Start()
    {
        animator = animator != null
            ? animator
            : GetComponentInChildren<Animator>(true);

        playerCarry = GetComponent<PlayerCarry>();
        lastPosition = transform.position;

        FindArmBones();

        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.Play(idleStateName, 0, 0f);
        }
    }

    private void LateUpdate()
    {
        if (animator == null)
            return;

        bool shouldHoldArms =
            alwaysHoldArms ||
            (holdOnlyWhenCarrying &&
             playerCarry != null &&
             playerCarry.IsHoldingItem);

        if (shouldHoldArms)
            ApplyHoldingPose();
        else
            RestoreArmPose();

        if (seated)
        {
            lastPosition = transform.position;
            return;
        }

        Vector3 movement = transform.position - lastPosition;
        movement.y = 0f;

        bool isMoving = movement.sqrMagnitude > 0.000001f;

        if (isMoving != wasMoving)
        {
            if (isMoving)
                animator.SetTrigger(runTriggerName);
            else
                animator.SetTrigger(idleTriggerName);
        }

        wasMoving = isMoving;
        lastPosition = transform.position;
    }

    private void FindArmBones()
    {
        if (animator == null)
            return;

        Transform root = animator.transform;

        leftUpperArm = root.Find(
            "Armature/Hips/Spine/Spine1/Spine2/LeftShoulder/LeftArm");

        rightUpperArm = root.Find(
            "Armature/Hips/Spine/Spine1/Spine2/RightShoulder/RightArm");

        leftForeArm = root.Find(
            "Armature/Hips/Spine/Spine1/Spine2/LeftShoulder/LeftArm/LeftForeArm");

        rightForeArm = root.Find(
            "Armature/Hips/Spine/Spine1/Spine2/RightShoulder/RightArm/RightForeArm");

        if (leftUpperArm != null) leftUpperBase = leftUpperArm.localRotation;
        if (rightUpperArm != null) rightUpperBase = rightUpperArm.localRotation;
        if (leftForeArm != null) leftForeBase = leftForeArm.localRotation;
        if (rightForeArm != null) rightForeBase = rightForeArm.localRotation;
    }

    private void ApplyHoldingPose()
    {
        float blend = 1f - Mathf.Exp(-poseSpeed * Time.deltaTime);

        if (leftUpperArm != null)
        {
            Quaternion target =
                leftUpperBase * Quaternion.Euler(leftUpperArmOffset);

            leftUpperArm.localRotation =
                Quaternion.Slerp(leftUpperArm.localRotation, target, blend);
        }

        if (rightUpperArm != null)
        {
            Quaternion target =
                rightUpperBase * Quaternion.Euler(rightUpperArmOffset);

            rightUpperArm.localRotation =
                Quaternion.Slerp(rightUpperArm.localRotation, target, blend);
        }

        if (leftForeArm != null)
        {
            Quaternion target =
                leftForeBase * Quaternion.Euler(leftForeArmOffset);

            leftForeArm.localRotation =
                Quaternion.Slerp(leftForeArm.localRotation, target, blend);
        }

        if (rightForeArm != null)
        {
            Quaternion target =
                rightForeBase * Quaternion.Euler(rightForeArmOffset);

            rightForeArm.localRotation =
                Quaternion.Slerp(rightForeArm.localRotation, target, blend);
        }
    }

    private void RestoreArmPose()
    {
        float blend = 1f - Mathf.Exp(-poseSpeed * Time.deltaTime);

        if (leftUpperArm != null)
            leftUpperArm.localRotation =
                Quaternion.Slerp(leftUpperArm.localRotation, leftUpperBase, blend);

        if (rightUpperArm != null)
            rightUpperArm.localRotation =
                Quaternion.Slerp(rightUpperArm.localRotation, rightUpperBase, blend);

        if (leftForeArm != null)
            leftForeArm.localRotation =
                Quaternion.Slerp(leftForeArm.localRotation, leftForeBase, blend);

        if (rightForeArm != null)
            rightForeArm.localRotation =
                Quaternion.Slerp(rightForeArm.localRotation, rightForeBase, blend);
    }
}