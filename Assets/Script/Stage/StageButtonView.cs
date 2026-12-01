using TMPro;
using UnityEngine;

public sealed class StageButtonView : MonoBehaviour
{
    [SerializeField] TMP_Text stageName;
    [SerializeField] TMP_Text reward;

    public void Show(StageData stage)
    {
        stageName.text = string.IsNullOrWhiteSpace(stage.stageName) ? stage.buttonLabel : stage.stageName;
        reward.text = $"{stage.rewardGold:N0} G";
    }
}
