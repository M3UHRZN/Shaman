public readonly struct TowerIdentityPreview
{
    public TowerData EffectiveData { get; }
    public bool IsStar { get; }
    public bool HasDormantStar { get; }

    public TowerIdentityPreview(TowerData effectiveData, bool isStar, bool hasDormantStar)
    {
        EffectiveData = effectiveData;
        IsStar = isStar;
        HasDormantStar = hasDormantStar;
    }
}
