using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Reflection;

public class CursedTreasureChest : MonoBehaviour
{
    [Header("הגדרות תיבה ואינטראקציה")]
    public float interactDistance = 2.5f;
    public KeyCode pullKeyButton = KeyCode.K;    // מקש להוצאת המפתח
    public KeyCode tryOpenButton = KeyCode.E;    // מקש לניסיון פתיחה

    [Header("חזרה לסצנת המקדשים - בדיוק לקטע הבחירה")]
    public string templesSceneName = "level 1";
    public Vector2 templesChoicePosition = new Vector2(0f, -2.5f); // שימי כאן את ה-X,Y של אזור הבחירה במקדשים!

    [Header("אפקט רעידת העולם")]
    public float shakeDuration = 2.0f;
    public float shakeIntensity = 0.35f;

    [Header("שם המשתנה בקוד של השחקן שמסמן שיש לו מפתח")]
    public string playerKeyVariableName = "hasKey";

    [Header("תצוגה ויזואלית (אופציונלי - נשאר סגור במפתח מקולל)")]
    public Sprite closedChestSprite;

    private Transform playerTransform;
    private GameObject playerObj;
    private SpriteRenderer chestSr;
    private TextMesh statusText;
    private GameObject visualKeyObj;

    private bool keyIsOut = false;
    private bool isSequenceRunning = false;

    void OnEnable()
    {
        SetupChestVisuals();
    }

    void Start()
    {
        SetupChestVisuals();

        playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;
    }

    void SetupChestVisuals()
    {
        chestSr = GetComponent<SpriteRenderer>();
        if (chestSr == null) chestSr = gameObject.AddComponent<SpriteRenderer>();

        if (closedChestSprite != null)
        {
            chestSr.sprite = closedChestSprite;
        }
        else if (chestSr.sprite == null)
        {
            chestSr.sprite = CreateFallbackChestSprite();
            transform.localScale = new Vector3(1.8f, 1.3f, 1f);
        }
        chestSr.sortingOrder = 5;

        Transform existingPrompt = transform.Find("CursedChestPrompt");
        if (existingPrompt != null)
        {
            statusText = existingPrompt.GetComponent<TextMesh>();
        }
        else
        {
            GameObject textObj = new GameObject("CursedChestPrompt");
            textObj.transform.SetParent(transform, false);
            textObj.transform.localPosition = new Vector3(0f, 1.25f, -0.1f);
            statusText = textObj.AddComponent<TextMesh>();
            statusText.text = "Press [K] to Take Out Cursed Key";
            statusText.fontSize = 26;
            statusText.characterSize = 0.095f;
            statusText.anchor = TextAnchor.MiddleCenter;
            statusText.color = new Color(0.85f, 0.55f, 1f, 1f);
            MeshRenderer mr = textObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 12;
        }
    }

    void Update()
    {
        if (!Application.isPlaying || isSequenceRunning || playerTransform == null) return;

        // בודק שהשחקן אכן מחזיק במפתח המקולל של הנתיב שלך (כדי לא להפריע לקוד של השותף!)
        if (!CheckPlayerHasCursedKey())
        {
            if (statusText != null) statusText.gameObject.SetActive(false);
            return;
        }

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        if (statusText != null) statusText.gameObject.SetActive(dist <= interactDistance);

        if (dist <= interactDistance)
        {
            // שלב 1: לחיצה על K מוציאה את המפתח המקולל
            if (!keyIsOut && Input.GetKeyDown(pullKeyButton))
            {
                PullOutCursedKey();
            }
            // שלב 2: לחיצה על E מנסה לפתוח את התיבה עם המפתח המקולל
            else if (keyIsOut && Input.GetKeyDown(tryOpenButton))
            {
                StartCoroutine(CursedKeyShakeAndReturnRoutine());
            }
        }
    }

    void PullOutCursedKey()
    {
        keyIsOut = true;

        // יוצר מפתח סגול-זהוב מרחף ליד השחקן
        visualKeyObj = new GameObject("CursedKeyVisual");
        visualKeyObj.transform.SetParent(playerTransform, false);
        visualKeyObj.transform.localPosition = new Vector3(0.75f, 0.35f, -0.1f);
        visualKeyObj.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

        SpriteRenderer keySr = visualKeyObj.AddComponent<SpriteRenderer>();
        keySr.sprite = CreateCursedKeySprite();
        keySr.sortingOrder = 11;

        if (statusText != null)
        {
            statusText.text = "Cursed Key Ready! Press [E] to Try Opening";
            statusText.color = new Color(1f, 0.85f, 0.35f, 1f);
        }
    }

    IEnumerator CursedKeyShakeAndReturnRoutine()
    {
        isSequenceRunning = true;

        // מזיז את המפתח אל מנעול התיבה בניסיון פתיחה
        if (visualKeyObj != null)
        {
            visualKeyObj.transform.SetParent(null);
            Vector3 startKeyPos = visualKeyObj.transform.position;
            Vector3 lockPos = transform.position + new Vector3(0f, 0.05f, -0.1f);
            float moveT = 0f;
            while (moveT < 0.4f)
            {
                moveT += Time.deltaTime;
                visualKeyObj.transform.position = Vector3.Lerp(startKeyPos, lockPos, moveT / 0.4f);
                yield return null;
            }
        }

        // התיבה נשארת נעולה! הודעת קללה + רעידת עולם
        if (statusText != null)
        {
            statusText.gameObject.SetActive(true);
            statusText.text = "THE CHEST WON'T OPEN!\nTHE KEY IS CURSED!";
            statusText.color = new Color(1f, 0.2f, 0.35f, 1f);
        }

        Camera mainCam = Camera.main;
        Vector3 originalCamPos = mainCam != null ? mainCam.transform.position : Vector3.zero;
        Vector3 originalChestPos = transform.position;

        float elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;

            // מרעיד את המצלמה (העולם כולו רועד) ואת התיבה הנעולה
            float offsetX = Random.Range(-1f, 1f) * shakeIntensity;
            float offsetY = Random.Range(-1f, 1f) * shakeIntensity;

            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(
                    originalCamPos.x + offsetX,
                    originalCamPos.y + offsetY,
                    originalCamPos.z
                );
            }

            transform.position = originalChestPos + new Vector3(offsetX * 0.35f, 0f, 0f);
            yield return null;
        }

        if (mainCam != null) mainCam.transform.position = originalCamPos;
        transform.position = originalChestPos;

        // שומר את מיקום אזור הבחירה במקדשים כדי שהשחקן יחזור בדיוק לשם!
        PlayerPrefs.SetInt("ReturnToTemplesChoice", 1);
        PlayerPrefs.SetFloat("ChoicePosX", templesChoicePosition.x);
        PlayerPrefs.SetFloat("ChoicePosY", templesChoicePosition.y);
        PlayerPrefs.Save();

        SceneManager.LoadScene(templesSceneName);
    }

    bool CheckPlayerHasCursedKey()
    {
        if (playerObj == null) return true;

        MonoBehaviour[] scripts = playerObj.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour script in scripts)
        {
            if (script == null) continue;
            System.Type t = script.GetType();

            string[] possibleNames = new string[] { playerKeyVariableName, "hasKey", "hasCursedKey", "cursedKey", "gotKey" };
            foreach (string varName in possibleNames)
            {
                if (string.IsNullOrEmpty(varName)) continue;

                FieldInfo field = t.GetField(varName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
                if (field != null && field.FieldType == typeof(bool))
                {
                    return (bool)field.GetValue(script);
                }

                PropertyInfo prop = t.GetProperty(varName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
                if (prop != null && prop.PropertyType == typeof(bool))
                {
                    return (bool)prop.GetValue(script, null);
                }
            }
        }

        return true;
    }

    Sprite CreateFallbackChestSprite()
    {
        int w = 64, h = 48;
        Texture2D tex = new Texture2D(w, h);
        Color wood = new Color(0.48f, 0.26f, 0.10f, 1f);
        Color gold = new Color(0.92f, 0.74f, 0.22f, 1f);

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                if (x < 4 || x >= w - 4 || y < 4 || y >= h - 4 || (y >= 26 && y <= 30))
                    tex.SetPixel(x, y, gold);
                else if (x >= 28 && x <= 36 && y >= 22 && y <= 34)
                    tex.SetPixel(x, y, gold);
                else
                    tex.SetPixel(x, y, wood);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 48f);
    }

    Sprite CreateCursedKeySprite()
    {
        int w = 48, h = 24;
        Texture2D tex = new Texture2D(w, h);
        Color cursedPurple = new Color(0.75f, 0.25f, 1.0f, 1f);
        Color darkRim = new Color(0.35f, 0.08f, 0.55f, 1f);

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                float dx = x - 11f;
                float dy = y - 12f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                bool isRing = (dist <= 8f && dist >= 4f);
                bool isShaft = (x >= 18 && x <= 42 && y >= 10 && y <= 14);
                bool isTeeth = ((x >= 34 && x <= 36 || x >= 40 && x <= 42) && y >= 5 && y <= 10);

                if (isRing || isShaft || isTeeth)
                    tex.SetPixel(x, y, (y == 10 || y == 14) ? darkRim : cursedPurple);
                else
                    tex.SetPixel(x, y, Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 48f);
    }
}