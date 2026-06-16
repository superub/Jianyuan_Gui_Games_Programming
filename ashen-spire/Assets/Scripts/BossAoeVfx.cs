using UnityEngine;

public class BossAoeVfx : MonoBehaviour
{
    public float lifetime = 1.6f;
    public bool destroyWhenLifetimeEnds = true;

    private float spawnTime;
    private Animator animator;

    private void OnEnable()
    {
        spawnTime = Time.time;
        EnsureAnimatorPlaying();
    }

    public void Play(float duration)
    {
        lifetime = Mathf.Max(0.05f, duration);
        spawnTime = Time.time;
        EnsureAnimatorPlaying();
    }

    private void Update()
    {
        if (!destroyWhenLifetimeEnds || lifetime <= 0f)
        {
            return;
        }

        if (Time.time >= spawnTime + lifetime)
        {
            Destroy(gameObject);
        }
    }

    private void EnsureAnimatorPlaying()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        animator.enabled = true;
        animator.Play(0, 0, 0f);
        animator.Update(0f);
    }
}
