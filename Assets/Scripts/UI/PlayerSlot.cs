using TMPro;
using UnityEngine;

public class PlayerSlotUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private RectTransform healthFill;
    [SerializeField] private TMP_Text winsText;

    public void Show(string playerName, float healthRatio, int wins)
    {
        gameObject.SetActive(true);
        nameText.text = playerName;
        healthFill.localScale = new Vector3(Mathf.Clamp01(healthRatio), 1f, 1f);
        winsText.text = $"{wins} / {GameManager.RoundsToWin}";
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}