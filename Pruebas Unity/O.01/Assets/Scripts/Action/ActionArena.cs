using System.Collections.Generic;
using UnityEngine;

// La prueba de combate: aparece una espinada; desde la tercera ronda, dos.
// Lo que decides con cada una cambia a las siguientes:
// - rematar te devuelve mucha existencia, pero las siguientes vienen más fuertes;
// - acompañar te devuelve poca, y las siguientes vienen más débiles.
// (En el juego completo, eso le pasará al Remanente.)
public class ActionArena : MonoBehaviour
{
    private const int MinGrudge = -2;
    private const int MaxGrudge = 5;

    [SerializeField] private Vector3[] spawnPoints = { new Vector3(-3f, 1.2f, 2f) };
    [SerializeField] private float firstDelay = 6f;
    [SerializeField] private float nextDelay = 4f;
    [SerializeField] private int thornCount = 16;
    [SerializeField] private float finishExistence = 35f;
    [SerializeField] private float accompanyExistence = 12f;

    private readonly List<ThornGuardian> alive = new List<ThornGuardian>();
    private Existence existence;
    private ActionMovement movement;
    private Vector3 startPosition;
    private Quaternion startRotation;
    private float spawnTimer;
    private int round;
    private int grudge;

    void Start()
    {
        GameObject player = GameObject.FindWithTag("Player");
        existence = player != null ? player.GetComponent<Existence>() : null;
        movement = player != null ? player.GetComponent<ActionMovement>() : null;
        if (existence == null || movement == null)
        {
            Debug.LogWarning("ActionArena necesita un Player con Existence y ActionMovement");
            enabled = false;
            return;
        }
        startPosition = player.transform.position;
        startRotation = player.transform.rotation;
        spawnTimer = firstDelay;
        existence.Faded += OnFaded;
    }

    void OnDestroy()
    {
        if (existence != null) existence.Faded -= OnFaded;
    }

    void Update()
    {
        if (alive.Count > 0) return;
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f) SpawnRound();
    }

    private void SpawnRound()
    {
        round++;
        int count = Mathf.Min(round >= 3 ? 2 : 1, spawnPoints.Length);

        // Aparecen lo más lejos posible de ti
        List<Vector3> points = new List<Vector3>(spawnPoints);
        points.Sort((a, b) => Distance(b).CompareTo(Distance(a)));
        for (int i = 0; i < count; i++)
        {
            ThornGuardian guardian = ThornGuardian.Create(points[i], thornCount + grudge * 3, 1f + grudge * 0.06f);
            guardian.Resolved += OnResolved;
            alive.Add(guardian);
            PetalBurst.Spawn(points[i], new Color(0.3f, 0.05f, 0.1f), 18);
        }
        if (round == 1) GameHUD.ShowMessage("Algo cubierto de espinas despierta. Su escudo cede en el pulso.");
    }

    private float Distance(Vector3 point) => Vector3.Distance(point, movement.transform.position);

    private void OnResolved(ThornGuardian guardian, bool accompanied)
    {
        alive.Remove(guardian);
        grudge = Mathf.Clamp(grudge + (accompanied ? -1 : 1), MinGrudge, MaxGrudge);
        existence.Gain(accompanied ? accompanyExistence : finishExistence);
        spawnTimer = nextDelay;
        GameHUD.ShowMessage(accompanied
            ? "Te quedaste con ella hasta que dejó de temblar. Las demás lo sienten."
            : "Lo que era suyo ahora es tuyo. Las demás lo sienten.");
    }

    // Nunca llegaste a existir: siguiente iteración, desde el principio
    private void OnFaded()
    {
        foreach (ThornGuardian guardian in alive)
        {
            if (guardian != null) Destroy(guardian.gameObject);
        }
        alive.Clear();
        round = 0;
        grudge = 0;
        spawnTimer = nextDelay;
        movement.Teleport(startPosition, startRotation);
        existence.Restart();
        GameHUD.ShowMessage($"Nunca llegaste a existir. exp {Existence.IterationName}");
    }
}
