/// <summary>
/// Oyuncu E tuşuyla etkileşebileceği tüm objeler bu interface'i implemente eder.
/// PlayerInteractor tek bir noktadan en yakın IInteractable'ı çağırır.
/// Tap (kısa basış) → Interact(), Hold (uzun basış) → InteractHold().
/// </summary>
public interface IInteractable
{
    /// <summary>Etkileşim menzili (metre).</summary>
    float InteractRange { get; }

    /// <summary>Prompt'ta gösterilecek yazı (ör: "[E] Yetenek Ağacı Aç").</summary>
    string PromptText { get; }

    /// <summary>Şu an etkileşime açık mı? False ise PlayerInteractor atlar.</summary>
    bool CanInteract();

    /// <summary>Tap (kısa basış) — PlayerInteractor tarafından çağrılır.</summary>
    void Interact();

    /// <summary>Hold (uzun basış) destekliyor mu? Default: false.</summary>
    bool SupportsHold => false;

    /// <summary>Hold (uzun basış) — PlayerInteractor tarafından çağrılır.</summary>
    void InteractHold() { }
}
