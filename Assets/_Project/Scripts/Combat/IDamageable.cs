namespace ARLaserTag.Combat
{
    /// <summary>Đối tượng có thể trúng đạn. Collider nằm trên chính đối tượng này hoặc trên con của nó.</summary>
    public interface IDamageable
    {
        DamageResult TakeDamage(float amount);
    }
}
