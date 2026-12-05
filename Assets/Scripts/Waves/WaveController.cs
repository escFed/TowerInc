using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class WaveController : MonoBehaviour
{
    [Tooltip("El indice del prefab es el entero almacenado en QueueTF: 0 = basico.")]
    [SerializeField] private EnemyMovement[] enemyPrefabs;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Transform destination;
    [SerializeField] private PathGraphController pathGraph;
    [Tooltip("Los enemigos de cada oleada alternan entre estos nodos de origen, en orden.")]
    [FormerlySerializedAs("sourceNodesPerWave")]
    [SerializeField] private int[] sourceNodeIds = { 1, 15, 16 };
    [SerializeField] private int[] enemySequence = { 0, 0, 0, 0, 0 };
    [Tooltip("Cantidad de enemigos que aparecen juntos en cada intervalo, alternando los origenes.")]
    [SerializeField, Min(1)] private int enemiesPerGroup = 3;
    [Tooltip("Segundos entre grupos de enemigos.")]
    [SerializeField] private float spawnInterval = 1.2f;
    [SerializeField] private bool startAutomatically;

    private IQueueTDA pendingEnemies = new QueueTF();
    private HashSet<EnemyHealth> activeEnemies = new HashSet<EnemyHealth>();
    private float spawnTimer;
    private readonly Dictionary<int, List<Vector3>> waveRoutes = new Dictionary<int, List<Vector3>>();
    private int[] waveSourceNodes;
    private int spawnedCount;

    public bool IsRunning { get; private set; }
    public int PendingCount { get; private set; }
    public int ActiveCount => activeEnemies.Count;
    public int KilledCount { get; private set; }
    public int EscapedCount { get; private set; }
    public int CompletedWaves { get; private set; }
    public event Action WaveCompleted;
    public event Action<ExitReason> EnemyExited;
    public event Action<EnemyHealth, ExitReason> EnemyResolved;
    public bool HasEnemyType(int enemyType) => enemyPrefabs != null && enemyType >= 0 &&
        enemyType < enemyPrefabs.Length && enemyPrefabs[enemyType] != null;

    private void Awake()
    {
        pendingEnemies.InicializarCola();

        if (pathGraph == null)
            pathGraph = FindFirstObjectByType<PathGraphController>();
        if (pathGraph == null)
            pathGraph = gameObject.AddComponent<PathGraphController>();

        pathGraph.ConfigureEndpoints(spawnPoint, destination);
    }

    private void Start()
    {
        if (startAutomatically)
            StartWave();
    }

    public bool StartWave()
    {
        if (!isActiveAndEnabled || IsRunning)
            return false;

        if (!ValidateConfiguration())
            return false;

        if (sourceNodeIds == null || sourceNodeIds.Length == 0)
        {
            Debug.LogError("WaveController necesita al menos un nodo de origen.", this);
            return false;
        }

        // Calcula una ruta por origen antes de iniciar la oleada; cada enemigo reutiliza la suya.
        Dictionary<int, List<Vector3>> routes = new Dictionary<int, List<Vector3>>();
        foreach (int sourceNode in sourceNodeIds)
        {
            if (routes.ContainsKey(sourceNode))
                continue;

            if (pathGraph == null || !pathGraph.TryGetShortestRoute(sourceNode, out List<Vector3> route) || route.Count == 0)
            {
                Debug.LogError($"No se pudo calcular una ruta desde el nodo {sourceNode} con el Grafo y Dijkstra.", this);
                return false;
            }

            routes.Add(sourceNode, route);
        }

        waveRoutes.Clear();
        foreach (KeyValuePair<int, List<Vector3>> entry in routes)
            waveRoutes.Add(entry.Key, entry.Value);
        waveSourceNodes = (int[])sourceNodeIds.Clone();
        spawnedCount = 0;

        pendingEnemies.InicializarCola();
        foreach (int enemyType in enemySequence)
            pendingEnemies.Acolar(enemyType);

        PendingCount = enemySequence.Length;
        KilledCount = 0;
        EscapedCount = 0;
        spawnTimer = 0;
        IsRunning = true;
        return true;
    }

    public bool SetEnemyCount(int count, int enemyType = 0)
    {
        if (count <= 0 || !HasEnemyType(enemyType))
            return false;

        int[] sequence = new int[count];
        for (int index = 0; index < sequence.Length; index++)
            sequence[index] = enemyType;
        return SetEnemySequence(sequence);
    }

    public bool SetEnemySequence(IReadOnlyList<int> sequence)
    {
        if (IsRunning || sequence == null || sequence.Count == 0)
            return false;

        for (int index = 0; index < sequence.Count; index++)
        {
            if (!HasEnemyType(sequence[index]))
                return false;
        }

        enemySequence = new int[sequence.Count];
        for (int index = 0; index < sequence.Count; index++)
            enemySequence[index] = sequence[index];
        return true;
    }

    private void Update()
    {
        if (!IsRunning || pendingEnemies.ColaVacia() || Time.deltaTime <= 0f)
            return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0)
            return;

        // Todo el grupo aparece en el mismo frame; la cola conserva el orden FIFO.
        int groupSize = Mathf.Min(Mathf.Max(1, enemiesPerGroup), PendingCount);
        for (int index = 0; index < groupSize; index++)
        {
            int enemyType = pendingEnemies.Primero();
            // La cola decide el tipo; el grafo decide el origen y la ruta de cada enemigo.
            int sourceNode = waveSourceNodes[spawnedCount % waveSourceNodes.Length];
            List<Vector3> route = waveRoutes[sourceNode];
            EnemyMovement enemy = Instantiate(enemyPrefabs[enemyType], route[0], Quaternion.identity);
            enemy.SetRoute(route);
            spawnedCount++;
            EnemyHealth health = enemy.GetComponent<EnemyHealth>();
            activeEnemies.Add(health);
            health.Exited += HandleEnemyExit;
            pendingEnemies.Desacolar();
            PendingCount--;
        }
        spawnTimer = Mathf.Max(0.05f, spawnInterval);
    }

    private void HandleEnemyExit(EnemyHealth enemy, ExitReason reason)
    {
        enemy.Exited -= HandleEnemyExit;
        if (!activeEnemies.Remove(enemy))
            return;

        if (reason == ExitReason.Killed)
            KilledCount++;
        else if (reason == ExitReason.ReachedDestination)
            EscapedCount++;

        EnemyResolved?.Invoke(enemy, reason);
        EnemyExited?.Invoke(reason);

        // Cola vacia no implica oleada terminada: pueden quedar enemigos en el mapa.
        if (IsRunning && pendingEnemies.ColaVacia() && activeEnemies.Count == 0)
        {
            IsRunning = false;
            CompletedWaves++;
            WaveCompleted?.Invoke();
        }
    }

    public void StopWave()
    {
        IsRunning = false;
        pendingEnemies.InicializarCola();
        PendingCount = 0;

        foreach (EnemyHealth enemy in activeEnemies)
        {
            if (enemy == null)
                continue;

            enemy.Exited -= HandleEnemyExit;
            Destroy(enemy.gameObject);
        }

        activeEnemies.Clear();
    }

    private bool ValidateConfiguration()
    {
        if (spawnPoint == null || destination == null || enemyPrefabs == null ||
            enemySequence == null || enemySequence.Length == 0)
        {
            Debug.LogError("WaveController necesita entrada, destino, prefabs y una secuencia no vacia.", this);
            return false;
        }

        foreach (int enemyType in enemySequence)
        {
            if (enemyType < 0 || enemyType >= enemyPrefabs.Length ||
                enemyPrefabs[enemyType] == null || !enemyPrefabs[enemyType].gameObject.activeSelf)
            {
                Debug.LogError($"WaveController: tipo de enemigo invalido o prefab inactivo ({enemyType}).", this);
                return false;
            }
        }
        return true;
    }

    private void OnDestroy()
    {
        StopWave();
    }
}
