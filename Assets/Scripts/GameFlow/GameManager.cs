using System;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class GameManager : MonoBehaviour
{
    [Header("Gameplay")]
    [SerializeField] private WaveController waveController;
    [SerializeField] private TowerPlacement towerPlacement;
    [SerializeField, Min(1)] private int startingLives = 5;
    [SerializeField, Range(1, 3)] private int stageNumber = 1;
    [SerializeField, Min(1)] private int enemyCount = 10;
    [SerializeField] private string progressKey = GameScenes.ProgressKey;

    private bool isConfiguringWave;
    private bool lastAttemptWon;

    public int CurrentStage => stageNumber;
    public int RemainingLives { get; private set; }
    public int RemainingEnemies => waveController == null
        ? 0
        : waveController.PendingCount + waveController.ActiveCount;
    public int EnemiesInCurrentWave => enemyCount;
    public int Coins => Shop == null ? 0 : Shop.Coins;
    public int TowerSlots => Shop == null ? 1 : Shop.TowerSlots;
    public int GetTowerSlots(TowerKind tower) => Shop == null
        ? (tower == TowerKind.Cannon ? 1 : 0)
        : Shop.GetTowerSlots(tower);
    public bool IsMachineGunUnlocked => Shop != null && Shop.IsTowerUnlocked(TowerKind.MG);
    public bool IsMissileUnlocked => Shop != null && Shop.IsTowerUnlocked(TowerKind.Missile);
    public int GetTowerLevel(TowerKind tower) => Shop == null ? 1 : Shop.GetTowerLevel(tower);
    public Sprite GetTowerPreviewSprite(int towerIndex)
    {
        if (towerPlacement == null)
            return null;
        return towerPlacement.GetTowerPreviewSprite(towerIndex,
            GetTowerLevel((TowerKind)towerIndex));
    }
    public bool LastAttemptWon => lastAttemptWon;
    public bool HasNextStage => CurrentStage < GameScenes.StageCount;
    public ShopService Shop { get; private set; }
    public bool HasStarted { get; private set; }
    public bool CanBeginWave => State == GameFlowState.Preparing &&
        towerPlacement != null && towerPlacement.PlacedTowerCount > 0;
    public GameFlowState State { get; private set; }

    public event Action Changed;
    public event Action<Vector3> CoinRewarded;

    private void OnEnable()
    {
        if (!Application.isPlaying)
            return;

        if (waveController != null)
        {
            waveController.EnemyResolved += HandleEnemyExited;
            waveController.WaveCompleted += HandleWaveCompleted;
        }

        if (towerPlacement != null)
        {
            towerPlacement.TowerCountChanged += HandleTowerCountChanged;
            towerPlacement.TowerPlaced += HandleTowerPlaced;
        }

        if (Shop != null)
            Shop.Changed += NotifyChanged;
    }

    private void Start()
    {
        if (!ValidateConfiguration())
        {
            enabled = false;
            return;
        }

        try
        {
            Shop = new ShopService(ShopCatalog.CrearEjemplo(),
                new PlayerPrefsProgressStore(progressKey));
            Shop.Changed += NotifyChanged;
        }
        catch (Exception error)
        {
            Debug.LogError($"No se pudo cargar el progreso: {error}", this);
            enabled = false;
            return;
        }

        RemainingLives = Mathf.Max(1, startingLives);
        HasStarted = false;
        PrepareCurrentWave();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.rKey.wasPressedThisFrame)
            return;

        bool control = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
        bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        if (control && shift)
            ResetProgress();
    }

    private void OnDisable()
    {
        if (!Application.isPlaying)
            return;

        if (waveController != null)
        {
            waveController.EnemyResolved -= HandleEnemyExited;
            waveController.WaveCompleted -= HandleWaveCompleted;
        }

        if (towerPlacement != null)
        {
            towerPlacement.TowerCountChanged -= HandleTowerCountChanged;
            towerPlacement.TowerPlaced -= HandleTowerPlaced;
        }

        if (Shop != null)
            Shop.Changed -= NotifyChanged;
    }

    public void BeginWave()
    {
        if (!CanBeginWave)
            return;

        if (!waveController.SetEnemySequence(CreateEnemySequence(EnemiesInCurrentWave)))
        {
            Debug.LogError($"No se pudo configurar el stage {CurrentStage} con {EnemiesInCurrentWave} enemigos.", this);
            return;
        }

        State = GameFlowState.WaveRunning;
        HasStarted = true;
        towerPlacement.enabled = false;

        if (!waveController.StartWave())
        {
            PrepareCurrentWave();
            return;
        }

        NotifyChanged();
    }

    public void SelectTower(int towerIndex)
    {
        if (State == GameFlowState.Preparing)
            towerPlacement.SelectTower(towerIndex);
    }

    public int GetPlacedTowerCount(int towerIndex)
    {
        return towerPlacement == null ? 0 : towerPlacement.GetPlacedTowerCount(towerIndex);
    }

    public bool CanPlaceTowerType(int towerIndex)
    {
        return State == GameFlowState.Preparing && towerPlacement != null &&
            towerPlacement.CanPlaceTowerType(towerIndex);
    }

    // Atajo de desarrollo: Ctrl + Shift + R.
    public bool ResetProgress()
    {
        if (Shop == null)
            return false;

        ShopService fresh;
        try
        {
            IProgressStore store = new PlayerPrefsProgressStore(progressKey);
            store.Save(new ProgressSaveData());
            fresh = new ShopService(ShopCatalog.CrearEjemplo(), store);
        }
        catch (Exception error)
        {
            Debug.LogError($"No se pudo reiniciar el progreso: {error}", this);
            return false;
        }

        waveController.StopWave();
        isConfiguringWave = true;
        towerPlacement.ClearPlacedTowers();
        isConfiguringWave = false;
        Shop.Changed -= NotifyChanged;
        Shop = fresh;
        Shop.Changed += NotifyChanged;
        RemainingLives = Mathf.Max(1, startingLives);
        HasStarted = false;
        lastAttemptWon = false;
        if (CurrentStage == 1)
            PrepareCurrentWave();
        else
            GameScenes.Load(GameScenes.GetStageScene(1));
        return true;
    }

    public void OpenShopFromResult()
    {
        if (State == GameFlowState.Victory || State == GameFlowState.Defeat)
            GameScenes.OpenShop(CurrentStage, lastAttemptWon);
    }

    public void ContinueFromResult()
    {
        if (State == GameFlowState.Victory || State == GameFlowState.Defeat)
            GameScenes.Load(GameScenes.GetResultDestination(CurrentStage, lastAttemptWon));
    }

    public void OpenStageSelector()
    {
        if (State != GameFlowState.WaveRunning)
            GameScenes.Load(GameScenes.StageSelector);
    }

    private void PrepareCurrentWave()
    {
        State = GameFlowState.Preparing;
        isConfiguringWave = true;
        towerPlacement.SetGlobalTowerLimit(int.MaxValue);
        towerPlacement.SetTowerLimits(new[]
        {
            GetTowerSlots(TowerKind.Cannon),
            GetTowerSlots(TowerKind.MG),
            GetTowerSlots(TowerKind.Missile)
        });
        towerPlacement.SetUnlockedTowerTypes(new[]
        {
            true,
            Shop.IsTowerUnlocked(TowerKind.MG),
            Shop.IsTowerUnlocked(TowerKind.Missile)
        });
        isConfiguringWave = false;
        towerPlacement.enabled = true;

        NotifyChanged();
    }

    private int[] CreateEnemySequence(int count)
    {
        int[] sequence = new int[count];
        for (int index = 0; index < count; index++)
        {
            if (CurrentStage >= 3 && waveController.HasEnemyType(2) && (index + 1) % 9 == 0)
                sequence[index] = 2;
            else if (CurrentStage >= 2 && waveController.HasEnemyType(1) && (index + 1) % 4 == 0)
                sequence[index] = 1;
        }
        return sequence;
    }

    private void HandleTowerCountChanged(int towerCount)
    {
        if (!isConfiguringWave)
            NotifyChanged();
    }

    private void HandleTowerPlaced(TowerController tower, int towerIndex)
    {
        if (tower == null || Shop == null || towerIndex < 0 || towerIndex > 2)
            return;

        tower.ApplyProgress((TowerKind)towerIndex, Shop);
    }

    private void HandleEnemyExited(EnemyHealth enemy, ExitReason reason)
    {
        if (State != GameFlowState.WaveRunning)
            return;

        if (reason == ExitReason.Killed)
        {
            if (Shop.RegisterEnemyKilled())
                CoinRewarded?.Invoke(enemy.transform.position);
            else
                Debug.LogError($"No se pudo guardar la moneda de la baja: {Shop.LastSaveError}", this);
        }

        if (reason == ExitReason.ReachedDestination)
        {
            RemainingLives = Mathf.Max(0, RemainingLives - 1);
            if (RemainingLives == 0)
            {
                waveController.StopWave();
                ShowResult(false);
                return;
            }
        }

        NotifyChanged();
    }

    private void HandleWaveCompleted()
    {
        if (State != GameFlowState.WaveRunning)
            return;

        // Solo desbloquea progreso en el limite actual; permite probar otros mapas desde el Editor.
        if (Shop.HighestUnlockedLevel == CurrentStage && !Shop.CompleteLevel(CurrentStage))
        {
            Debug.LogError($"No se pudo guardar el nivel completado: {Shop.LastSaveError}", this);
            ShowResult(false);
            return;
        }

        ShowResult(true);
    }

    private void ShowResult(bool won)
    {
        lastAttemptWon = won;
        State = won ? GameFlowState.Victory : GameFlowState.Defeat;
        towerPlacement.enabled = false;
        NotifyChanged();
    }

    private bool ValidateConfiguration()
    {
        if (waveController != null && towerPlacement != null && stageNumber >= 1 && stageNumber <= GameScenes.StageCount && enemyCount > 0 &&
            !string.IsNullOrWhiteSpace(progressKey))
            return true;

        Debug.LogError("GameManager necesita referencias de oleadas y construccion validas.", this);
        return false;
    }

    private void NotifyChanged()
    {
        Changed?.Invoke();
    }
}
