namespace Shaman.FusionCore
{
    public struct AkAnaShieldState
    {
        private int _capacity;
        private int _remaining;
        private float _rechargeDuration;
        private float _rechargeAt;

        public int Remaining => _remaining;
        public bool IsAvailable => _remaining > 0;

        public void Reset(int capacity, float rechargeDuration)
        {
            _capacity = capacity > 0 ? capacity : 0;
            _remaining = _capacity;
            _rechargeDuration = rechargeDuration > 0f ? rechargeDuration : 0f;
            _rechargeAt = float.PositiveInfinity;
        }

        public void Refresh(float now)
        {
            if (_remaining > 0 || now < _rechargeAt) return;
            _remaining = _capacity;
            _rechargeAt = float.PositiveInfinity;
        }

        public bool TryAbsorb(float now)
        {
            Refresh(now);
            if (_remaining <= 0) return false;
            _remaining--;
            if (_remaining == 0) _rechargeAt = now + _rechargeDuration;
            return true;
        }
    }
}
