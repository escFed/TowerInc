using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MainMenuController : MonoBehaviour
{
    [SerializeField] private Button startButton;

    public Button StartButton => startButton;

    private void Awake()
    {
        if (startButton == null)
            startButton = GetComponent<Button>();
    }

    private void OnEnable()
    {
        if (Application.isPlaying && startButton != null)
            startButton.onClick.AddListener(StartGame);
    }

    private void OnDisable()
    {
        if (Application.isPlaying && startButton != null)
            startButton.onClick.RemoveListener(StartGame);
    }

    public void StartGame()
    {
        GameScenes.Load(GameScenes.StageSelector);
    }
}
