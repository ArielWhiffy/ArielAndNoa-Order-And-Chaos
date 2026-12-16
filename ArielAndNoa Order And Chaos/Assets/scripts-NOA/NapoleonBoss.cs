using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class NapoleonBoss : MonoBehaviour
{
    [Header("חיבור ל-UI הדיאלוג שלך")]
    public GameObject dialogueBox;
    public TMP_Text dialogueText;

    [Header("המשפטים של נפוליאון")]
    [TextArea(2, 4)]
    public string[] dialogueLines = new string[]
    {
        "Is this another traveler who has come to steal the key to the treasure?",
        "This key is the last remnant of my fallen Empire. Without it, I am nothing.",
        "To take it, you must strike down a man who has already lost everything.",
        "Will you really stain your hands for a piece of gold?",
        "[Y] Draw your weapon and fight , [N] Spare him and turn back"
    };

    [Header("ציור המפתח שלך (גררי לכאן את התמונה)")]
    public Sprite customKeySprite;
    public float keyScale = 1.0f;

    [Header("הגדרות מעבר סצנות")]
    public string gallerySceneName = "level 1";
    public string treasureSceneName = "TreasureScene";

    [Header("הגדרות קרב ומדדי חיים")]
    public float interactDistance = 3.5f;
    public float bodyCollisionRadius = 1.2f; // מרחק החסימה הפיזית של נפוליאון
    public int napoleonMaxHealth = 4;
    public int playerMaxHealth = 6;
    public float moveSpeed = 2.0f;
    public float playerAttackRange = 3.2f;
    public float swordProjectileSpeed = 5.2f;

    private int currentLineIndex = 0;
    private int napoleonHealth;
    private int playerHealth;

    private Transform playerTransform;
    private maincaracter playerScript;
    private SpriteRenderer napoleonRenderer;
    private SpriteRenderer playerRenderer;
    private Collider2D napoleonCollider;

    private Transform napoleonHpFill;
    private GameObject napoleonHpObj;

    private Transform playerHpFill;
    private GameObject playerHpObj;

    private enum BossState { WaitingForPlayer, Dialogue, Fighting, Crumbling, KeyOnGround, Transitioning }
    private BossState state = BossState.WaitingForPlayer;

    private float playerHitCooldown = 0f;
    private float napoleonAttackTimer = 2.2f;
    private bool isNapoleonBusy = false;
    private Transform spawnedCursedKey;
    private float keyGroundY;
    private float playerStartGroundY;

    private List<GameObject> activeSwords = new List<GameObject>();

    void Start()
    {
        napoleonHealth = napoleonMaxHealth;
        playerHealth = playerMaxHealth;

        napoleonRenderer = GetComponent<SpriteRenderer>();
        if (napoleonRenderer == null) napoleonRenderer = GetComponentInChildren<SpriteRenderer>();

        napoleonCollider = GetComponent<Collider2D>();
        if (napoleonCollider != null)
        {
            // מוודא שהקוליידר מוצק ולא טריגר כדי לחסום מעבר
            napoleonCollider.isTrigger = false;
        }

        if (dialogueBox != null) dialogueBox.SetActive(false);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
            playerStartGroundY = playerTransform.position.y;
            playerScript = player.GetComponent<maincaracter>();
            playerRenderer = player.GetComponent<SpriteRenderer>();
            if (playerRenderer == null) playerRenderer = player.GetComponentInChildren<SpriteRenderer>();
        }

        CreateNapoleonHealthBar();
        CreatePlayerHealthBar();
    }

    void CreateNapoleonHealthBar()
    {
        napoleonHpObj = new GameObject("NapoleonHealthBar");
        napoleonHpObj.transform.SetParent(transform, false);
        napoleonHpObj.transform.localPosition = new Vector3(0f, 2.7f, 0f);

        Vector3 pScale = transform.localScale;
        napoleonHpObj.transform.localScale = new Vector3(
            pScale.x != 0 ? 1f / Mathf.Abs(pScale.x) : 1f,
            pScale.y != 0 ? 1f / Mathf.Abs(pScale.y) : 1f,
            1f
        );

        GameObject bg = new GameObject("HP_Bg");
        bg.transform.SetParent(napoleonHpObj.transform, false);
        bg.transform.localScale = new Vector3(2.2f / 0.64f, 0.25f / 0.64f, 1f);
        SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
        bgSr.sprite = CreateSolidSprite(new Color(0.1f, 0.1f, 0.1f, 0.9f));
        bgSr.sortingOrder = 12;

        GameObject fill = new GameObject("HP_Fill");
        fill.transform.SetParent(bg.transform, false);
        fill.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        fill.transform.localScale = new Vector3(0.95f, 0.75f, 1f);
        SpriteRenderer fillSr = fill.AddComponent<SpriteRenderer>();
        fillSr.sprite = CreateSolidSprite(new Color(0.88f, 0.18f, 0.18f, 1f));
        fillSr.sortingOrder = 13;
        napoleonHpFill = fill.transform;

        napoleonHpObj.SetActive(false);
    }

    void CreatePlayerHealthBar()
    {
        if (playerTransform == null) return;

        playerHpObj = new GameObject("PlayerHealthBar");
        playerHpObj.transform.SetParent(playerTransform, false);
        playerHpObj.transform.localPosition = new Vector3(0f, 1.8f, 0f);

        Vector3 pScale = playerTransform.localScale;
        playerHpObj.transform.localScale = new Vector3(
            pScale.x != 0 ? 1f / Mathf.Abs(pScale.x) : 1f,
            pScale.y != 0 ? 1f / Mathf.Abs(pScale.y) : 1f,
            1f
        );

        GameObject bg = new GameObject("PlayerHP_Bg");
        bg.transform.SetParent(playerHpObj.transform, false);
        bg.transform.localScale = new Vector3(1.8f / 0.64f, 0.22f / 0.64f, 1f);
        SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
        bgSr.sprite = CreateSolidSprite(new Color(0.1f, 0.1f, 0.1f, 0.9f));
        bgSr.sortingOrder = 12;

        GameObject fill = new GameObject("PlayerHP_Fill");
        fill.transform.SetParent(bg.transform, false);
        fill.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        fill.transform.localScale = new Vector3(0.95f, 0.75f, 1f);
        SpriteRenderer fillSr = fill.AddComponent<SpriteRenderer>();
        fillSr.sprite = CreateSolidSprite(new Color(0.20f, 0.85f, 0.35f, 1f));
        fillSr.sortingOrder = 13;
        playerHpFill = fill.transform;

        playerHpObj.SetActive(false);
    }

    void ShowCurrentDialogueLine()
    {
        if (dialogueText == null || dialogueLines.Length == 0) return;

        bool isLastLine = (currentLineIndex >= dialogueLines.Length - 1);
        if (!isLastLine)
        {
            dialogueText.text = dialogueLines[currentLineIndex] + "\n<size=80%><color=#FFD700>(Press [E] to continue)</color></size>";
        }
        else
        {
            dialogueText.text = dialogueLines[currentLineIndex];
        }
    }

    void PreventPlayerWalkThrough()
    {
        // חוסם מעבר רק כשנפוליאון עומד וקיים (לפני שהתפורר לאפר)
        if (state == BossState.Crumbling || state == BossState.KeyOnGround || state == BossState.Transitioning)
            return;

        float diffX = playerTransform.position.x - transform.position.x;
        float distX = Mathf.Abs(diffX);
        float distY = Mathf.Abs(playerTransform.position.y - transform.position.y);

        // אם השחקן בגובה של נפוליאון (לא קפץ גבוה מעליו) וקרוב מדי - עוצר אותו
        if (distX < bodyCollisionRadius && distY < 1.5f)
        {
            float pushDir = diffX >= 0 ? 1f : -1f;
            playerTransform.position = new Vector3(
                transform.position.x + pushDir * bodyCollisionRadius,
                playerTransform.position.y,
                playerTransform.position.z
            );
        }
    }

    void Update()
    {
        if (playerTransform == null) return;

        if (playerHpObj != null && playerHpObj.activeSelf)
        {
            float signX = Mathf.Sign(playerTransform.localScale.x);
            Vector3 s = playerHpObj.transform.localScale;
            playerHpObj.transform.localScale = new Vector3(Mathf.Abs(s.x) * signX, s.y, s.z);
        }

        if (playerHitCooldown > 0f) playerHitCooldown -= Time.deltaTime;
        float distX = Mathf.Abs(playerTransform.position.x - transform.position.x);

        // 1. מחכה שהשחקן יתקרב
        if (state == BossState.WaitingForPlayer)
        {
            if (distX <= interactDistance)
            {
                state = BossState.Dialogue;
                currentLineIndex = 0;
                if (dialogueBox != null) dialogueBox.SetActive(true);
                ShowCurrentDialogueLine();
            }
        }
        // 2. דיאלוג + לחיצה על E להמשך
        else if (state == BossState.Dialogue)
        {
            if (distX > interactDistance + 2.0f)
            {
                state = BossState.WaitingForPlayer;
                if (dialogueBox != null) dialogueBox.SetActive(false);
                return;
            }

            bool isLastLine = (currentLineIndex >= dialogueLines.Length - 1);

            if (!isLastLine)
            {
                if (Input.GetKeyDown(KeyCode.E))
                {
                    currentLineIndex++;
                    ShowCurrentDialogueLine();
                }
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.Y))
                {
                    StartFight();
                }
                else if (Input.GetKeyDown(KeyCode.N))
                {
                    if (dialogueBox != null) dialogueBox.SetActive(false);
                    SceneManager.LoadScene(gallerySceneName);
                }
            }
        }
        // 3. קרב אקטיבי: חרבות נמוכות שאפשר לקפוץ מעליהן (Space) או לחתוך (F)
        else if (state == BossState.Fighting)
        {
            HandleNapoleonCombat(distX);

            if (Input.GetKeyDown(KeyCode.F) && playerHitCooldown <= 0f)
            {
                playerHitCooldown = 0.6f;
                StartCoroutine(DelayedPlayerStrike());
            }
        }
        // 4. המפתח מונח על הרצפה - מחכה שהשחקן ייגש ויגע בו
        else if (state == BossState.KeyOnGround && spawnedCursedKey != null)
        {
            float distToKey = Vector2.Distance(
                new Vector2(playerTransform.position.x, playerTransform.position.y),
                new Vector2(spawnedCursedKey.position.x, spawnedCursedKey.position.y)
            );

            if (distToKey <= 1.15f)
            {
                state = BossState.Transitioning;
                StartCoroutine(PickUpKeyAndChangeScene());
            }
        }

        // מניעת מעבר דרך נפוליאון בסוף העדכון
        PreventPlayerWalkThrough();
    }

    void LateUpdate()
    {
        // גיבוי נוסף למקרה שהתזוזה של השחקן מתבצעת ב-Update של maincaracter
        if (playerTransform != null)
        {
            PreventPlayerWalkThrough();
        }
    }

    IEnumerator DelayedPlayerStrike()
    {
        yield return new WaitForSeconds(0.18f);
        if (state != BossState.Fighting) yield break;

        for (int i = activeSwords.Count - 1; i >= 0; i--)
        {
            if (activeSwords[i] != null)
            {
                float distToSword = Mathf.Abs(playerTransform.position.x - activeSwords[i].transform.position.x);
                if (distToSword <= 2.6f)
                {
                    SpawnHitSparks(activeSwords[i].transform.position, new Color(1f, 0.9f, 0.3f, 1f));
                    Destroy(activeSwords[i]);
                    activeSwords.RemoveAt(i);
                }
            }
        }

        float distX = Mathf.Abs(playerTransform.position.x - transform.position.x);
        if (distX <= playerAttackRange)
        {
            DamageNapoleon();
        }
    }

    void StartFight()
    {
        state = BossState.Fighting;
        if (dialogueText != null)
            dialogueText.text = "Fight! Press [F] to attack or slice swords! Press [Space] to jump over them!";
        if (napoleonHpObj != null) napoleonHpObj.SetActive(true);
        if (playerHpObj != null) playerHpObj.SetActive(true);
    }

    void HandleNapoleonCombat(float distX)
    {
        transform.rotation = Quaternion.identity;

        float dirToPlayer = Mathf.Sign(playerTransform.position.x - transform.position.x);
        float absScaleX = Mathf.Abs(transform.localScale.x);
        transform.localScale = new Vector3(dirToPlayer > 0 ? -absScaleX : absScaleX, transform.localScale.y, transform.localScale.z);

        if (isNapoleonBusy) return;

        if (distX > 4.6f)
        {
            transform.position += new Vector3(dirToPlayer * moveSpeed * Time.deltaTime, 0f, 0f);
        }
        else if (distX < 2.8f)
        {
            transform.position += new Vector3(-dirToPlayer * (moveSpeed * 1.1f) * Time.deltaTime, 0f, 0f);
        }

        napoleonAttackTimer -= Time.deltaTime;
        if (napoleonAttackTimer <= 0f)
        {
            napoleonAttackTimer = 2.8f;
            StartCoroutine(ThrowSwordRoutine(dirToPlayer));
        }
    }

    IEnumerator ThrowSwordRoutine(float dir)
    {
        isNapoleonBusy = true;

        Vector3 origPos = transform.position;
        transform.position = origPos + new Vector3(-dir * 0.35f, 0f, 0f);
        yield return new WaitForSeconds(0.35f);

        transform.position = origPos;

        if (state != BossState.Fighting)
        {
            isNapoleonBusy = false;
            yield break;
        }

        float lowSwordY = playerStartGroundY + 0.15f;
        Vector3 spawnPos = new Vector3(transform.position.x + dir * 0.9f, lowSwordY, 0f);

        GameObject sword = new GameObject("ThrownSword");
        sword.transform.position = spawnPos;
        sword.transform.localScale = new Vector3(1.05f, 1.05f, 1f);

        SpriteRenderer sr = sword.AddComponent<SpriteRenderer>();
        sr.sprite = CreateSwordSprite();
        sr.sortingOrder = 16;

        activeSwords.Add(sword);
        StartCoroutine(FlyAndSpinSword(sword, dir));

        yield return new WaitForSeconds(0.3f);
        isNapoleonBusy = false;
    }

    IEnumerator FlyAndSpinSword(GameObject sword, float dir)
    {
        float lifeTime = 2.8f;
        float elapsed = 0f;

        while (elapsed < lifeTime && sword != null && state == BossState.Fighting)
        {
            elapsed += Time.deltaTime;

            sword.transform.position += new Vector3(dir * swordProjectileSpeed * Time.deltaTime, 0f, 0f);
            sword.transform.Rotate(0f, 0f, -dir * 720f * Time.deltaTime);

            if (playerTransform != null)
            {
                float dx = Mathf.Abs(playerTransform.position.x - sword.transform.position.x);
                float dy = Mathf.Abs(playerTransform.position.y - sword.transform.position.y);

                if (dx < 0.6f && dy < 0.45f)
                {
                    DamagePlayer();
                    activeSwords.Remove(sword);
                    Destroy(sword);
                    yield break;
                }
            }

            yield return null;
        }

        if (sword != null)
        {
            activeSwords.Remove(sword);
            Destroy(sword);
        }
    }

    void SpawnHitSparks(Vector3 pos, Color sparkColor)
    {
        for (int i = 0; i < 8; i++)
        {
            GameObject spark = new GameObject("HitSpark");
            spark.transform.position = pos + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f), 0f);
            spark.transform.localScale = new Vector3(0.14f, 0.14f, 1f);
            SpriteRenderer sr = spark.AddComponent<SpriteRenderer>();
            sr.sprite = CreateSolidSprite(sparkColor);
            sr.sortingOrder = 18;

            Rigidbody2D rb = spark.AddComponent<Rigidbody2D>();
            rb.gravityScale = 1.5f;
            rb.linearVelocity = new Vector2(Random.Range(-3.5f, 3.5f), Random.Range(1.5f, 4.5f));
            Destroy(spark, 0.3f);
        }
    }

    void DamagePlayer()
    {
        if (state != BossState.Fighting) return;

        playerHealth--;
        StartCoroutine(FlashRenderer(playerRenderer, Color.red));
        SpawnHitSparks(playerTransform.position + new Vector3(0f, 0.6f, 0f), Color.red);

        if (playerHpFill != null)
        {
            float ratio = Mathf.Clamp01((float)playerHealth / playerMaxHealth);
            playerHpFill.localScale = new Vector3(0.95f * ratio, 0.75f, 1f);
        }

        if (playerHealth <= 0)
        {
            ClearAllSwords();
            state = BossState.Transitioning;
            StartCoroutine(PlayerDefeatedReturnToTemples());
        }
    }

    void ClearAllSwords()
    {
        foreach (GameObject s in activeSwords)
        {
            if (s != null) Destroy(s);
        }
        activeSwords.Clear();
    }

    IEnumerator PlayerDefeatedReturnToTemples()
    {
        if (dialogueBox != null) dialogueBox.SetActive(true);
        if (dialogueText != null)
            dialogueText.text = "You were defeated! Returning to the temples...";

        yield return new WaitForSeconds(2.0f);
        SceneManager.LoadScene(gallerySceneName);
    }

    void DamageNapoleon()
    {
        napoleonHealth--;
        StartCoroutine(FlashRenderer(napoleonRenderer, Color.red));
        SpawnHitSparks(transform.position + new Vector3(0f, 1.1f, 0f), new Color(1f, 0.85f, 0.2f, 1f));

        if (napoleonHpFill != null)
        {
            float ratio = Mathf.Clamp01((float)napoleonHealth / napoleonMaxHealth);
            napoleonHpFill.localScale = new Vector3(0.95f * ratio, 0.75f, 1f);
        }

        if (napoleonHealth <= 0)
        {
            ClearAllSwords();
            state = BossState.Crumbling;
            if (napoleonCollider != null) napoleonCollider.enabled = false;
            StartCoroutine(CrumbleAndDropKeyToFloor());
        }
    }

    IEnumerator FlashRenderer(SpriteRenderer sr, Color flashColor)
    {
        if (sr != null)
        {
            sr.color = flashColor;
            yield return new WaitForSeconds(0.15f);
            if (sr != null) sr.color = Color.white;
        }
    }

    IEnumerator CrumbleAndDropKeyToFloor()
    {
        isNapoleonBusy = true;
        if (napoleonHpObj != null) napoleonHpObj.SetActive(false);
        if (playerHpObj != null) playerHpObj.SetActive(false);

        if (dialogueText != null)
            dialogueText.text = "Napoleon crumbles to ash...";

        Vector3 ashCenter = transform.position + new Vector3(0f, 1.2f, 0f);

        List<Transform> ashParticles = new List<Transform>();
        List<Vector2> ashVelocities = new List<Vector2>();
        Sprite ashSprite = CreateSolidSprite(new Color(0.25f, 0.22f, 0.28f, 0.9f));

        for (int i = 0; i < 35; i++)
        {
            GameObject p = new GameObject("AshParticle");
            p.transform.position = ashCenter + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-1.0f, 1.0f), 0f);
            float size = Random.Range(0.12f, 0.28f);
            p.transform.localScale = new Vector3(size, size, 1f);

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = ashSprite;
            sr.sortingOrder = 11;

            ashParticles.Add(p.transform);
            ashVelocities.Add(new Vector2(Random.Range(-1.4f, 1.4f), Random.Range(0.5f, 2.2f)));
        }

        float duration = 1.4f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            if (napoleonRenderer != null)
            {
                napoleonRenderer.color = Color.Lerp(Color.gray, new Color(0.2f, 0.15f, 0.25f, 0f), t);
            }

            for (int i = 0; i < ashParticles.Count; i++)
            {
                Vector2 vel = ashVelocities[i];
                vel.y -= 3.5f * Time.deltaTime;
                ashVelocities[i] = vel;
                ashParticles[i].position += (Vector3)(vel * Time.deltaTime);
            }

            yield return null;
        }

        if (napoleonRenderer != null) napoleonRenderer.enabled = false;

        foreach (Transform p in ashParticles)
        {
            if (p != null) Destroy(p.gameObject);
        }

        Vector3 startDropPos = new Vector3(transform.position.x, transform.position.y + 1.6f, 0f);
        keyGroundY = playerStartGroundY - 0.15f;

        GameObject keyObj = new GameObject("CursedKey");
        keyObj.transform.position = startDropPos;
        keyObj.transform.localScale = new Vector3(keyScale, keyScale, 1f);

        SpriteRenderer keySr = keyObj.AddComponent<SpriteRenderer>();
        keySr.sortingOrder = 12;

        if (customKeySprite != null)
        {
            keySr.sprite = customKeySprite;
            GameObject aura = new GameObject("CurseAura");
            aura.transform.SetParent(keyObj.transform, false);
            aura.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            SpriteRenderer auraSr = aura.AddComponent<SpriteRenderer>();
            auraSr.sprite = CreateCurseAuraSprite();
            auraSr.sortingOrder = 11;
        }
        else
        {
            keySr.sprite = CreateDefaultKeySprite();
        }

        spawnedCursedKey = keyObj.transform;

        float fallSpeed = 0f;
        float gravity = 14f;
        int bounces = 0;

        while (bounces < 2)
        {
            fallSpeed -= gravity * Time.deltaTime;
            spawnedCursedKey.position += new Vector3(0f, fallSpeed * Time.deltaTime, 0f);

            if (spawnedCursedKey.position.y <= keyGroundY)
            {
                spawnedCursedKey.position = new Vector3(spawnedCursedKey.position.x, keyGroundY, 0f);
                bounces++;
                fallSpeed = (bounces == 1) ? 3.2f : 0f;
            }
            yield return null;
        }

        if (dialogueText != null)
            dialogueText.text = "His key dropped on the ground! Walk to it to pick it up.";

        state = BossState.KeyOnGround;
    }

    
    IEnumerator PickUpKeyAndChangeScene()
    {
        if (playerScript != null) playerScript.hasKey = true;
        GameProgressData.hasCursedKey = true;

        PlayerPrefs.SetInt("PlayerHasKey", 1);
        PlayerPrefs.SetInt("IsKeyCursed", 1);
        PlayerPrefs.Save();

        if (spawnedCursedKey != null) Destroy(spawnedCursedKey.gameObject);

        if (dialogueBox != null) dialogueBox.SetActive(true);
        if (dialogueText != null)
            dialogueText.text = "You picked up the key... It is cursed!";

        yield return new WaitForSeconds(0.5f);

        SceneManager.LoadScene(treasureSceneName);
    }

    Sprite CreateSolidSprite(Color c)
    {
        Texture2D tex = new Texture2D(32, 32);
        for (int x = 0; x < 32; x++)
            for (int y = 0; y < 32; y++)
                tex.SetPixel(x, y, c);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f);
    }

    Sprite CreateSwordSprite()
    {
        int w = 64;
        int h = 64;
        Texture2D tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Point;

        Color blade = new Color(0.92f, 0.95f, 1.0f, 1f);
        Color edge = new Color(0.65f, 0.75f, 0.85f, 1f);
        Color gold = new Color(0.95f, 0.78f, 0.20f, 1f);
        Color grip = new Color(0.35f, 0.18f, 0.08f, 1f);

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                tex.SetPixel(x, y, Color.clear);

                if (x >= 6 && x <= 16 && y >= 30 && y <= 34)
                    tex.SetPixel(x, y, grip);

                if (x >= 17 && x <= 20 && y >= 22 && y <= 42)
                    tex.SetPixel(x, y, gold);

                if (x >= 21 && x <= 54 && y >= 29 && y <= 35)
                    tex.SetPixel(x, y, y == 32 ? blade : edge);

                if (x > 54 && x <= 60 && Mathf.Abs(y - 32) <= (60 - x) * 0.5f)
                    tex.SetPixel(x, y, blade);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
    }

    Sprite CreateCurseAuraSprite()
    {
        int s = 64;
        Texture2D tex = new Texture2D(s, s);
        for (int x = 0; x < s; x++)
        {
            for (int y = 0; y < s; y++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32)) / 32f;
                float alpha = Mathf.Clamp01(1f - d) * 0.55f;
                tex.SetPixel(x, y, new Color(0.65f, 0.15f, 0.90f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 64f);
    }

    Sprite CreateDefaultKeySprite()
    {
        int w = 64;
        int h = 64;
        Texture2D tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Point;

        Color gold = new Color(1.0f, 0.82f, 0.20f, 1f);
        Color cursePurple = new Color(0.65f, 0.15f, 0.90f, 0.75f);

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                tex.SetPixel(x, y, Color.clear);
                float distToHead = Vector2.Distance(new Vector2(x, y), new Vector2(20, 32));
                if (distToHead < 14f || (x >= 26 && x <= 54 && y >= 27 && y <= 37))
                    tex.SetPixel(x, y, cursePurple);
                if (distToHead <= 10f && distToHead >= 4f)
                    tex.SetPixel(x, y, gold);
                if (x >= 28 && x <= 50 && y >= 30 && y <= 34)
                    tex.SetPixel(x, y, gold);
                if ((x == 42 || x == 48) && y >= 23 && y <= 30)
                    tex.SetPixel(x, y, gold);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
    }
}