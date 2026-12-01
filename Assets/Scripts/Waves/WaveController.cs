using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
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
    [SerializeField] private float spawnInterval = 1.2f;
    [SerializeField] private bool startAutomatically;
    [Header("Muro temporal (prueba)")]
    [SerializeField] private Camera worldCamera;
    [SerializeField, Min(0.1f)] private float wallClickDistance = 0.6f;

    private IQueueTDA pendingEnemies = new QueueTF();
    private HashSet<EnemyHealth> activeEnemies = new HashSet<EnemyHealth>();
    private float spawnTimer;
    private readonly Dictionary<int, List<Vector3>> waveRoutes = new Dictionary<int, List<Vector3>>();
    private int[] waveSourceNodes;
    private int spawnedCount;
    private bool wallPlacementArmed;
    private LineRenderer temporaryWallVisual;

    public bool IsRunning { get; private set; }
    public int PendingCount { get; private set; }
    public int ActiveCount => activeEnemies.Count;
    public int KilledCount { get; private set; }
    public int EscapedCount { get; private set; }
    public int CompletedWaves { get; private set; }
    public event Action WaveCompleted;
    public event Action<ExitReason> EnemyExited;

    private void Awake()
    {
        if (worldCamera == null)
            worldCamera = Camera.main;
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
        if (IsRunning || count <= 0 || enemyPrefabs == null ||
            enemyType < 0 || enemyType >= enemyPrefabs.Length || enemyPrefabs[enemyType] == null)
        {
            return false;
        }

        enemySequence = new int[count];
        for (int index = 0; index < enemySequence.Length; index++)
            enemySequence[index] = enemyType;
        return true;
    }

    private void Update()
    {
        HandleTemporaryWallInput();
        if (!IsRunning || pendingEnemies.ColaVacia())
            return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0)
            return;

        // Leer primero, crear ese tipo y quitarlo de la cola: orden FIFO.
        int enemyType = pendingEnemies.Primero();
        // La cola decide que enemigo sale; el grafo decide desde donde sale y por donde avanza.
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
        spawnTimer = Mathf.Max(0.05f, spawnInterval);
    }

    private void HandleTemporaryWallInput()
    {
        if (!IsRunning || pathGraph == null || Keyboard.current == null || Mouse.current == null)
            return;

        if (Keyboard.current.bKey.wasPressedThisFrame)
        {
            wallPlacementArmed = !wallPlacementArmed;
            Debug.Log(wallPlacementArmed ? "[MURO] Activo: haz clic cerca de una conexion." : "[MURO] Desactivado.", this);
        }
        if (!wallPlacementArmed || !Mouse.current.leftButton.wasPressedThisFrame || worldCamera == null)
            return;

        Vector3 click = worldCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        click.z = 0f;
        if (!pathGraph.TryFindNearestEdge(click, wallClickDistance, out int first, out int second) ||
            !pathGraph.TryBlockEdge(first, second))
        {
            Debug.Log("[MURO] No se pudo cerrar ese tramo; verifica la distancia y que quede una ruta a la Base.", this);
            return;
        }

        wallPlacementArmed = false;
        ShowTemporaryWall(first, second);
        RecalculateActiveEnemyRoutes();
        RecalculateRoutesForPendingEnemies();
        Debug.Log($"[MURO] Conexion {first}-{second} bloqueada; rutas recalculadas hasta el fin de la oleada.", this);
    }

    private void ShowTemporaryWall(int first, int second)
    {
        if (temporaryWallVisual != null)
            Destroy(temporaryWallVisual.gameObject);
        GameObject wall = new GameObject("Muro temporal de ruta");
        temporaryWallVisual = wall.AddComponent<LineRenderer>();
        temporaryWallVisual.positionCount = 2;
        temporaryWallVisual.startWidth = 0.22f;
        temporaryWallVisual.endWidth = 0.22f;
        temporaryWallVisual.material = new Material(Shader.Find("Sprites/Default"));
        temporaryWallVisual.startColor = Color.red;
        temporaryWallVisual.endColor = Color.red;
        temporaryWallVisual.sortingOrder = 20;
        temporaryWallVisual.SetPosition(0, pathGraph.GetNodePosition(first));
        temporaryWallVisual.SetPosition(1, pathGraph.GetNodePosition(second));
    }

    private void RecalculateActiveEnemyRoutes()
    {
        foreach (EnemyHealth health in activeEnemies)
        {
            if (health == null)
                continue;
            EnemyMovement movement = health.GetComponent<EnemyMovement>();
            if (movement != null && pathGraph.TryGetRouteFromPosition(movement.transform.position, out List<Vector3> route))
                movement.ReplaceRoute(route);
        }
    }

    private void RecalculateRoutesForPendingEnemies()
    {
        if (waveSourceNodes == null)
            return;
        foreach (int sourceNode in waveSourceNodes)
        {
            if (pathGraph.TryGetShortestRoute(sourceNode, out List<Vector3> route))
                waveRoutes[sourceNode] = route;
        }
    }

    private void ClearTemporaryWall()
    {
        pathGraph?.UnblockAllEdges();
        if (temporaryWallVisual != null)
            Destroy(temporaryWallVisual.gameObject);
        temporaryWallVisual = null;
        wallPlacementArmed = false;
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

        EnemyExited?.Invoke(reason);

        // Cola vacia no implica oleada terminada: pueden quedar enemigos en el mapa.
        if (IsRunning && pendingEnemies.ColaVacia() && activeEnemies.Count == 0)
        {
            IsRunning = false;
            ClearTemporaryWall();
            CompletedWaves++;
            WaveCompleted?.Invoke();
        }
    }

    public void StopWave()
    {
        IsRunning = false;
        ClearTemporaryWall();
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
