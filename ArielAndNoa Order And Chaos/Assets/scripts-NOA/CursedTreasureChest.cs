using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

[ExecuteAlways]
public class CursedTreasureChest : MonoBehaviour
{
    [Header("1. Key Settings & Sprite")]
    public bool isKeyCursed = true; // יתעדכן אוטומטית לפי נפוליאון או האינדיאני
    public Sprite cursedKeySprite;
    public Sprite normalKeySprite;  // אופציונלי: תמונה למפתח הרגיל של האינדיאני
    public float keySize = 0.8f;

    [Header("2. Interaction Keys & Distance")]
    public float interactDistance = 2.5f;
    public KeyCode pullKeyButton = KeyCode.K;
    public KeyCode tryOpenButton = KeyCode.E;

    [Header("3. Scenes Settings")]
    public string templesSceneName = "level 1"; // חזרה לבחירת מקדשים (כשמקולל)
    public string startSceneName = "MainMenu";  // חזרה להתחלת המשחק (בניצחון)

    [Header("4. Gentle World Shake & Win Delay")]
    public float shakeDuration = 1.4f;
    public float shakeIntensity = 0.08f;
    public float winMessageDuration = 2.5f;

    [Header("5. Chest Visuals (Optional)")]
    public Sprite closedChestSprite;
    public Sprite openChestSprite;

    private Transform playerTransform;
    private SpriteRenderer chestSr;
    private TextMesh statusText;
    private GameObject visualKeyObj;

    private bool keyIsOut = false;
    private bool isSequenceRunning = false;

    void OnEnable()
    {
        SetupChestVisuals();
    }

    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null) SetupChestVisuals();
        };
#endif
    }

    void Start()
    {
        SetupChestVisuals();
        if (!Application.isPlaying) return;

        // בודק אוטומטית אם המפתח שהובא מהסצנה הקודמת מקולל (נפוליאון) או אמיתי (אינדיאני)
        isKeyCursed = GameProgressData.hasCursedKey;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;

            // מוודא שלשחקן יש מפתח גם אחרי מעבר הסצנה
            if (PlayerPrefs.GetInt("PlayerHasKey", 0) == 1)
            {
                maincaracter mc = playerTransform.GetComponent<maincaracter>();
                if (mc != null) mc.hasKey = true;
            }
        }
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
            if (transform.localScale == Vector3.one)
            {
                transform.localScale = new Vector3(1.8f, 1.3f, 1f);
            }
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
            statusText.text = "Press [K] to Take Out Key";
            statusText.fontSize = 26;
            statusText.characterSize = 0.095f;
            statusText.anchor = TextAnchor.MiddleCenter;
            statusText.color = new Color(1f, 0.9f, 0.4f, 1f);
            MeshRenderer mr = textObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 12;
        }
    }

    void Update()
    {
        if (!Application.isPlaying || isSequenceRunning || playerTransform == null) return;

        maincaracter mc = playerTransform.GetComponent<maincaracter>();
        bool hasKey = (mc != null && mc.hasKey) || (PlayerPrefs.GetInt("PlayerHasKey", 0) == 1);

        if (!hasKey)
        {
            if (statusText != null) statusText.gameObject.SetActive(false);
            return;
        }

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        if (statusText != null) statusText.gameObject.SetActive(dist <= interactDistance);

        if (dist <= interactDistance)
        {
            if (!keyIsOut && Input.GetKeyDown(pullKeyButton))
            {
                PullOutKey();
            }
            else if (keyIsOut && Input.GetKeyDown(tryOpenButton))
            {
                if (isKeyCursed)
                {
                    StartCoroutine(CursedKeyShakeAndReturnRoutine());
                }
                else
                {
                    StartCoroutine(VictoryAndRestartRoutine());
                }
            }
        }
    }

    void PullOutKey()
    {
        keyIsOut = true;

        visualKeyObj = new GameObject("OurKey");
        visualKeyObj.transform.SetParent(playerTransform, false);
        visualKeyObj.transform.localPosition = new Vector3(0.75f, 0.35f, -0.1f);
        visualKeyObj.transform.localScale = new Vector3(keySize, keySize, 1f);

        SpriteRenderer keySr = visualKeyObj.AddComponent<SpriteRenderer>();
        // אם המפתח לא מקולל והוגדרה תמונה למפתח רגיל - יציג אותה, אחרת יציג את הברירת מחדל
        if (!isKeyCursed && normalKeySprite != null)
            keySr.sprite = normalKeySprite;
        else
            keySr.sprite = cursedKeySprite;

        keySr.sortingOrder = 11;

        if (statusText != null)
        {
            statusText.text = "Press [E] to Open Chest";
            statusText.color = Color.white;
        }
    }

    // שגרה 1: המפתח של נפוליאון מקולל
    IEnumerator CursedKeyShakeAndReturnRoutine()
    {
        isSequenceRunning = true;
        yield return StartCoroutine(MoveKeyToLock());

        if (statusText != null)
        {
            statusText.gameObject.SetActive(true);
            statusText.text = "CURSED KEY! The chest won't open!";
            statusText.color = new Color(1f, 0.3f, 0.3f, 1f);
        }

        Camera mainCam = Camera.main;
        Vector3 originalCamPos = mainCam != null ? mainCam.transform.position : Vector3.zero;
        Vector3 originalChestPos = transform.position;

        float elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;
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

            transform.position = originalChestPos + new Vector3(offsetX * 0.4f, 0f, 0f);
            yield return null;
        }

        if (mainCam != null) mainCam.transform.position = originalCamPos;
        transform.position = originalChestPos;

        // מאפס את המפתח לקראת הניסיון במקדש של האינדיאני
        GameProgressData.hasCursedKey = false;
        PlayerPrefs.SetInt("PlayerHasKey", 0);
        PlayerPrefs.SetInt("ReturnToTemplesChoice", 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene(templesSceneName);
    }

    // שגרה 2: המפתח של האינדיאני תקין - ניצחון וחזרה להתחלה
    IEnumerator VictoryAndRestartRoutine()
    {
        isSequenceRunning = true;
        yield return StartCoroutine(MoveKeyToLock());

        if (visualKeyObj != null) Destroy(visualKeyObj);
        if (openChestSprite != null && chestSr != null)
        {
            chestSr.sprite = openChestSprite;
        }

        if (statusText != null)
        {
            statusText.gameObject.SetActive(true);
            statusText.text = "VICTORY! You opened the treasure chest!";
            statusText.color = new Color(0.3f, 1f, 0.4f, 1f);
        }

        yield return new WaitForSeconds(winMessageDuration);

        // איפוס מלא לקראת משחק חדש
        GameProgressData.hasCursedKey = false;
        PlayerPrefs.SetInt("PlayerHasKey", 0);
        PlayerPrefs.SetInt("ReturnToTemplesChoice", 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene(startSceneName);
    }

    IEnumerator MoveKeyToLock()
    {
        if (visualKeyObj != null)
        {
            visualKeyObj.transform.SetParent(null);
            Vector3 startKeyPos = visualKeyObj.transform.position;
            Vector3 lockPos = transform.position + new Vector3(0f, 0.05f, -0.1f);
            float moveT = 0f;
            while (moveT < 0.35f)
            {
                moveT += Time.deltaTime;
                visualKeyObj.transform.position = Vector3.Lerp(startKeyPos, lockPos, moveT / 0.35f);
                yield return null;
            }
        }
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
}