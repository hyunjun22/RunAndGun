using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public sealed class GameAudio : MonoBehaviour
{
    const string MasterVolumeKey = "Audio.MasterVolume";

    [SerializeField] AudioClip pistolShot;
    [SerializeField] AudioClip playerHit;
    [SerializeField] AudioClip enemyDeath;
    [SerializeField] AudioClip stageClear;
    [SerializeField] AudioClip weaponUpgrade;

    static GameAudio instance;
    AudioSource source;
    float nextEnemyDeathTime;

    public static float MasterVolume => AudioListener.volume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1f));
        var prefab = Resources.Load<GameObject>("GameAudio");
        if (prefab != null)
            DontDestroyOnLoad(Instantiate(prefab));
    }

    public static void SetMasterVolume(float volume)
    {
        AudioListener.volume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(MasterVolumeKey, AudioListener.volume);
    }

    void Awake()
    {
        instance = this;
        source = GetComponent<AudioSource>();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public static void PlayGunshot(AudioClip weaponShot)
    {
        if (instance != null)
            instance.Play(weaponShot != null ? weaponShot : instance.pistolShot, .48f);
    }

    public static void PlayPlayerHit()
    {
        if (instance != null)
            instance.Play(instance.playerHit, .72f);
    }

    public static void PlayEnemyDeath()
    {
        if (instance == null || Time.unscaledTime < instance.nextEnemyDeathTime)
            return;

        // An explosion can retire several enemies in the same frame.
        instance.nextEnemyDeathTime = Time.unscaledTime + .06f;
        instance.Play(instance.enemyDeath, .6f);
    }

    public static void PlayStageClear()
    {
        if (instance != null)
            instance.Play(instance.stageClear, .9f);
    }

    public static void PlayWeaponUpgrade()
    {
        if (instance != null)
            instance.Play(instance.weaponUpgrade, .85f);
    }

    void Play(AudioClip clip, float volume)
    {
        if (clip != null)
            source.PlayOneShot(clip, volume);
    }
}
