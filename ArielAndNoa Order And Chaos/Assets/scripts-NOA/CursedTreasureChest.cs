using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

[ExecuteAlways]
public class CursedTreasureChest : MonoBehaviour
{
    [Header("1. Your Key Sprite")]
    public Sprite cursedKeySprite;
    public float keySize = 0.8f;

    [Header("2. Interaction Keys & Distance")]
    public float interactDistance = 2.5f;
    public KeyCode pullKeyButton = KeyCode.K;
    public KeyCode tryOpenButton = KeyCode.E;

    [Header("3. Return to Temples Choice")]
    public string templesSceneName = "level 1";

    [Header("4. Gentle World Shake")]
    public float shakeDuration = 1.4f;
    public float shakeIntensity = 0.08f;

    [Header("5. Chest Visual (Optional)")]
    public Sprite closedChestSprite;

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

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerTransform = player.transform;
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

        // בודק שהשחקן מחזיק במפתח המקולל של הנתיב שלך (כדי לא להפריע לקוד של השותף)
        maincaracter mc = playerTransform.GetComponent<maincaracter>();
        if (mc != null && !mc.hasKey)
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
                StartCoroutine(CursedKeyShakeAndReturnRoutine());
            }
        }
    }

    void PullOutKey()
    {
        keyIsOut = true;

        visualKeyObj = new GameObject("OurCursedKey");
        visualKeyObj.transform.SetParent(playerTransform, false);
        visualKeyObj.transform.localPosition = new Vector3(0.75f, 0.35f, -0.1f);
        visualKeyObj.transform.localScale = new Vector3(keySize, keySize, 1f);

        SpriteRenderer keySr = visualKeyObj.AddComponent<SpriteRenderer>();
        keySr.sprite = cursedKeySprite;
        keySr.sortingOrder = 11;

        if (statusText != null)
        {
            statusText.text = "Press [E] to Open Chest";
            statusText.color = Color.white;
        }
    }

    IEnumerator CursedKeyShakeAndReturnRoutine()
    {
        isSequenceRunning = true;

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

        // התיבה נשארת נעולה!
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

        PlayerPrefs.SetInt("ReturnToTemplesChoice", 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene(templesSceneName);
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