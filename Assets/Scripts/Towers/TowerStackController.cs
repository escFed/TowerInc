using System;
using System.Collections.Generic;
using UnityEngine;

// Inventario LIFO de torretas: el ultimo elemento agregado es siempre el tope
// y, por lo tanto, la proxima torreta que el jugador puede colocar.
public class TowerStackController : MonoBehaviour
{
    // Pila TDA: cada entero representa el indice de un tipo de torre en TowerPlacement.
    private readonly IStackTDA availableTowers = new StackTF();
    // Cada entrada conserva junta la referencia de la torre y su tipo. La pila
    // generica mantiene el historial LIFO sin depender de una lista paralela.
    private readonly StackTF<PlacementRecord> placementHistory =
        new StackTF<PlacementRecord>();
    private int[] placedTowerCounts = new int[0];

    private readonly struct PlacementRecord
    {
        public PlacementRecord(TowerController tower, int towerType)
        {
            Tower = tower;
            TowerType = towerType;
        }

        public TowerController Tower { get; }
        public int TowerType { get; }
    }

    // Cantidad actual de elementos almacenados en la pila.
    public int AvailableCount { get; private set; }
    // Indica si es seguro consultar o desapilar el tope.
    public bool HasTowers => !availableTowers.PilaVacia();
    public int PlacedTowerCount => placementHistory.Cantidad;
    public bool CanUndo => !placementHistory.PilaVacia();
    public bool UsesRandomWaveStack { get; private set; }
    public int NextTowerType => availableTowers.PilaVacia() ? -1 : availableTowers.Tope();

    public event Action<int> TowerCountChanged;

    // PILA EN PANTALLA: consulta los proximos tipos y restaura la pila en el mismo orden.
    public string GetTopPreview(int maxItems)
    {
        List<int> topFirst = new List<int>();
        while (!availableTowers.PilaVacia())
        {
            topFirst.Add(availableTowers.Tope());
            availableTowers.Desapilar();
        }

        for (int index = topFirst.Count - 1; index >= 0; index--)
            availableTowers.Apilar(topFirst[index]);

        int previewCount = Mathf.Min(Mathf.Max(0, maxItems), topFirst.Count);
        List<string> labels = new List<string>();
        for (int index = 0; index < previewCount; index++)
            labels.Add(GetTowerTypeName(topFirst[index]));
        if (topFirst.Count > previewCount)
            labels.Add("...");
        return labels.Count == 0 ? "vacía" : string.Join(" → ", labels);
    }

    // INICIO DE RONDA: arma y mezcla el inventario disponible; el ultimo Apilar queda en el tope.
    public void PrepareRandomWaveStack(int[] towerCounts)
    {
        availableTowers.InicializarPila();
        AvailableCount = 0;
        List<int> types = new List<int>();
        if (towerCounts != null)
        {
            for (int type = 0; type < towerCounts.Length; type++)
                for (int count = 0; count < Mathf.Max(0, towerCounts[type]); count++)
                    types.Add(type);
        }

        // Baraja la lista al cargar la ronda; una vez apilada, solo se consulta y saca el tope.
        for (int i = types.Count - 1; i > 0; i--)
        {
            int swapIndex = UnityEngine.Random.Range(0, i + 1);
            (types[i], types[swapIndex]) = (types[swapIndex], types[i]);
        }
        foreach (int type in types)
            availableTowers.Apilar(type);

        AvailableCount = types.Count;
        UsesRandomWaveStack = true;
        TowerCountChanged?.Invoke(PlacedTowerCount);
        List<string> orderFromTop = new List<string>();
        for (int index = types.Count - 1; index >= 0; index--)
            orderFromTop.Add(GetTowerTypeName(types[index]));
        string topFirstOrder = orderFromTop.Count == 0 ? "vacía" : string.Join(" -> ", orderFromTop);
        Debug.Log($"[PILA] Ronda preparada. De arriba hacia abajo: {topFirstOrder}.", this);
    }

    private void Awake()
    {
        // La pila comienza vacia antes de cargar las torretas iniciales.
        availableTowers.InicializarPila();
        placementHistory.InicializarPila();
        Debug.Log("[PILA] InicializarPila: pila vacia.", this);

        // GameManager carga la pila aleatoria al preparar la primera ronda.
    }

    // Adapta el controlador anterior al sistema de colocacion actual sin
    // cambiar la implementacion ni el comportamiento LIFO de StackTF.
    public void ConfigureTowerTypes(int towerTypeCount)
    {
        int safeCount = Mathf.Max(0, towerTypeCount);
        if (placedTowerCounts.Length == safeCount)
            return;

        int[] resizedCounts = new int[safeCount];
        int copiedCount = Mathf.Min(placedTowerCounts.Length, resizedCounts.Length);
        for (int index = 0; index < copiedCount; index++)
            resizedCounts[index] = placedTowerCounts[index];

        placedTowerCounts = resizedCounts;
    }

    public int GetPlacedTowerCount(int towerType)
    {
        if (towerType < 0 || towerType >= placedTowerCounts.Length)
            return 0;

        return placedTowerCounts[towerType];
    }

    public bool RegisterPlacement(TowerController tower, int towerType)
    {
        if (tower == null || towerType < 0 || towerType >= placedTowerCounts.Length ||
            (UsesRandomWaveStack && (availableTowers.PilaVacia() || availableTowers.Tope() != towerType)))
            return false;

        if (UsesRandomWaveStack)
        {
            // COLOCACION VALIDA: recien aca se desapila; los intentos invalidos no consumen torres.
            availableTowers.Desapilar();
            AvailableCount--;
            Debug.Log($"[PILA] Sale del tope: {GetTowerTypeName(towerType)}. Quedan {AvailableCount}." +
                      (HasTowers ? $" Ahora toca: {GetTowerTypeName(availableTowers.Tope())}." : " La pila quedó vacía."), this);
        }
        placementHistory.Apilar(new PlacementRecord(tower, towerType));
        placedTowerCounts[towerType]++;
        TowerCountChanged?.Invoke(PlacedTowerCount);
        return true;
    }

    public bool TryPopLastPlacement(out TowerController tower, out int towerType)
    {
        tower = null;
        towerType = -1;
        if (!CanUndo)
            return false;

        PlacementRecord placement = placementHistory.Tope();
        placementHistory.Desapilar();
        tower = placement.Tower;
        towerType = placement.TowerType;

        if (UsesRandomWaveStack)
        {
            availableTowers.Apilar(towerType);
            AvailableCount++;
        }

        if (towerType >= 0 && towerType < placedTowerCounts.Length)
            placedTowerCounts[towerType] = Mathf.Max(0, placedTowerCounts[towerType] - 1);

        TowerCountChanged?.Invoke(PlacedTowerCount);
        return true;
    }

    public TowerController FindPlacedTowerNear(Vector2 position, float radius)
    {
        TowerController nearest = null;
        float nearestDistanceSquared = radius * radius;
        StackTF<PlacementRecord> temporary = new StackTF<PlacementRecord>();

        while (!placementHistory.PilaVacia())
        {
            PlacementRecord record = placementHistory.Tope();
            placementHistory.Desapilar();
            temporary.Apilar(record);

            if (record.Tower == null)
                continue;

            float distanceSquared = ((Vector2)record.Tower.transform.position - position).sqrMagnitude;
            if (distanceSquared <= nearestDistanceSquared)
            {
                nearest = record.Tower;
                nearestDistanceSquared = distanceSquared;
            }
        }

        while (!temporary.PilaVacia())
        {
            placementHistory.Apilar(temporary.Tope());
            temporary.Desapilar();
        }

        return nearest;
    }

    public bool TryRemovePlacement(TowerController tower)
    {
        if (tower == null)
            return false;

        StackTF<PlacementRecord> temporary = new StackTF<PlacementRecord>();
        int removedType = -1;
        while (!placementHistory.PilaVacia())
        {
            PlacementRecord record = placementHistory.Tope();
            placementHistory.Desapilar();
            if (record.Tower == tower)
            {
                removedType = record.TowerType;
                break;
            }

            temporary.Apilar(record);
        }

        while (!temporary.PilaVacia())
        {
            placementHistory.Apilar(temporary.Tope());
            temporary.Desapilar();
        }

        if (removedType < 0)
            return false;

        if (UsesRandomWaveStack)
        {
            availableTowers.Apilar(removedType);
            AvailableCount++;
        }

        if (removedType < placedTowerCounts.Length)
            placedTowerCounts[removedType] = Mathf.Max(0, placedTowerCounts[removedType] - 1);
        TowerCountChanged?.Invoke(PlacedTowerCount);
        return true;
    }

    private static string GetTowerTypeName(int type) => type switch
    {
        0 => "Cañón",
        1 => "Ametralladora",
        2 => "Misil",
        _ => $"Torre {type}"
    };

}
