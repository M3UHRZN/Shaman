using UnityEngine;

/// <summary>
/// Attack behaviour oluşturmak için factory interface.
/// Yeni attack tipleri eklemek için sadece yeni factory oluşturup registry'e eklemek yeterli.
/// </summary>
public interface IAttackFactory
{
    /// <summary>
    /// Belirtilen GameObject'e uygun AttackBehaviour component'ı ekler ve döner.
    /// </summary>
    AttackBehaviour CreateBehaviour(GameObject owner, AttackData data);
}

/// <summary>
/// Projectile saldırısı factory.
/// </summary>
public class ProjectileAttackFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<ProjectileAttackBehaviour>();
        comp.SetData((ProjectileAttackData)data);
        return comp;
    }
}

/// <summary>
/// Explosive projectile saldırısı factory.
/// </summary>
public class ExplosiveProjectileFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<ExplosiveProjectileBehaviour>();
        comp.SetData((ExplosiveProjectileData)data);
        return comp;
    }
}

/// <summary>
/// Orbiting saldırısı factory.
/// </summary>
public class OrbitingAttackFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<OrbitingAttackBehaviour>();
        comp.SetData((OrbitingAttackData)data);
        return comp;
    }
}

/// <summary>
/// Area denial saldırısı factory.
/// </summary>
public class AreaDenialAttackFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<AreaDenialAttackBehaviour>();
        comp.SetData((AreaDenialAttackData)data);
        return comp;
    }
}

/// <summary>
/// Nova saldırısı factory.
/// </summary>
public class NovaAttackFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<NovaAttackBehaviour>();
        comp.SetData((NovaAttackData)data);
        return comp;
    }
}

/// <summary>
/// Chain saldırısı factory.
/// </summary>
public class ChainAttackFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<ChainAttackBehaviour>();
        comp.SetData((ChainAttackData)data);
        return comp;
    }
}

/// <summary>
/// Passive AoE saldırısı factory.
/// </summary>
public class PassiveAoEAttackFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<PassiveAoEAttackBehaviour>();
        comp.SetData((PassiveAoEAttackData)data);
        return comp;
    }
}

/// <summary>
/// Spread/Shotgun saldırısı factory.
/// </summary>
public class SpreadAttackFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<SpreadAttackBehaviour>();
        comp.SetData((SpreadAttackData)data);
        return comp;
    }
}

/// <summary>
/// Bounce Projectile saldırısı factory.
/// </summary>
public class BounceProjectileFactory : IAttackFactory
{
    public AttackBehaviour CreateBehaviour(GameObject owner, AttackData data)
    {
        var comp = owner.AddComponent<BounceProjectileBehaviour>();
        comp.SetData((BounceProjectileData)data);
        return comp;
    }
}

