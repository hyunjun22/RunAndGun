using System.Collections;
using TMPro;
using UnityEngine;

public sealed class SaveStatusIndicator : MonoBehaviour
{
    [SerializeField] GameObject badge;
    [SerializeField] TMP_Text message;
    [SerializeField] UnityEngine.UI.Image accent;

    static readonly Color32 SavingColor = new(231, 176, 121, 255);
    static readonly Color32 SavedColor = new(193, 207, 159, 255);
    static readonly Color32 FailedColor = new(246, 154, 140, 255);

    Coroutine statusRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        var prefab = Resources.Load<GameObject>("SaveStatusIndicator");
        if (prefab != null)
            DontDestroyOnLoad(Instantiate(prefab));
    }

    void OnEnable()
    {
        GameProgress.SaveStarted += ShowSaving;
        GameProgress.SaveFinished += ShowResult;
    }

    void OnDisable()
    {
        GameProgress.SaveStarted -= ShowSaving;
        GameProgress.SaveFinished -= ShowResult;
        if (statusRoutine != null)
        {
            StopCoroutine(statusRoutine);
            statusRoutine = null;
        }
        if (badge != null)
            badge.SetActive(false);
    }

    void ShowSaving()
    {
        if (statusRoutine != null)
        {
            StopCoroutine(statusRoutine);
            statusRoutine = null;
        }

        SetMessage("저장 중...", SavingColor);
        badge.SetActive(true);
    }

    void ShowResult(bool succeeded)
    {
        statusRoutine = StartCoroutine(DisplayResult(succeeded));
    }

    IEnumerator DisplayResult(bool succeeded)
    {
        if (succeeded)
            yield return new WaitForSecondsRealtime(.35f);

        SetMessage(succeeded ? "저장 완료" : "저장 실패", succeeded ? SavedColor : FailedColor);
        yield return new WaitForSecondsRealtime(succeeded ? 1.3f : 3f);
        badge.SetActive(false);
        statusRoutine = null;
    }

    void SetMessage(string text, Color32 color)
    {
        message.text = text;
        accent.color = color;
    }
}
