/// <summary>
/// Kulenin efektif kimliğinden gelen geçici çarpan katkısı (Bozkurt çılgınlığı,
/// Kam ritual buff'ı, Faz 7-8 kimlikleri).
///
/// Uygulayan component Tower'a YAZMAZ — yalnız kendi katkısını sunar; Tower
/// kayıtlı tüm katkıları çarpar. Böylece iki kimlik aynı kulede bulunsa bile
/// birbirini ezemez.
///
/// 1f = etkisiz. CooldownMultiplier küçüldükçe kule hızlanır.
/// </summary>
public interface ITowerIdentityModifier
{
    float DamageMultiplier { get; }
    float CooldownMultiplier { get; }
}
