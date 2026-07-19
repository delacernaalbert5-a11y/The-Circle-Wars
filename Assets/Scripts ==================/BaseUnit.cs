using UnityEngine;
using System.Collections;

[System.Serializable]
public struct MinMaxFloat
{
    public float min;
    public float max;

    public float GetRandom()
    {
        return Random.Range(min, max);
    }
}

public class BaseUnit : MonoBehaviour
{
    #region Unit Stats

    [Header("Unit Stats")]
    public int health = 1;
    public int maxHealth;

    #endregion

    #region Movement Settings

    [Header("Movement Settings")]
    public MinMaxFloat moveDuration;
    public MinMaxFloat moveInterval;
    public MinMaxFloat moveAccelerationRange;
    public MinMaxFloat moveMaxSpeedRange;

    private bool isMoving = true;

    #endregion

    #region Spin Settings

    [Header("Spin Settings")]
    public float spinAcceleration = 200f;
    public float maxSpinSpeed = 360f;

    private Rigidbody2D rbWeaponPivot;
    private int spinDirection = 1;
    private float smoothedAngularVelocity = 0f;
    public float smoothing = 0.1f;
    public float spinDrag = 5f;


    #endregion

    #region Weapon Settings

    [Header("Weapon Settings")]
    public int weaponDamage = 10;

    private BaseWeapon weapon;
    private GameObject weaponPivot;

    [Header("Attack Settings")]
    public float attackTendency = 50f;
    public TrailRenderer weaponTrail;

    #endregion

    #region Components And State

    public TextMesh debugText;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    [HideInInspector] public Collider2D bodyCollider;

    private Color originalColor;
    public bool isDead = false;

    #endregion

    #region Unity Lifecycle

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        bodyCollider = GetComponent<Collider2D>();

        weapon = GetComponentInChildren<BaseWeapon>();
        weaponPivot = transform.Find("WeaponPivot") != null
            ? transform.Find("WeaponPivot").gameObject
            : null;

        if (rbWeaponPivot != null)
        {
            rbWeaponPivot.angularDamping = spinDrag;
        }

        if (weaponPivot != null)
        {
            rbWeaponPivot = weaponPivot.GetComponent<Rigidbody2D>();
        }

        originalColor = sr.color;
        maxHealth = health;
    }

    protected void Start()
    {
        StartCoroutine(MovementRoutine());
    }

    private void FixedUpdate()
    {
        if (isDead)
            return;

        HandleSpin();
        UpdateAttackState();
        UpdateDebugText();
    }

    #endregion

    #region Movement

    private IEnumerator MovementRoutine()
    {
        while (!isDead)
        {
            if (!isMoving)
            {
                yield return null;
                continue;
            }

            Vector2 direction = Random.insideUnitCircle.normalized;

            float duration = moveDuration.GetRandom();
            float interval = moveInterval.GetRandom();
            float burstAcceleration = moveAccelerationRange.GetRandom();
            float burstMaxSpeed = moveMaxSpeedRange.GetRandom();

            float timer = 0f;

            while (timer < duration && isMoving && !isDead)
            {
                rb.AddForce(direction * burstAcceleration, ForceMode2D.Force);

                if (rb.linearVelocity.magnitude > burstMaxSpeed)
                {
                    rb.linearVelocity = rb.linearVelocity.normalized * burstMaxSpeed;
                }

                timer += Time.deltaTime;
                yield return null;
            }

            yield return new WaitForSeconds(interval);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead)
            return;

        if (collision.collider.transform.IsChildOf(transform))
            return;

        StopCoroutine(MovementRoutine());
        StartCoroutine(CollisionPause());
    }

    private IEnumerator CollisionPause()
    {
        isMoving = false;

        yield return new WaitForSeconds(0.25f);

        isMoving = true;
        StartCoroutine(MovementRoutine());
    }

    #endregion

    #region Spin

    private void HandleSpin()
    {
        if (rbWeaponPivot == null)
            return;


        float currentAngularVelocity = rbWeaponPivot.angularVelocity;
        float targetAngularVelocity = spinDirection * maxSpinSpeed;

        float difference = targetAngularVelocity - currentAngularVelocity;

        bool rotationBlocked = Mathf.Abs(rbWeaponPivot.angularVelocity) < 5f &&
                       Mathf.Abs(difference) > maxSpinSpeed * 0.5f;

        // Limit how fast it can recover
        float torque = Mathf.Clamp(difference * spinAcceleration, -500f, 500f);

        rbWeaponPivot.AddTorque(torque, ForceMode2D.Force);


        // Smooth the angular velocity to remove collision spikes
        smoothedAngularVelocity = Mathf.Lerp(
            smoothedAngularVelocity,
            currentAngularVelocity,
            smoothing
        );

        if (rotationBlocked)
        {
            // Bleed off stored torque
            smoothedAngularVelocity = Mathf.Lerp(smoothedAngularVelocity, 0f, 0.2f);
            return; // Skip applying torque this frame
        }

    }

    public void FlipSpinDirection()
    {
        spinDirection *= -1;
    }

    private void UpdateAttackState()
    {
        if (rbWeaponPivot == null || isDead)
            return;

        float currentSmoothed = Mathf.Abs(smoothedAngularVelocity);
        float threshold = Mathf.Abs(maxSpinSpeed) - attackTendency;

        bool shouldAttack = currentSmoothed >= threshold;

        if (weaponTrail != null)
            weaponTrail.enabled = shouldAttack;

        if (weapon != null)
            weapon.canDealDamage = shouldAttack;
    }

    #endregion


    #region Health

    private void UpdateHealthVisual()
    {
        if (isDead)
            return;

        float healthPercent = (float)health / maxHealth;
        float darkness = 1f - healthPercent;
        darkness = Mathf.Clamp(darkness, 0f, 0.7f);

        sr.color = Color.Lerp(originalColor, Color.black, darkness);
    }

    public void TakeDamage(int damage)
    {
        if (isDead)
            return;

        health -= damage;
        UpdateHealthVisual();

        if (health <= 0)
        {
            Die();
        }
    }

    #endregion

    #region Death

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        sr.color = Color.Lerp(originalColor, Color.black, 0.85f);

        StopAllCoroutines();
        isMoving = false;

        HingeJoint2D[] hinges = GetComponentsInChildren<HingeJoint2D>();
        for (int i = 0; i < hinges.Length; i++)
        {
            hinges[i].enabled = false;
        }

        Collider2D[] colliders = GetComponentsInChildren<Collider2D>();
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].enabled = false;
        }

        Rigidbody2D[] bodies = GetComponentsInChildren<Rigidbody2D>();
        for (int i = 0; i < bodies.Length; i++)
        {
            bodies[i].linearDamping = 3f;
            bodies[i].angularDamping = 3f;
        }

        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].sortingOrder = 7;
        }

        if (weapon != null)
        {
            weapon.WeaponDie();
        }

        enabled = false;
    }

    #endregion

    #region Gizmos

    private void OnDrawGizmos()
    {
        if (rb == null)
            return;

        Vector2 vel = rb.linearVelocity;

        if (vel.sqrMagnitude < 0.0001f)
            return;

        Vector2 dir = vel.normalized;
        float speed = vel.magnitude;
        float scaledLength = Mathf.Clamp(speed, 0f, 4f);

        Vector3 start = rb.position;
        Vector3 end = start + (Vector3)(dir * scaledLength);

        Gizmos.color = Color.green;
        Gizmos.DrawLine(start, end);
    }

    #endregion

    #region Debug Display

    private void UpdateDebugText()
    {
        if (debugText == null || isDead)
            return;

        // Ensure the text is visible above everything
        debugText.GetComponent<MeshRenderer>().sortingOrder = 12;

        float requiredSpeed = Mathf.Abs(maxSpinSpeed) - attackTendency;
        float currentSpeed = Mathf.Abs(smoothedAngularVelocity);

        bool over = currentSpeed >= requiredSpeed;

        debugText.text =
            "Req: " + requiredSpeed.ToString("F0") + "\n" +
            "Cur: " + currentSpeed.ToString("F0");

        debugText.color = over ? Color.red : Color.white;
    }

    #endregion


}
