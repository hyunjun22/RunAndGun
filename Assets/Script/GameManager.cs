using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [SerializeField] private Text timeText;
    [SerializeField] GameObject pausePanel;
    [FormerlySerializedAs("gameOverText")]
    [SerializeField] GameObject gameOverPanel;
    [SerializeField] TMP_Text survivalTimeText;
    [SerializeField] Button gameOverRestartButton;


    float gameTime = 0f;
    bool isPaused = false;
    bool isGameOver;
    bool isLeavingBattle;


    void Awake()
    {
        if(Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        pausePanel.SetActive(false);
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);
        isPaused = false;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        UpdateTimeText();
        ClickKeyboard();
    }

    void UpdateTimeText()
    {
        if (Time.timeScale == 0f) return;

        gameTime += Time.deltaTime;

        timeText.text = gameTime.ToString("F2");
    }

    // 버튼에 연결할 함수
    public void ClickPauseButton()
    {
        if (isGameOver || isLeavingBattle || (!isPaused && Time.timeScale == 0f))
            return;

        if(isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    void PauseGame()
    {
        isPaused = true;
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
    }

    void ResumeGame()
    {
        isPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
    }

    // 키보드 입력 처리
    void ClickKeyboard()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            ClickPauseButton();
        }
    }

    public void GameOver()
    {
        if (isGameOver || isLeavingBattle)
            return;

        isGameOver = true;
        Time.timeScale = 0f;
        pausePanel.SetActive(false);

        if (survivalTimeText != null)
        {
            int seconds = Mathf.FloorToInt(gameTime);
            survivalTimeText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        if (gameOverRestartButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameOverRestartButton.gameObject);
    }

    public void RestartGame()
    {
        if (isLeavingBattle)
            return;

        isLeavingBattle = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        if (isLeavingBattle)
            return;

        isLeavingBattle = true;
#if UNITY_EDITOR
        StageSession.SelectedStage = null;
        Time.timeScale = 1f;
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }
}
