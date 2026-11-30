using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public sealed class TitleMenu : MonoBehaviour
{
    [SerializeField] private string stageSelectScene = "Main";
    [SerializeField] private CanvasGroup menu;
    [SerializeField] private GameObject resetDialog;
    [SerializeField] private UnityEngine.UI.Button resetButton;
    [SerializeField] private UnityEngine.UI.Button cancelResetButton;
    [SerializeField] private TMP_Text resetMessage;
    [SerializeField] private TMP_Text resetStatus;

    const string ResetPrompt = "골드와 상점 업그레이드가 초기화됩니다.";

    public void StartGame()
    {
        SceneManager.LoadScene(stageSelectScene);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.ExitPlaymode();
#else
        Application.Quit();
#endif
    }

    public void ShowResetDialog()
    {
        resetStatus.text = string.Empty;
        resetMessage.text = ResetPrompt;
        SetResetDialogOpen(true);
    }

    public void CancelReset()
    {
        SetResetDialogOpen(false);
    }

    public void ConfirmReset()
    {
        if (!GameProgress.ResetProgress())
        {
            resetMessage.text = "초기화하지 못했습니다. 다시 시도해 주세요.";
            return;
        }

        SetResetDialogOpen(false);
        resetStatus.text = "초기화 완료";
    }

    void SetResetDialogOpen(bool open)
    {
        menu.interactable = !open;
        menu.blocksRaycasts = !open;
        resetDialog.SetActive(open);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject((open ? cancelResetButton : resetButton).gameObject);
    }
}
