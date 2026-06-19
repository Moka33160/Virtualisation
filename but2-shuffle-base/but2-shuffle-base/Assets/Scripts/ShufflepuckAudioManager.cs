using UnityEngine;

public class ShufflepuckAudioManager : MonoBehaviour
{
    public static ShufflepuckAudioManager Instance { get; private set; }

    [SerializeField] private float ambienceVolume = 0.22f;
    [SerializeField] private float sfxVolume = 0.85f;

    private AudioSource ambienceSource;
    private AudioSource sfxSource;
    private AudioClip ambienceClip;
    private AudioClip puckHitClip;
    private AudioClip paddleHitClip;
    private AudioClip wallHitClip;
    private AudioClip uiSelectClip;
    private AudioClip pointScoreClip;
    private AudioClip victoryClip;
    private AudioClip defeatClip;
    private float lastCollisionTime;

    public static ShufflepuckAudioManager EnsureInstance()
    {
        if (Instance != null)
            return Instance;

        GameObject audioObject = new GameObject("ShufflepuckAudioManager");
        Instance = audioObject.AddComponent<ShufflepuckAudioManager>();
        return Instance;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadClips();
        CreateSources();
    }

    public void PlayAmbience()
    {
        if (ambienceSource == null || ambienceClip == null)
            return;

        if (ambienceSource.isPlaying)
            return;

        ambienceSource.clip = ambienceClip;
        ambienceSource.loop = true;
        ambienceSource.volume = ambienceVolume;
        ambienceSource.Play();
    }

    public void PlayMenuSelect()
    {
        PlaySfx(uiSelectClip, 0.65f, 1f);
    }

    public void PlayPoint()
    {
        PlaySfx(pointScoreClip, 0.78f, 1f);
    }

    public void PlayServe()
    {
        PlaySfx(puckHitClip, 0.42f, 1.18f);
    }

    public void PlayVictory()
    {
        PlaySfx(victoryClip, 0.95f, 1f);
    }

    public void PlayDefeat()
    {
        PlaySfx(defeatClip, 0.9f, 1f);
    }

    public void PlayCollision(Collision collision)
    {
        if (Time.time - lastCollisionTime < 0.045f)
            return;

        lastCollisionTime = Time.time;
        string otherName = collision.gameObject.name.ToLowerInvariant();
        float impact = Mathf.Clamp01(collision.relativeVelocity.magnitude / 10f);
        float pitch = Random.Range(0.92f, 1.08f) + impact * 0.12f;

        if (otherName.Contains("raquette") || otherName.Contains("paddle"))
        {
            PlaySfx(paddleHitClip, Mathf.Lerp(0.55f, 1f, impact), pitch);
            return;
        }

        if (otherName.Contains("wall") || otherName.Contains("mur") || IsWallMaterial(collision))
        {
            PlaySfx(wallHitClip, Mathf.Lerp(0.45f, 0.9f, impact), pitch);
            return;
        }

        PlaySfx(puckHitClip, Mathf.Lerp(0.35f, 0.75f, impact), pitch);
    }

    private void LoadClips()
    {
        ambienceClip = Resources.Load<AudioClip>("ShufflepuckAudio/ambience_loop");
        puckHitClip = Resources.Load<AudioClip>("ShufflepuckAudio/puck_hit");
        paddleHitClip = Resources.Load<AudioClip>("ShufflepuckAudio/paddle_hit");
        wallHitClip = Resources.Load<AudioClip>("ShufflepuckAudio/wall_hit");
        uiSelectClip = Resources.Load<AudioClip>("ShufflepuckAudio/ui_select");
        pointScoreClip = Resources.Load<AudioClip>("ShufflepuckAudio/point_score");
        victoryClip = Resources.Load<AudioClip>("ShufflepuckAudio/victory");
        defeatClip = Resources.Load<AudioClip>("ShufflepuckAudio/defeat");
    }

    private void CreateSources()
    {
        ambienceSource = gameObject.AddComponent<AudioSource>();
        ambienceSource.playOnAwake = false;
        ambienceSource.spatialBlend = 0f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
    }

    private void PlaySfx(AudioClip clip, float volumeScale, float pitch)
    {
        if (sfxSource == null || clip == null)
            return;

        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    private bool IsWallMaterial(Collision collision)
    {
        Renderer renderer = collision.gameObject.GetComponent<Renderer>();
        if (renderer == null || renderer.sharedMaterial == null)
            return false;

        return renderer.sharedMaterial.name.ToLowerInvariant().Contains("wall");
    }
}
