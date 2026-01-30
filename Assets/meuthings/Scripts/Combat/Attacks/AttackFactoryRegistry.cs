using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Attack factory'lerinin merkezi kaydı.
/// Yeni attack tipi eklemek için:
/// 1. AttackData subclass oluştur
/// 2. AttackBehaviour subclass oluştur
/// 3. IAttackFactory implementation oluştur
/// 4. Bu dosyadaki RegisterDefaultFactories() metoduna ekle
///
/// Open/Closed Principle: Yeni attack eklemek için PlayerAttackManager'ı değiştirmeye gerek yok.
/// </summary>
public static class AttackFactoryRegistry
{
    // Type → Factory mapping
    // ÖNEMLİ: Derived tipler önce, base tipler sonra sıralanmalı!
    private static readonly List<(Type dataType, IAttackFactory factory)> _factories = new();

    private static bool _initialized = false;

    /// <summary>
    /// Registry'yi başlat (lazy initialization).
    /// </summary>
    public static void EnsureInitialized()
    {
        if (_initialized) return;
        RegisterDefaultFactories();
        _initialized = true;
    }

    /// <summary>
    /// Varsayılan factory'leri kaydet.
    /// NOT: Inheritance hierarchy nedeniyle derived tipler önce eklenmeli!
    /// </summary>
    private static void RegisterDefaultFactories()
    {
        // ===== DERIVED TİPLER ÖNCE =====
        // ExplosiveProjectileData : ProjectileAttackData olduğu için önce!
        Register<ExplosiveProjectileData>(new ExplosiveProjectileFactory());

        // ===== BASE TİPLER SONRA =====
        Register<ProjectileAttackData>(new ProjectileAttackFactory());
        Register<OrbitingAttackData>(new OrbitingAttackFactory());
        Register<AreaDenialAttackData>(new AreaDenialAttackFactory());
        Register<NovaAttackData>(new NovaAttackFactory());
        Register<ChainAttackData>(new ChainAttackFactory());
        Register<PassiveAoEAttackData>(new PassiveAoEAttackFactory());
        Register<SpreadAttackData>(new SpreadAttackFactory());
        Register<BounceProjectileData>(new BounceProjectileFactory());
    }

    /// <summary>
    /// Yeni bir factory kaydet.
    /// </summary>
    public static void Register<TData>(IAttackFactory factory) where TData : AttackData
    {
        _factories.Add((typeof(TData), factory));
    }

    /// <summary>
    /// Belirli bir AttackData tipi için uygun factory'yi bul.
    /// Inheritance hierarchy'ye uygun şekilde en spesifik tipi döner.
    /// </summary>
    public static IAttackFactory GetFactory(AttackData data)
    {
        if (data == null) return null;

        EnsureInitialized();

        Type dataType = data.GetType();

        // Sıralı arama - ilk eşleşen döner (derived tipler önce kontrol edilir)
        foreach (var (registeredType, factory) in _factories)
        {
            if (registeredType.IsAssignableFrom(dataType))
            {
                return factory;
            }
        }

        #if UNITY_EDITOR
        Debug.LogWarning($"[AttackFactoryRegistry] Factory bulunamadı: {dataType.Name}");
        #endif

        return null;
    }

    /// <summary>
    /// Tüm kayıtlı factory'leri temizle (test için).
    /// </summary>
    public static void Clear()
    {
        _factories.Clear();
        _initialized = false;
    }

    /// <summary>
    /// Kayıtlı factory sayısını döner.
    /// </summary>
    public static int Count => _factories.Count;
}
