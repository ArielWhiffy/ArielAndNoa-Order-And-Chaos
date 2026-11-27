using UnityEngine;

public class SimpleBattle2D : MonoBehaviour
{
    [Header("References")]
    public IndianGuardianDialogue indianGuardian;

    [Header("Health Settings")]
    public int playerHealth = 100;
    public int enemyHealth = 100;

    [Header("Damage Settings")]
    public int playerAttackDamage = 25;
    public int enemyAttackDamage = 15;
    public float enemyAttackInterval = 1.5f;

    private float attackTimer;
    private bool battleEnded = false;

    void OnEnable()
    {
        attackTimer = enemyAttackInterval;
        battleEnded = false;
    }

    void Update()
    {
        if (battleEnded) return;

        // Player attacks with Spacebar
        if (Input.GetKeyDown(KeyCode.Space))
        {
            enemyHealth -= playerAttackDamage;
            if (enemyHealth <= 0)
            {
                battleEnded = true;
                indianGuardian.OnBattleWin();
                return;
            }
        }

        // Enemy attacks periodically
        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0f)
        {
            playerHealth -= enemyAttackDamage;
            attackTimer = enemyAttackInterval;
            if (playerHealth <= 0)
            {
                battleEnded = true;
                indianGuardian.OnBattleLose();
            }
        }
    }
}
