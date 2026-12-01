using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WarningWindow : Window
{
    public TMP_Text Decription;
    
    public Button CancelButton;
    public Button ConfirmButton;

    void Start()
    {
        CancelButton.onClick.AddListener(Hide);
    }
}
