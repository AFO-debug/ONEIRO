using UnityEngine;

// Una estatua que gira despacio para mirarte cuando pasas cerca,
// y vuelve a su lugar cuando te alejas. Nunca se la ve moverse rápido.
public class WatchPlayer : MonoBehaviour
{
    [SerializeField] private float range = 12f;
    [SerializeField] private float turnSpeed = 25f; // Grados por segundo

    private Quaternion rest;
    private Transform player;

    void Start()
    {
        rest = transform.rotation;
    }

    void Update()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found == null) return;
            player = found.transform;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        Quaternion target = toPlayer.sqrMagnitude < range * range && toPlayer.sqrMagnitude > 0.01f
            ? Quaternion.LookRotation(toPlayer)
            : rest;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
    }
}
