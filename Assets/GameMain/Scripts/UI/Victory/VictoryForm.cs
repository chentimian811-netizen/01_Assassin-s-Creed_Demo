using UnityEngine;
using UnityEngine.UI;

/// <summary>结算记录由房间提交。重复查看此页不修改存档和余额。</summary>
public class VictoryForm : GameUIForm
{
    [SerializeField] private Button m_ContinueBtn;
    [SerializeField] private Button m_ReturnBtn;
    [SerializeField] private Text m_reward;

    protected override void OnInitForm(object userData)
    {
        m_ContinueBtn.onClick.AddListener(CloseSelf);
        m_ReturnBtn.onClick.AddListener(ReturnToMenu);
    }

    protected override void OnOpenForm(object userData)
    {
        int amount = userData is int reward ? reward : 0;
        m_reward.text = $"骑士残魂    + {amount:N0} 魂     ·     现有 {CurrencyManager.Instance.Gold:N0} 魂";
    }

    protected override void OnCloseForm() { }

    private void ReturnToMenu()
    {
        GameEntry.Event.Fire(this, MenuCommandEventArgs.Create(ProcedureGame.CommandReturnToMainMenu));
    }
}
