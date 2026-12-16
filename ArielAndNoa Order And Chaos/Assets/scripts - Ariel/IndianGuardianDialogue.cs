using UnityEngine;
using TMPro;

public class IndianGuardianDialogue : MonoBehaviour
{
    [Header("Keeper UI Elements")]
    public GameObject keeperPromptBox;
    public TMP_Text keeperPromptLabel;

    [Header("Dialogue Text")]
    [TextArea]
    public string rewardPrompt = "Take this, it's the key to the treasure room. Press E to pick it up.";

    [Header("Key Object")]
    public GameObject keyRewardObject;

    private bool encounterTriggered = false;

    void Start()
    {
        if (keeperPromptBox != null)
            keeperPromptBox.SetActive(false);

        if (keyRewardObject != null)
            keyRewardObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D hitCollider)
    {
        if (!encounterTriggered && hitCollider.CompareTag("Player"))
        {
            encounterTriggered = true;

            if (keeperPromptBox != null)
                keeperPromptBox.SetActive(true);

            if (keeperPromptLabel != null)
                keeperPromptLabel.text = rewardPrompt;

            if (keyRewardObject != null)
                keyRewardObject.SetActive(true);

            // מסמן שהמפתח של האינדיאני אינו מקולל!
            GameProgressData.hasCursedKey = false;
            PlayerPrefs.SetInt("PlayerHasKey", 1);
            PlayerPrefs.SetInt("IsKeyCursed", 0);
            PlayerPrefs.Save();
        }
    }
}