using System.Collections;
using UnityEngine;

public class WaveFX : MonoBehaviour
{
    [Header("波纹参数")]
    [SerializeField] private float waveTime = 0.35f;
    [SerializeField] private float startPoint = -0.1f;
    [SerializeField] private float endPoint = 0.5f;
    [SerializeField] private bool useUnscaledTime = true;

    private Material material;
    private static readonly int WaveDistenceFromCenter = Shader.PropertyToID("_WaveDistenceFromCenter");

    private Effect_Elements el;
    private Coroutine waveCoroutine;

    private void Awake()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
            material = sr.material;
        el = GetComponent<Effect_Elements>();
    }

    private void OnEnable()
    {
        if (material == null) return;
        if (waveCoroutine != null)
            StopCoroutine(waveCoroutine);
        waveCoroutine = StartCoroutine(Wave(startPoint, endPoint));
    }

    private void OnDisable()
    {
        if (waveCoroutine != null)
        {
            StopCoroutine(waveCoroutine);
            waveCoroutine = null;
        }
    }

    private IEnumerator Wave(float start, float end)
    {
        material.SetFloat(WaveDistenceFromCenter, start);

        float duration = Mathf.Max(0.01f, waveTime);
        float waveTimer = 0f;

        while (waveTimer < duration)
        {
            if (useUnscaledTime && Mathf.Approximately(Time.timeScale, 0f) && !CameraControl.IsPostureBreakSlowMoActive)
            {
                yield return null;
                continue;
            }

            waveTimer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

            var waveDistance = Mathf.Lerp(start, end, Mathf.Clamp01(waveTimer / duration));
            material.SetFloat(WaveDistenceFromCenter, waveDistance);
            yield return null;
        }

        material.SetFloat(WaveDistenceFromCenter, end);
        waveCoroutine = null;

        if (el != null)
            el.ReleasePool();
    }
}
