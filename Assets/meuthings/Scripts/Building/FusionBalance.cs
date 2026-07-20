/// <summary>
/// Totem stack balans placeholder'ları (FUSION_DESIGN §4, §11).
/// TÜM sayılar playtest ile ayarlanacak — Faz 9 balans passı bu dosyadan tarar.
/// </summary>
public static class FusionBalance
{
    public const float HEIGHT2_DAMAGE_MULT = 1.2f;
    public const float HEIGHT3_DAMAGE_MULT = 1.4f;
    public const float HEIGHT2_COST_MULT = 1.5f;
    public const float HEIGHT3_COST_MULT = 2.0f;

    /// <summary>Kat hasar çarpanı — kimlikten bağımsız, stack yüksekliğine göre (§4).</summary>
    public static float DamageHeightMultiplier(int stackHeight)
    {
        if (stackHeight >= 3) return HEIGHT3_DAMAGE_MULT;
        if (stackHeight == 2) return HEIGHT2_DAMAGE_MULT;
        return 1f;
    }

    /// <summary>Kat ekleme maliyet çarpanı — oluşacak yeni yüksekliğe göre (§11).</summary>
    public static float LayerCostMultiplier(int resultingHeight)
    {
        if (resultingHeight >= 3) return HEIGHT3_COST_MULT;
        if (resultingHeight == 2) return HEIGHT2_COST_MULT;
        return 1f;
    }
}
