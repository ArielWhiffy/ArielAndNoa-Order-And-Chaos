using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class IndianGuardianDialogue : MonoBehaviour
{
    [Header("New Dialogue UI")]
    public GameObject indianDialoguePanel;
    public TMP_Text dialogueText;

    [TextArea]
    public string questionMessage = "Do you want to fight me?";

    [Header("Combat & Scenes")]
    public GameObject enemyCombatObject;
    public string treasureSceneName = "TreasureScene";
    public string templesSceneName = "Level1";

    private bool hasInteracted = false;

    void Start()
    {
        if (indianDialoguePanel != null)
            indianDialoguePanel.SetActive(false);

        if (enemyCombatObject != null)
            enemyCombatObject.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!hasInteracted && other.CompareTag("Player"))
        {
            hasInteracted = true;
            if (indianDialoguePanel != null)
            {
                indianDialoguePanel.SetActive(true);
                if (dialogueText != null && !string.IsNullOrEmpty(questionMessage))
                    dialogueText.text = questionMessage;
            }
        }
    }

    // Wire to the NO button
    public void OnChooseNo()
    {
        if (indianDialoguePanel != null)
            indianDialoguePanel.SetActive(false);

        // Normal key (not cursed) -> Go to Treasure Scene and win
        GameProgressData.hasCursedKey = false;
        SceneManager.LoadScene(treasureSceneName);
    }

    // Wire to the YES button
    public void OnChooseYes()
    {
        if (indianDialoguePanel != null)
            indianDialoguePanel.SetActive(false);

        if (enemyCombatObject != null)
            enemyCombatObject.SetActive(true);
    }

    // Called automatically when the player wins the battle
    public void OnBattleWin()
    {
        // Cursed key -> Go to Treasure Scene
        GameProgressData.hasCursedKey = true;
        SceneManager.LoadScene(treasureSceneName);
    }

    // Called automatically when the player loses the battle
    public void OnBattleLose()
    {
        GameProgressData.hasCursedKey = false;
        SceneManager.LoadScene(templesSceneName);
    }
}