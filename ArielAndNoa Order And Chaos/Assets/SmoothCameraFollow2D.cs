using UnityEngine;

public class SmoothCameraFollow2D : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("גרור לכאן את אובייקט השחקן מה-Hierarchy")]
    public Transform playerTarget;

    [Header("Follow Settings")]
    [Tooltip("מהירות המעקב (ערך נמוך = חלק ואיטי יותר, ערך גבוה = צמוד יותר)")]
    public float smoothSpeed = 6f;

    [Tooltip("הזזת המצלמה ביחס לשחקן (למשל Y=1 כדי לראות יותר קדימה/למעלה)")]
    public Vector3 cameraOffset = new Vector3(0f, 1f, -10f);

    void LateUpdate()
    {
        if (playerTarget == null) return;

        // מיקום היעד שאליו המצלמה צריכה להגיע (שומרים על Z=-10 כדי לראות את הסצנה)
        Vector3 desiredPosition = new Vector3(
            playerTarget.position.x + cameraOffset.x,
            playerTarget.position.y + cameraOffset.y,
            cameraOffset.z
        );

        // תנועה חלקה מהמיקום הנוכחי של המצלמה אל מיקום השחקן
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}