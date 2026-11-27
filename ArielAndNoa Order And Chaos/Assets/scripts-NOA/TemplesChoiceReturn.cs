using UnityEngine;
using System.Collections;

public class TemplesChoiceReturn : MonoBehaviour
{
    [Header("גררי לכאן את נקודת הבחירה מתחת לציורים")]
    public Transform choiceSpawnPoint;

    IEnumerator Start()
    {
        if (PlayerPrefs.GetInt("ReturnToTemplesChoice", 0) == 1)
        {
            // ממתין 2 פריימים כדי שכל סקריפט אחר בסצנה (כמו זה של הגלגלת/פתיחה) יסיים לרוץ
            yield return null;
            yield return new WaitForEndOfFrame();

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            Transform target = choiceSpawnPoint != null ? choiceSpawnPoint : transform;

            if (player != null)
            {
                // עוצר תנועה או פיזיקה קודמת
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;

                Vector3 targetPos = new Vector3(
                    target.position.x,
                    target.position.y,
                    player.transform.position.z
                );

                player.transform.position = targetPos;

                maincaracter mc = player.GetComponent<maincaracter>();
                if (mc != null)
                {
                    mc.startGroundedAndVisible = true;
                    mc.groundY = targetPos.y;
                }

                if (Camera.main != null)
                {
                    Camera.main.transform.position = new Vector3(
                        targetPos.x,
                        targetPos.y + 1.5f,
                        Camera.main.transform.position.z
                    );
                }
            }

            PlayerPrefs.SetInt("ReturnToTemplesChoice", 0);
            PlayerPrefs.Save();
        }
    }
}