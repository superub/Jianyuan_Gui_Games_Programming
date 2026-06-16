using UnityEngine;

[DisallowMultipleComponent]
public class PlayerAudio : MonoBehaviour
{
    [Header("Clips")]
    public AudioClip runClip;
    public AudioClip attackClip;

    [Header("Volume")]
    [Range(0f, 1f)] public float runVolume = 0.45f;
    [Range(0f, 1f)] public float attackVolume = 0.85f;

    private AudioSource runSource;
    private AudioSource actionSource;
    private PlayerMovement playerMovement;

    public static PlayerAudio GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        PlayerAudio playerAudio = owner.GetComponent<PlayerAudio>();
        if (playerAudio == null)
        {
            playerAudio = owner.AddComponent<PlayerAudio>();
        }

        return playerAudio;
    }

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
        EnsureSources();
    }

    private void Update()
    {
        UpdateRunAudio();
    }

    public void PlayAttack()
    {
        EnsureSources();
        if (attackClip != null && actionSource != null)
        {
            actionSource.PlayOneShot(attackClip, attackVolume);
        }
    }

    private void UpdateRunAudio()
    {
        EnsureSources();
        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        bool shouldPlayRun = playerMovement != null
            && playerMovement.CurrentState == PlayerState.Run
            && playerMovement.IsGrounded
            && !playerMovement.IsDead;

        if (shouldPlayRun)
        {
            if (runClip != null && runSource != null && !runSource.isPlaying)
            {
                runSource.clip = runClip;
                runSource.volume = runVolume;
                runSource.loop = true;
                runSource.Play();
            }

            return;
        }

        if (runSource != null && runSource.isPlaying)
        {
            runSource.Stop();
        }
    }

    private void EnsureSources()
    {
        if (runSource == null)
        {
            runSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(runSource);
            runSource.loop = true;
        }

        if (actionSource == null)
        {
            actionSource = gameObject.AddComponent<AudioSource>();
            ConfigureSource(actionSource);
            actionSource.loop = false;
        }
    }

    private static void ConfigureSource(AudioSource source)
    {
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
    }
}
