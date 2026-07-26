namespace Shaman.FusionCore
{
    /// <summary>
    /// Ötüken kubbesinin saf HP / yıkım / respawn durumu (Unity'den bağımsız, testli).
    /// AkAnaShieldState ile aynı desen: MonoBehaviour yalnız görsel/collider'ı sürer,
    /// karar mantığı burada.
    /// </summary>
    public struct OtukenDomeState
    {
        private float _maxHP;
        private float _currentHP;
        private bool _isUp;
        private float _respawnAt;

        public float CurrentHP => _currentHP;
        public float MaxHP => _maxHP;
        public bool IsUp => _isUp;

        public void Reset(float maxHP)
        {
            _maxHP = maxHP > 0f ? maxHP : 0f;
            _currentHP = _maxHP;
            _isUp = _maxHP > 0f;
            _respawnAt = float.PositiveInfinity;
        }

        /// <summary>Kubbe ayaktayken hasar uygular. Bu vuruşla YIKILDIYSA true döner.</summary>
        public bool TakeDamage(float amount, float now, float respawnDelay)
        {
            if (!_isUp || amount <= 0f) return false;
            _currentHP -= amount;
            if (_currentHP > 0f) return false;

            _currentHP = 0f;
            _isUp = false;
            _respawnAt = now + (respawnDelay > 0f ? respawnDelay : 0f);
            return true;
        }

        /// <summary>Yıkık kubbenin respawn zamanı geldiyse tam HP ile kaldırır. Bu tick'te DOĞDUYSA true döner.</summary>
        public bool Tick(float now)
        {
            if (_isUp || _maxHP <= 0f || now < _respawnAt) return false;
            _currentHP = _maxHP;
            _isUp = true;
            _respawnAt = float.PositiveInfinity;
            return true;
        }
    }
}
