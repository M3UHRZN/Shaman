/// <summary>
/// ProjectileManager tarafından tick edilen projectile/orb interface'i.
/// MonoBehaviour.Update() yerine merkezi tick kullanır.
/// </summary>
public interface IProjectileTick
{
    bool IsActive { get; }
    void Tick(float deltaTime);
}
