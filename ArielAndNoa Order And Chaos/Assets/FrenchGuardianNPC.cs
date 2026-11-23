using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

[ExecuteAlways]
public class FrenchGuardianNPC : MonoBehaviour
{
    [Header("הגדרות מעבר סצנות")]
    public string gallerySceneName = "level 1";         // הסצנה עם הצ'ק פוינט והתמונות
    public string treasureSceneName = "TreasureScene";  // סצנת האוצרות

    [Header("הגדרות דיאלוג ובחירה")]
    public float interactDistance = 3.5f;
    [TextArea(2, 4)]
    public string dialogueLine = "המפתח לאוצר נמצא אצלי... רק מי שיביס אותי בקרב יקבל אותו!";
    public string choiceText = "[E] להילחם ולקחת את המפתח   |   [N] לוותר ולחזור אחורה";
    public float dialogueHeightOffset = 3.6f; // גובה הבועה מעל רגלי הגנרל

    [Header("הגדרות קרב")]
    public int maxHealth = 3;
    public float attackRange = 2.8f;
    public KeyCode attackKey = KeyCode.Space;

    private int currentHealth;
    private Transform playerTransform;
    private SpriteRenderer existingCharacterRenderer;
    private Transform healthBarFill;
    private GameObject healthBarContainer;
    private GameObject dialogueBoxObj;
    private TextMesh dialogueTextMesh;

    private enum NPCState { Idle, DialogueChoice, Fighting, Defeated }
    private NPCState currentState = NPCState.Idle;
    private float hitCooldown = 0f;
    private float guardianAttackTimer = 0f;

    void OnEnable()
    {
        BuildOverlaysOnly();
    }

    void Start()
    {
        BuildOverlaysOnly();
        currentHealth = maxHealth;
        currentState = NPCState.Idle;

        if (!Application.isPlaying) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }

    public void BuildOverlaysOnly()
    {
        // מוצא את ה-SpriteRenderer של הדמות שכבר שמת בסצנה (מבלי למחוק אותה!)
        existingCharacterRenderer = GetComponent<SpriteRenderer>();
        if (existingCharacterRenderer == null)
        {
            existingCharacterRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        // מנקה רק את תוספות ה-UI שהסקריפט יצר בעבר (מד חיים ובועת דיאלוג)
        Transform oldHp = transform.Find("NPC_HealthBar");
        if (oldHp != null)
        {
            if (Application.isPlaying) Destroy(oldHp.gameObject);
            else DestroyImmediate(oldHp.gameObject);
        }

        Transform oldDlg = transform.Find("NPC_DialogueBox");
        if (oldDlg != null)
        {
            if (Application.isPlaying) Destroy(oldDlg.gameObject);
            else DestroyImmediate(oldDlg.gameObject);
        }

        // 1. מד חיים מעל הכובע של הגנרל
        healthBarContainer = new GameObject("NPC_HealthBar");
        healthBarContainer.transform.SetParent(transform, false);
        healthBarContainer.transform.localPosition = new Vector3(0f, dialogueHeightOffset - 0.85f, 0f);

        // מאפס קנה מידה ביחס להורה כדי שמד החיים לא יתעוות אם הדמות הוגדלה/הוקטנה
        Vector3 parentScale = transform.localScale;
        float invX = parentScale.x != 0 ? 1f / Mathf.Abs(parentScale.x) : 1f;
        float invY = parentScale.y != 0 ? 1f / Mathf.Abs(parentScale.y) : 1f;
        healthBarContainer.transform.localScale = new Vector3(invX, invY, 1f);

        GameObject hpBg = new GameObject("HealthBarBg");
        hpBg.transform.SetParent(healthBarContainer.transform, false);
        hpBg.transform.localScale = new Vector3(2.0f / 0.64f, 0.26f / 0.64f, 1f);
        SpriteRenderer hpBgSr = hpBg.AddComponent<SpriteRenderer>();
        hpBgSr.sprite = CreateBoxSprite(new Color(0.12f, 0.12f, 0.12f, 0.9f), Color.black);
        hpBgSr.sortingOrder = 10;

        GameObject hpFill = new GameObject("HealthBarFill");
        hpFill.transform.SetParent(hpBg.transform, false);
        hpFill.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        hpFill.transform.localScale = new Vector3(0.94f, 0.75f, 1f);
        SpriteRenderer hpFillSr = hpFill.AddComponent<SpriteRenderer>();
        hpFillSr.sprite = CreateBoxSprite(new Color(0.88f, 0.18f, 0.18f, 1f), new Color(0.88f, 0.18f, 0.18f, 1f));
        hpFillSr.sortingOrder = 11;
        healthBarFill = hpFill.transform;

        if (Application.isPlaying) healthBarContainer.SetActive(false);

        // 2. חלון דיאלוג ובחירה מעל הראש
        dialogueBoxObj = new GameObject("NPC_DialogueBox");
        dialogueBoxObj.transform.SetParent(transform, false);
        dialogueBoxObj.transform.localPosition = new Vector3(-0.6f, dialogueHeightOffset, 0f);
        dialogueBoxObj.transform.localScale = new Vector3(invX, invY, 1f);

        GameObject bg = new GameObject("DialogueBg");
        bg.transform.SetParent(dialogueBoxObj.transform, false);
        bg.transform.localPosition = new Vector3(0f, 0f, 0.05f);
        bg.transform.localScale = new Vector3(7.6f / 0.64f, 1.55f / 0.64f, 1f);

        SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
        bgSr.sprite = CreateBoxSprite(new Color(0.08f, 0.09f, 0.14f, 0.94f), new Color(0.85f, 0.68f, 0.25f, 1f));
        bgSr.sortingOrder = 15;

        GameObject txtObj = new GameObject("DialogueText");
        txtObj.transform.SetParent(dialogueBoxObj.transform, false);
        txtObj.transform.localPosition = Vector3.zero;
        txtObj.transform.localScale = new Vector3(0.075f, 0.075f, 1f);

        dialogueTextMesh = txtObj.AddComponent<TextMesh>();
        dialogueTextMesh.fontSize = 32;
        dialogueTextMesh.anchor = TextAnchor.MiddleCenter;
        dialogueTextMesh.alignment = TextAlignment.Center;
        dialogueTextMesh.color = Color.white;
        dialogueTextMesh.text = FormatHebrewMultiline(dialogueLine + "\n" + choiceText);

        MeshRenderer mr = txtObj.GetComponent<MeshRenderer>();
        if (mr != null) mr.sortingOrder = 16;

        if (Application.isPlaying)
        {
            dialogueBoxObj.SetActive(false);
        }
    }

    string FormatHebrewMultiline(string raw)
    {
        string[] lines = raw.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            char[] arr = lines[i].ToCharArray();
            System.Array.Reverse(arr);
            lines[i] = new string(arr);
        }
        return string.Join("\n", lines);
    }

    Sprite CreateBoxSprite(Color fill, Color border)
    {
        int s = 64;
        Texture2D tex = new Texture2D(s, s);
        for (int x = 0; x < s; x++)
        {
            for (int y = 0; y < s; y++)
            {
                if (x < 3 || x >= s - 3 || y < 4 || y >= s - 4)
                    tex.SetPixel(x, y, border);
                else
                    tex.SetPixel(x, y, fill);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
    }

    void Update()
    {
        if (!Application.isPlaying || playerTransform == null) return;

        if (hitCooldown > 0f) hitCooldown -= Time.deltaTime;
        float distX = Mathf.Abs(playerTransform.position.x - transform.position.x);

        if (currentState == NPCState.Idle)
        {
            if (distX <= interactDistance)
            {
                currentState = NPCState.DialogueChoice;
                dialogueBoxObj.SetActive(true);
            }
        }
        else if (currentState == NPCState.DialogueChoice)
        {
            if (distX > interactDistance + 1.5f)
            {
                currentState = NPCState.Idle;
                dialogueBoxObj.SetActive(false);
                return;
            }

            // E = להילחם
            if (Input.GetKeyDown(KeyCode.E))
            {
                StartBattle();
            }
            // N = לוותר ולחזור לצ'ק פוינט שלפני התמונות
            else if (Input.GetKeyDown(KeyCode.N) || Input.GetKeyDown(KeyCode.Escape))
            {
                SceneManager.LoadScene(gallerySceneName);
            }
        }
        else if (currentState == NPCState.Fighting)
        {
            float dirX = Mathf.Sign(playerTransform.position.x - transform.position.x);
            if (distX > 1.6f)
            {
                transform.position += new Vector3(dirX * 1.8f * Time.deltaTime, 0f, 0f);
            }

            guardianAttackTimer += Time.deltaTime;
            if (guardianAttackTimer >= 2.0f && distX < 2.0f)
            {
                guardianAttackTimer = 0f;
                playerTransform.position += new Vector3(dirX * 1.6f, 0f, 0f);
                StartCoroutine(FlashColor(new Color(1f, 0.85f, 0.2f, 1f)));
            }

            if ((Input.GetKeyDown(attackKey) || Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0)) && hitCooldown <= 0f)
            {
                if (distX <= attackRange)
                {
                    TakeDamage();
                    hitCooldown = 0.35f;
                }
            }
        }
    }

    void StartBattle()
    {
        currentState = NPCState.Fighting;
        dialogueTextMesh.text = FormatHebrewMultiline("קרב! לחץ רווח / F / עכבר כדי לתקוף!");
        if (healthBarContainer != null)
        {
            healthBarContainer.SetActive(true);
        }
    }

    void TakeDamage()
    {
        currentHealth--;
        StartCoroutine(FlashColor(Color.red));

        if (healthBarFill != null)
        {
            float ratio = Mathf.Clamp01((float)currentHealth / maxHealth);
            healthBarFill.localScale = new Vector3(0.94f * ratio, 0.75f, 1f);
        }

        if (currentHealth <= 0)
        {
            currentState = NPCState.Defeated;
            StartCoroutine(VictoryAndCurseSequence());
        }
    }

    IEnumerator FlashColor(Color c)
    {
        if (existingCharacterRenderer != null)
        {
            existingCharacterRenderer.color = c;
            yield return new WaitForSeconds(0.15f);
            existingCharacterRenderer.color = Color.white;
        }
    }

    IEnumerator VictoryAndCurseSequence()
    {
        GameProgressData.hasCursedKey = true;

        if (existingCharacterRenderer != null)
            existingCharacterRenderer.color = new Color(0.65f, 0.25f, 0.95f, 0.7f);

        dialogueBoxObj.SetActive(true);
        dialogueTextMesh.color = new Color(0.85f, 0.45f, 1f, 1f);
        dialogueTextMesh.text = FormatHebrewMultiline("השגת מפתח... אך הוא מקולל!\nעובר לסצנת האוצרות...");

        yield return new WaitForSeconds(2.5f);

        SceneManager.LoadScene(treasureSceneName);
    }
}