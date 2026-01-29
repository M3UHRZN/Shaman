using UnityEngine;

/// <summary>
/// Player attack upgrade sistemini test etmek için geliştirici aracı.
/// T tuşuna basarak upgrade test edebilirsin.
/// </summary>
public class PlayerAttackUpgradeTester : MonoBehaviour
{
    [Header("Test Upgrades")]
    [SerializeField] private PlayerAttackUpgradeData testDamageUpgrade;
    [SerializeField] private PlayerAttackUpgradeData testRangeUpgrade;
    [SerializeField] private PlayerAttackUpgradeData testPierceUpgrade;
    [SerializeField] private PlayerAttackUpgradeData testSplashUpgrade;

    private void Update()
    {
        // T tuşu: Damage upgrade
        if (Input.GetKeyDown(KeyCode.T) && testDamageUpgrade != null)
        {
            TestUpgrade(testDamageUpgrade, "Damage");
        }

        // Y tuşu: Range upgrade
        if (Input.GetKeyDown(KeyCode.Y) && testRangeUpgrade != null)
        {
            TestUpgrade(testRangeUpgrade, "Range");
        }

        // U tuşu: Pierce unlock
        if (Input.GetKeyDown(KeyCode.U) && testPierceUpgrade != null)
        {
            TestUpgrade(testPierceUpgrade, "Pierce");
        }

        // I tuşu: Splash unlock
        if (Input.GetKeyDown(KeyCode.I) && testSplashUpgrade != null)
        {
            TestUpgrade(testSplashUpgrade, "Splash");
        }

        // P tuşu: Player stats göster
        if (Input.GetKeyDown(KeyCode.P))
        {
            ShowPlayerStats();
        }
    }

    private void TestUpgrade(PlayerAttackUpgradeData upgrade, string name)
    {
        if (PlayerAttackManager.Instance == null)
        {
            Debug.LogError("PlayerAttackManager.Instance null!");
            return;
        }

        Debug.Log($"<color=yellow>===== TEST: {name} Upgrade =====</color>");
        Debug.Log($"<color=white>Önceki Stats:</color>");
        LogCurrentStats();

        PlayerAttackManager.Instance.ApplyGlobalUpgrade(upgrade);

        Debug.Log($"<color=lime>Sonraki Stats:</color>");
        LogCurrentStats();
        Debug.Log($"<color=yellow>================================</color>");
    }

    private void LogCurrentStats()
    {
        if (PlayerAttackManager.Instance == null) return;

        Debug.Log($"  Damage Multiplier: {PlayerAttackManager.Instance.GlobalDamageMultiplier:F2}x");
        Debug.Log($"  Cooldown Multiplier: {PlayerAttackManager.Instance.GlobalCooldownMultiplier:F2}x");
        Debug.Log($"  Range Bonus: +{PlayerAttackManager.Instance.GlobalRangeBonus:F1}");
        Debug.Log($"  Projectile Bonus: +{PlayerAttackManager.Instance.GlobalProjectileBonus}");
        Debug.Log($"  Has Pierce: {PlayerAttackManager.Instance.HasPierce} (Count: {PlayerAttackManager.Instance.PierceCount})");
        Debug.Log($"  Has Splash: {PlayerAttackManager.Instance.HasSplash} (Radius: {PlayerAttackManager.Instance.SplashRadius})");
        Debug.Log($"  Has Chain: {PlayerAttackManager.Instance.HasChain} (Count: {PlayerAttackManager.Instance.ChainCount})");
    }

    private void ShowPlayerStats()
    {
        Debug.Log($"<color=cyan>===== PLAYER ATTACK STATS =====</color>");
        LogCurrentStats();
        Debug.Log($"<color=cyan>================================</color>");
    }
}
