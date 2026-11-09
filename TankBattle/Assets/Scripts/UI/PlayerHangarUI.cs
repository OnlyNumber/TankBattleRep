using UnityEngine;
using UnityEngine.UI;

public class PlayerHangarUI : MonoBehaviour
{
    [SerializeField] private TMPro.TMP_Text _moneyText;
    [SerializeField] private Button BattleButton;

    [SerializeField] private WarningWindow _warningWindow;

    void Start()
    {
        PlayerInstance.Instance.OnDataLoaded += Initialize;
        _warningWindow.ConfirmButton.onClick.AddListener(() => SceneController.LoadScene(SceneIndex.GamePlay));
    }

    public void Initialize()
    {
        PlayerInstance.Instance.OnChangeMoney += MomeyTextUpdate;
        _moneyText.text = PlayerInstance.Instance.PlayerData.MoneyCount.ToString();
        BattleButton.onClick.AddListener(LoadBattle);
        PlayerInstance.Instance.OnDataLoaded -= Initialize;

    }


    private void MomeyTextUpdate(int moneyCount)
    {
        _moneyText.text = moneyCount.ToString();
    }

    private void LoadBattle()
    {
        if (!CheckGuns(PlayerInstance.Instance.PlayerData.CurrentTank))
        {
            _warningWindow.Decription.text = "Are you sure? Your tank don't have any cannon";
            _warningWindow.Show();
            return;
        }

        SceneController.LoadScene(SceneIndex.GamePlay);
    }

    private bool CheckGuns(PartSave firstPart)
    {
        var parts = TankCreator.GetPartSaveLit(firstPart);

        foreach (var item in parts)
        {
            if (item.PartType == PartType.Gun)
                return true;
        }

        return false;
    }
}
