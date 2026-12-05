using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Un solo lugar para el orden de la campaña y el destino al salir de la tienda.
public static class GameScenes
{
    public const string MainMenu = "MainMenu";
    public const string StageSelector = "StageSelector";
    public const string Shop = "UpgradesShop";
    public const string ProgressKey = "TowerDefense.Progress";
    private static readonly string[] Stages = { "Stage1", "Stage2", "Stage3" };
    private static string shopDestination;

    public static int StageCount => Stages.Length;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetNavigation() => shopDestination = null;

    public static string GetStageScene(int stage)
    {
        if (stage < 1 || stage > StageCount)
            throw new ArgumentOutOfRangeException(nameof(stage));
        return Stages[stage - 1];
    }

    public static int GetStageNumber(string sceneName) => Array.IndexOf(Stages, sceneName) + 1;

    public static string GetResultDestination(int stage, bool won)
    {
        if (!won || stage == StageCount)
            return GetStageScene(stage);
        return GetStageScene(stage + 1);
    }

    public static void OpenShop(int stage, bool won)
    {
        shopDestination = GetResultDestination(stage, won);
        Load(Shop);
    }

    public static void OpenShopFromSelector()
    {
        shopDestination = StageSelector;
        Load(Shop);
    }

    public static void LeaveShop()
    {
        string destination = shopDestination ?? StageSelector;
        shopDestination = null;
        Load(destination);
    }

    public static void Load(string sceneName)
    {
        if (sceneName == MainMenu || sceneName == StageSelector)
            shopDestination = null;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"La escena '{sceneName}' no esta habilitada en Build Settings.");
            return;
        }
        SceneManager.LoadScene(sceneName);
    }
}
