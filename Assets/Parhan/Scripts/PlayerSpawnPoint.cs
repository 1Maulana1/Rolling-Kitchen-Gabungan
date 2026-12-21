using UnityEngine;

/// <summary>
/// Place an empty GameObject where the Player should appear after arriving from another scene,
/// give it a Spawn Id, and add this component. A portal sets <see cref="PendingSpawnId"/> before
/// loading; the matching spawn point in the new scene moves the Player there on Start.
/// If no spawn point matches, the Player keeps the position saved in the scene.
/// </summary>
public class PlayerSpawnPoint : MonoBehaviour
{
    /// <summary>Spawn Id the next loaded scene should place the Player at (null = none).</summary>
    public static string PendingSpawnId { get; set; }

    [SerializeField] private string spawnId = "HomeFoodTruck";
    [SerializeField] private string playerTag = "Player";

    public string SpawnId => spawnId;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay() => PendingSpawnId = null;

    void Start()
    {
        if (string.IsNullOrEmpty(PendingSpawnId) || PendingSpawnId != spawnId) return;

        GameObject player = GameObject.FindGameObjectWithTag(playerTag);
        if (player == null)
        {
            Debug.LogWarning($"PlayerSpawnPoint '{spawnId}': no GameObject tagged '{playerTag}' found.", this);
            return;
        }

        Vector3 target = new Vector3(transform.position.x, transform.position.y, player.transform.position.z);
        player.transform.position = target;

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = target;
            rb.linearVelocity = Vector2.zero;
        }

        PendingSpawnId = null;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.9f, 0.5f, 0.9f);
        Gizmos.DrawWireSphere(transform.position, 0.3f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 0.6f);
    }
}
