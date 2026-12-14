using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TempleKeyCollector : MonoBehaviour
{
    [Header("Scene Settings")]
    public string destinationVaultScene = "TreasureScene";

    [Header("Cute Pop & Float Effect")]
    public float popDuration = 0.35f;
    public float floatAmplitude = 0.15f;
    public float floatFrequency = 3f;

    private bool canCollect = false;
    private Vector3 startPos;
    private Vector3 targetScale;
    private bool initialized = false;

    void Awake()
    {
        startPos = transform.position;
        targetScale = transform.localScale;
        initialized = true;
    }

    void OnEnable()
    {
        if (!initialized) return;
        transform.position = startPos;
        StartCoroutine(PopInAnimation());
    }

    IEnumerator PopInAnimation()
    {
        float timer = 0f;
        transform.localScale = Vector3.zero;

        while (timer < popDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / popDuration;
            // אפקט קפיצה קטן מעבר לגודל המקורי ואז התייצבות
            float bounce = Mathf.Sin(progress * Mathf.PI * 0.8f) * 1.15f;
            if (progress > 0.8f)
                bounce = Mathf.Lerp(1.15f, 1f, (progress - 0.8f) / 0.2f);

            transform.localScale = targetScale * bounce;
            yield return null;
        }

        transform.localScale = targetScale;
    }

    void Update()
    {
        // ריחוף עדין למעלה ולמטה
        float newY = startPos.y + Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;
        transform.position = new Vector3(startPos.x, newY, startPos.z);

        // איסוף בלחיצה על E
        if (canCollect && Input.GetKeyDown(KeyCode.E))
        {
            GameProgressData.hasCursedKey = false;
            SceneManager.LoadScene(destinationVaultScene);
        }
    }

    private void OnTriggerEnter2D(Collider2D hitCollider)
    {
        if (hitCollider.CompareTag("Player"))
            canCollect = true;
    }

    private void OnTriggerExit2D(Collider2D hitCollider)
    {
        if (hitCollider.CompareTag("Player"))
            canCollect = false;
    }
}