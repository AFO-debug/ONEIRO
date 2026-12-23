using UnityEngine;
using UnityEngine.SceneManagement;

// Oleadas sin fin: cada una trae una estatua más que la anterior.
public class Waves : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private int firstWave = 3;
    [SerializeField] private int maxAtOnce = 9;
    [SerializeField] private float pause = 2.5f;

    private int pending;
    private float nextSpawn;
    private float nextWaveAt;

    public int Number { get; private set; }
    public int Left => pending + Enemy.All.Count;
    public float WaveTime { get; private set; } = -10f;

    void Start() => nextWaveAt = Time.time + 1.5f;

    void Update()
    {
        if (player.IsDead)
        {
            if (CombatCamera.Playing && Input.GetKeyDown(KeyCode.R)) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }
        if (player.Finisher.IsActive) return;

        if (Left == 0)
        {
            if (nextWaveAt < 0f)
            {
                nextWaveAt = Time.time + pause;
                player.Heal(20f);
            }
            if (Time.time < nextWaveAt) return;
            Number++;
            WaveTime = Time.unscaledTime;
            pending = Mathf.Min(firstWave + Number - 1, 20);
            nextWaveAt = -1f;
        }

        if (pending > 0 && Enemy.All.Count < maxAtOnce && Time.time >= nextSpawn)
        {
            pending--;
            nextSpawn = Time.time + 0.45f;
            Spawn();
        }
    }

    private void Spawn()
    {
        // Alrededor del jugador, lejos y dentro del claro
        Vector3 place = Vector3.zero;
        for (int i = 0; i < 12; i++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            place = Arena.Clamp(Arena.Flat(player.transform.position) + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * Random.Range(9f, 13f), Arena.Radius - 2f);
            if (Arena.Flat(place - player.transform.position).magnitude > 7f) break;
        }
        Instantiate(enemyPrefab, place, Quaternion.identity).Appear(player);
    }
}
