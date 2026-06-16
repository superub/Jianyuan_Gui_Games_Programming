using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class CharacterLayerCollisionSetup : MonoBehaviour
{
    [SerializeField] private string playerLayerName = "Player";
    [SerializeField] private string enemyLayerName = "Enemy";
    [SerializeField] private bool applyPlayerLayerToChildren = true;
    [SerializeField] private bool ignoreEnemyEnemyCollision = true;

    private void Reset()
    {
        ApplySettings();
    }

    private void Awake()
    {
        ApplySettings();
    }

    private void OnEnable()
    {
        ApplySettings();
    }

    private void ApplySettings()
    {
        int playerLayer = LayerMask.NameToLayer(playerLayerName);
        int enemyLayer = LayerMask.NameToLayer(enemyLayerName);
        if (playerLayer < 0 || enemyLayer < 0)
        {
            return;
        }

        SetLayer(gameObject, playerLayer, applyPlayerLayerToChildren);
        Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);
        Physics2D.IgnoreLayerCollision(enemyLayer, enemyLayer, ignoreEnemyEnemyCollision);
    }

    private static void SetLayer(GameObject target, int layer, bool includeChildren)
    {
        if (target == null)
        {
            return;
        }

        target.layer = layer;
        if (!includeChildren)
        {
            return;
        }

        foreach (Transform child in target.transform)
        {
            SetLayer(child.gameObject, layer, true);
        }
    }
}
