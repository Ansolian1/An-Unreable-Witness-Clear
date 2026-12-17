using System.Collections;
using UnityEngine;

public class MusicController : MonoBehaviour
{
    private const string ResourcePath = "Music/detective_ambience";
    private const float TargetVolume = 0.03f;
    private const float FadeInDuration = 2.5f;

    private static MusicController _instance;
    private AudioSource _source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance != null) return;
        var go = new GameObject("AmbientMusic");
        go.AddComponent<MusicController>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        _source = gameObject.GetComponent<AudioSource>();
        if (_source == null) _source = gameObject.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = true;
        _source.spatialBlend = 0f;
        _source.volume = 0f;
        _source.priority = 32;

        var clip = Resources.Load<AudioClip>(ResourcePath);
        if (clip == null)
        {
            Debug.LogWarning($"MusicController: не найден клип Resources/{ResourcePath}");
            return;
        }

        _source.clip = clip;
        _source.Play();
        StartCoroutine(FadeIn());
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0f;
        while (elapsed < FadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            _source.volume = Mathf.Lerp(0f, TargetVolume, elapsed / FadeInDuration);
            yield return null;
        }
        _source.volume = TargetVolume;
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }
}
