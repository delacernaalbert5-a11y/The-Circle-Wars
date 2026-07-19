using UnityEngine;

public class BaseWeapon : MonoBehaviour
{
    public bool canDealDamage = false;

    private BaseUnit unit;
    private bool isWeaponDead;
    private Color originalColor;
    private SpriteRenderer weaponRenderer;

    private void Awake()
    {
        unit = GetComponentInParent<BaseUnit>();
        weaponRenderer = GetComponent<SpriteRenderer>();
        if (weaponRenderer != null)
            originalColor = weaponRenderer.color;
    }

    public void WeaponDie()
    {
        if (isWeaponDead)
            return;

        isWeaponDead = true;

        if (weaponRenderer != null)
            weaponRenderer.color = Color.Lerp(originalColor, Color.black, 0.85f);

        enabled = false;
    }

    private void OnCollisionEnter2D(Collision2D col)
    {
        if (unit == null || unit.isDead)
            return;

        if (!canDealDamage)
            return;

        BaseUnit hitUnit = col.collider.GetComponentInParent<BaseUnit>();
        if (hitUnit == null || hitUnit == unit)
            return;

        if (col.collider != hitUnit.bodyCollider)
            return;

        hitUnit.TakeDamage(unit.weaponDamage);
        unit.FlipSpinDirection();
    }
}
