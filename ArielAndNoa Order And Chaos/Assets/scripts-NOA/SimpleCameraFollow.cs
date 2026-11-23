using UnityEngine;

public class SimpleCameraFollow : MonoBehaviour
{
    public Transform player; // גרור לכאן את השחקן ב-Inspector
    public Vector2 offset;   // אופציונלי: אם תרצה להזיז קצת את המצלמה ביחס לשחקן

    void LateUpdate()
    {
        if (player == null) return;

        // מעדכן את המיקום של המצלמה ישירות למיקום השחקן, ושומר על ציר ה-Z המקורי שלה (לרוב -10)
        transform.position = new Vector3(
            player.position.x + offset.x,
            player.position.y + offset.y,
            transform.position.z
        );
    }
}