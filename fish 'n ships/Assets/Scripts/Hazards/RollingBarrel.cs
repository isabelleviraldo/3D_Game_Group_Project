using UnityEngine;

/*
 * FISH AND SHIPS - ROLLING BARREL (Brandon)
 *
 * One barrel, created by BarrelSpawner. It:
 *   1. Appears at the edge of the deck and wobbles, with a red warning line
 *      showing the path it's about to roll down
 *   2. Rolls across the deck (moved and spun with code = kinematic animation)
 *   3. If it hits the player: knocks them back and they DROP what they're holding
 *   4. Disappears when it reaches the other side
 */
public class RollingBarrel : MonoBehaviour
{
    [HideInInspector] public float speed = 6f;
    [HideInInspector] public float distance = 16f;
    [HideInInspector] public float warningTime = 1.5f;
    [HideInInspector] public float radius = 0.5f;
    [HideInInspector] public float knockbackForce = 12f;

    private Transform spinner;
    private Transform player;
    private LineRenderer warningLine;
    private float timer;
    private float traveled;
    private bool hasHitPlayer;

    public void Setup(Transform spinnerChild)
    {
        spinner = spinnerChild;
        GameObject p = GameObject.Find("Player");
        if (p != null) player = p.transform;
        CreateWarningLine();
    }

    void CreateWarningLine()
    {
        GameObject lineObj = new GameObject("Warning Line");
        lineObj.transform.SetParent(transform, false);
        warningLine = lineObj.AddComponent<LineRenderer>();
        warningLine.useWorldSpace = true;
        warningLine.positionCount = 2;
        Vector3 start = transform.position; start.y = 0.05f;
        Vector3 end = start + transform.forward * distance;
        warningLine.SetPosition(0, start);
        warningLine.SetPosition(1, end);
        warningLine.startWidth = warningLine.endWidth = radius * 2f;
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        warningLine.material = new Material(shader);
        Color red = new Color(1f, 0.15f, 0.1f, 0.5f);
        warningLine.material.color = red;
        warningLine.startColor = warningLine.endColor = red;
    }

    void Update()
    {
        timer += Time.deltaTime;

        // --- Warning: wobble in place, flash the red path ---
        if (timer < warningTime)
        {
            if (spinner != null)
                spinner.localRotation = Quaternion.Euler(Mathf.Sin(timer * 25f) * 8f, 0f, 0f);
            if (warningLine != null)
                warningLine.enabled = Mathf.Repeat(timer * 4f, 1f) < 0.6f;
            return;
        }
        if (warningLine != null) Destroy(warningLine.gameObject);

        // --- Roll forward and spin like a real barrel ---
        float step = speed * Time.deltaTime;
        transform.position += transform.forward * step;
        traveled += step;
        if (spinner != null)
            spinner.Rotate(Vector3.right, step / radius * Mathf.Rad2Deg, Space.Self);

        CheckHitPlayer();

        if (traveled >= distance) Destroy(gameObject);
    }

    void CheckHitPlayer()
    {
        if (hasHitPlayer || player == null) return;

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.magnitude > radius + 0.5f) return; // 0.5 = player's width

        hasHitPlayer = true;

        // Knock the player sideways out of the barrel's path (and a bit forward)
        Vector3 side = Vector3.Cross(Vector3.up, transform.forward);
        if (Vector3.Dot(side, toPlayer) < 0f) side = -side;
        Vector3 push = (side + transform.forward * 0.5f).normalized * knockbackForce;

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement != null) movement.Knockback(push);

        PlayerCarry carry = player.GetComponent<PlayerCarry>();
        if (carry != null && carry.IsHoldingItem) carry.DropHeldItem();

        CameraController.Shake(0.35f, 0.3f);
        SoundManager.Play("puffer_hit");
        Debug.Log("Hit by a barrel!");
    }
}
