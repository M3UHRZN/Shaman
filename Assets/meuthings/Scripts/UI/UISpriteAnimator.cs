using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI Image üzerinde sprite frame loop'u oynatır.
/// SpriteRenderer'a bağlı SpriteAnimationEntity UI'da çalışmaz — bu component onun yerine geçer.
/// Küçük popülasyon için (mana flask, vb.) merkezi tick manager'dan kaçınır.
/// </summary>
[RequireComponent(typeof(Image))]
public class UISpriteAnimator : MonoBehaviour
{
    [SerializeField] private Sprite[] _frames;
    [SerializeField, Min(1f)] private float _fps = 10f;
    [SerializeField] private bool _playOnEnable = true;

    private Image _image;
    private Coroutine _loop;

    private void Awake()
    {
        _image = GetComponent<Image>();
    }

    private void OnEnable()
    {
        if (_playOnEnable && _frames != null && _frames.Length > 0)
            _loop = StartCoroutine(PlayLoop());
    }

    private void OnDisable()
    {
        if (_loop != null)
        {
            StopCoroutine(_loop);
            _loop = null;
        }
    }

    private IEnumerator PlayLoop()
    {
        int i = 0;
        var wait = new WaitForSeconds(1f / _fps);
        while (true)
        {
            _image.sprite = _frames[i];
            i = (i + 1) % _frames.Length;
            yield return wait;
        }
    }

    public void SetFrames(Sprite[] frames)
    {
        _frames = frames;
    }
}
