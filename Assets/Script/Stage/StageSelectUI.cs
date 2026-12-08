using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class StageSelectUI : MonoBehaviour
{
    [Header("Stage Data")]
    [SerializeField] StageData[] stages;

    [Header("Stage Buttons")]
    [SerializeField] RectTransform stageButtonContainer;
    [SerializeField] Button stageButtonPrefab;

    [Header("Stage Info Panel")]
    [SerializeField] GameObject stageInfoPanel;
    [SerializeField] Text stageNameText;
    [SerializeField] Text descriptionText;
    [SerializeField] Text rewardGoldText;

    [Header("Store")]
    [SerializeField] GameObject storePanel;
    [SerializeField] Button storeButton;

    [Header("Gold")]
    [SerializeField] Text goldText;
    [SerializeField] TMP_Text stageGoldText;

    [Header("Enemy List")]
    [SerializeField] Transform enemyListContent;
    [SerializeField] Text enemyInfoTextPrefab;

    private StageData selectedStage;
    readonly List<(RectTransform From, RectTransform To, RectTransform Line)> stageConnections = new();

    void OnEnable()
    {
        GameProgress.GoldChanged += UpdateGoldText;
        UpdateGoldText(GameProgress.Gold);
    }

    void OnDisable()
    {
        GameProgress.GoldChanged -= UpdateGoldText;
    }

    void UpdateGoldText(int amount)
    {
        string value = $"{amount:N0} G";
        if (goldText != null) goldText.text = value;
        if (stageGoldText != null) stageGoldText.text = value;
    }


    void Start()
    {
        stageInfoPanel.SetActive(false);
        CloseStore();

        CreateStageButtons();
    }

    public void OpenStore()
    {
        if (storePanel != null) storePanel.SetActive(true);
        if (goldText != null) goldText.gameObject.SetActive(true);
    }

    public void CloseStore()
    {
        bool wasOpen = storePanel != null && storePanel.activeSelf;
        if (storePanel != null) storePanel.SetActive(false);
        if (goldText != null && stageGoldText != null) goldText.gameObject.SetActive(false);
        if (wasOpen && storeButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(storeButton.gameObject);
    }

    public void ReturnToTitle()
    {
        StageSession.SelectedStage = null;
        Time.timeScale = 1f;
        SceneManager.LoadScene("Title");
    }

    void CreateStageButtons()
    {
        int columns = stageButtonContainer.GetComponent<UnityEngine.UI.GridLayoutGroup>()?.constraintCount ?? int.MaxValue;
        int buttonIndex = 0;
        RectTransform previousButton = null;
        Button firstButton = null;
        foreach (StageData stage in stages)
        {
            if (stage == null)
                continue;

            Button button = Instantiate(stageButtonPrefab, stageButtonContainer);
            button.GetComponent<StageButtonView>().Show(stage);
            if (firstButton == null)
                firstButton = button;

            button.onClick.AddListener(() => SelectStage(stage));

            var buttonRect = (RectTransform)button.transform;
            if (previousButton != null && buttonIndex % columns != 0)
                AddStageConnection(previousButton, buttonRect);

            previousButton = buttonRect;
            buttonIndex++;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(stageButtonContainer);
        if (firstButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
    }

    void AddStageConnection(RectTransform from, RectTransform to)
    {
        var lineObject = new GameObject("StageConnection", typeof(RectTransform),
            typeof(UnityEngine.UI.Image), typeof(LayoutElement));
        var line = (RectTransform)lineObject.transform;
        line.SetParent(stageButtonContainer, false);
        line.sizeDelta = Vector2.zero;
        line.SetAsFirstSibling();
        lineObject.GetComponent<LayoutElement>().ignoreLayout = true;

        var image = lineObject.GetComponent<UnityEngine.UI.Image>();
        image.color = new Color32(152, 111, 80, 255);
        image.raycastTarget = false;
        stageConnections.Add((from, to, line));
    }

    void LateUpdate()
    {
        foreach (var (from, to, line) in stageConnections)
        {
            Vector2 start = stageButtonContainer.InverseTransformPoint(from.TransformPoint(from.rect.center));
            Vector2 end = stageButtonContainer.InverseTransformPoint(to.TransformPoint(to.rect.center));
            Vector2 delta = end - start;
            line.localPosition = (start + end) * 0.5f;
            line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            line.sizeDelta = new Vector2(delta.magnitude, 4f);
        }
    }

    // 스테이지 선택
    void SelectStage(StageData stage)
    {
        CloseStore();
        selectedStage = stage;

        stageNameText.text = stage.stageName;
        descriptionText.text = stage.description;
        rewardGoldText.text = $"보상  {stage.rewardGold:N0} G";

        UpdateEnemyList();

        stageInfoPanel.SetActive(true);
    }

    // 몬스터 정보 목록 생성
    void UpdateEnemyList()
    {
        // 기존 Text 제거
        foreach (Transform child in enemyListContent)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        if (selectedStage.spawnRules == null)
            return;

        Dictionary<EnemyType, int> enemyCounts = new();
        
        foreach (SpawnRule rule in selectedStage.spawnRules)
        {
            if (enemyCounts.ContainsKey(rule.enemyType))
            {
                enemyCounts[rule.enemyType] += rule.count;
            }
            else
            {
                enemyCounts[rule.enemyType] = rule.count;
            }
        }

        foreach (var enemy in enemyCounts)
        {
            Text newText = Instantiate(enemyInfoTextPrefab, enemyListContent);

            string enemyName = enemy.Key switch
            {
                EnemyType.Zombie => "좀비",
                EnemyType.Skeleton => "스켈레톤",
                EnemyType.PumpkinMan => "자폭 호박",
                _ => enemy.Key.ToString()
            };

            newText.text = $"{enemyName} {enemy.Value}마리";
        }
    }

    public void CloseStageInfo()
    {
        stageInfoPanel.SetActive(false);
    }

    // 스테이지 입장
    public void EnterStage()
    {
        if (selectedStage == null)
            return;

        StageSession.SelectedStage = selectedStage;

        Time.timeScale = 1f;

        SceneManager.LoadScene("BattleMap");
    }
}
