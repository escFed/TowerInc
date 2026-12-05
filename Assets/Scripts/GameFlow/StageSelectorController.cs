using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StageSelectorController : MonoBehaviour
{
    [SerializeField] private Button[] stageButtons;
    [SerializeField] private TMP_Text[] stageStatusTexts;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Button backButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private string progressKey = GameScenes.ProgressKey;

    private ShopService progress;
    private UnityAction[] stageActions;
    public IReadOnlyList<Button> StageButtons => stageButtons;
    public int HighestUnlockedStage => progress == null ? 1 :
        Mathf.Clamp(progress.HighestUnlockedLevel, 1, GameScenes.StageCount);

    private void Awake()
    {
        stageActions = new UnityAction[GameScenes.StageCount];
        for (int index = 0; index < stageActions.Length; index++)
        {
            int stage = index + 1;
            stageActions[index] = () => TrySelectStage(stage);
        }
    }

    private void OnEnable()
    {
        if (!Application.isPlaying)
            return;
        if (stageButtons != null)
            for (int index = 0; index < Mathf.Min(stageButtons.Length, stageActions.Length); index++)
                if (stageButtons[index] != null)
                    stageButtons[index].onClick.AddListener(stageActions[index]);
        if (backButton != null)
            backButton.onClick.AddListener(ReturnToMenu);
        if (shopButton != null)
            shopButton.onClick.AddListener(GameScenes.OpenShopFromSelector);
    }

    private void OnDisable()
    {
        if (!Application.isPlaying)
            return;
        if (stageButtons != null)
            for (int index = 0; index < Mathf.Min(stageButtons.Length, stageActions.Length); index++)
                if (stageButtons[index] != null)
                    stageButtons[index].onClick.RemoveListener(stageActions[index]);
        if (backButton != null)
            backButton.onClick.RemoveListener(ReturnToMenu);
        if (shopButton != null)
            shopButton.onClick.RemoveListener(GameScenes.OpenShopFromSelector);
    }

    private void Start()
    {
        if (stageButtons == null || stageStatusTexts == null ||
            stageButtons.Length != GameScenes.StageCount || stageStatusTexts.Length != GameScenes.StageCount ||
            Array.Exists(stageButtons, button => button == null) ||
            Array.Exists(stageStatusTexts, text => text == null) ||
            coinsText == null || progressText == null || backButton == null || shopButton == null)
        {
            Debug.LogError("StageSelectorController necesita los tres stages, sus textos y los botones de navegacion.", this);
            enabled = false;
            return;
        }
        try
        {
            progress = new ShopService(ShopCatalog.CrearEjemplo(), new PlayerPrefsProgressStore(progressKey));
        }
        catch (Exception error)
        {
            Debug.LogError($"No se pudo cargar el selector: {error}", this);
            enabled = false;
            return;
        }
        coinsText.text = $"CREDITS   {progress.Coins}";
        progressText.text = progress.HighestUnlockedLevel > GameScenes.StageCount
            ? "CAMPAIGN COMPLETE · KEEP PLAYING"
            : $"{HighestUnlockedStage} OF {GameScenes.StageCount} STAGES AVAILABLE";
        for (int index = 0; index < stageButtons.Length; index++)
        {
            int stage = index + 1;
            bool unlocked = IsStageUnlocked(stage);
            stageButtons[index].interactable = unlocked;
            stageStatusTexts[index].text = !unlocked ? $"COMPLETE STAGE {stage - 1}" :
                progress.HighestUnlockedLevel > stage ? "COMPLETED · REPLAY" : "AVAILABLE · PLAY";
        }
    }

    public bool IsStageUnlocked(int stage) => progress != null && stage >= 1 &&
        stage <= GameScenes.StageCount && stage <= HighestUnlockedStage;

    public bool TrySelectStage(int stage)
    {
        if (!IsStageUnlocked(stage))
            return false;
        GameScenes.Load(GameScenes.GetStageScene(stage));
        return true;
    }

    public void ReturnToMenu() => GameScenes.Load(GameScenes.MainMenu);
}

