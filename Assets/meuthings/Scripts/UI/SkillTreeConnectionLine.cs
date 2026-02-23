using UnityEngine;
using UnityEngine.UI;

public class SkillTreeConnectionLine : MonoBehaviour
{
    [SerializeField] private Image _lineImage;

    public void SetState(bool unlocked)
    {
        if (_lineImage == null) return;
        _lineImage.color = unlocked ? Color.green : Color.gray;
    }
}
