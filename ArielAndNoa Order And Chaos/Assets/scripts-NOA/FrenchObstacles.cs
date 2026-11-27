using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class FrenchObstacles : MonoBehaviour
{
    [Header("מכשול 1: גשר בגטים מרחפים באוויר")]
    public bool enableFloatingBaguettes = true;
    public Vector2 bridgeStartPosition = new Vector2(-3.5f, -2.0f);
    public int floatingBaguetteCount = 3;
    public float bridgeSpacing = 2.6f;
    public float bobAmplitude = 0.45f; // כמה הבגטים עולים ויורדים

    [Header("מכשול 2: בגטים נופלים מהשמיים")]
    public bool enableFallingBaguettes = true;
    public Vector2 dropZoneStart = new Vector2(2.5f, 2.5f);
    public int dropZonesCount = 2;
    public float dropZoneSpacing = 2.8f;
    public float groundY = -3.5f;
    public float fallInterval = 2.4f;
    public float fallSpeed = 5.5f;

    private Transform playerTransform;
    private List<Transform> floatingBaguettes = new List<Transform>();
    private List<Vector3> floatingBasePos = new List<Vector3>();

    private List<Vector2> dropPositions = new List<Vector2>();
    private List<Transform> activeFallingBaguettes = new List<Transform>();
    private Sprite cachedBaguetteSprite;
    private Sprite cachedCrumbSprite;
    private float knockbackCooldown = 0f;

    void OnEnable()
    {
        BuildPreviewInScene();
    }

    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && !Application.isPlaying)
            {
                BuildPreviewInScene();
            }
        };
#endif
    }

    void Start()
    {
        BuildPreviewInScene();

        if (!Application.isPlaying) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }

        if (enableFallingBaguettes && dropPositions.Count > 0)
        {
            StartCoroutine(SpawnFallingBaguettesRoutine());
        }
    }

    [ContextMenu("Rebuild French Obstacles")]
    public void BuildPreviewInScene()
    {
        // מנקה אובייקטים קודמים כדי שלא יהיו כפילויות
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        floatingBaguettes.Clear();
        floatingBasePos.Clear();
        dropPositions.Clear();

        cachedBaguetteSprite = CreateBaguetteSprite();
        cachedCrumbSprite = CreateSolidSprite(new Color(0.92f, 0.72f, 0.35f, 1f));
        Material unlitMat = new Material(Shader.Find("Sprites/Default"));

        // 1. בניית הבגטים המרחפים (נראה מיד בסצנה!)
        if (enableFloatingBaguettes)
        {
            for (int i = 0; i < floatingBaguetteCount; i++)
            {
                Vector3 pos = new Vector3(
                    bridgeStartPosition.x + i * bridgeSpacing,
                    bridgeStartPosition.y + (i % 2 == 1 ? 0.5f : 0f),
                    0f
                );

                GameObject bagObj = new GameObject("FloatingBaguette_" + (i + 1));
                bagObj.transform.SetParent(transform, false);
                bagObj.transform.position = pos;
                bagObj.transform.localScale = new Vector3(1.8f, 0.9f, 1f);

                SpriteRenderer sr = bagObj.AddComponent<SpriteRenderer>();
                sr.material = unlitMat;
                sr.sprite = cachedBaguetteSprite;
                sr.sortingOrder = 6;

                // מוסיף Collider כדי שהשחקן יוכל לעמוד ולקפוץ על הבגטים
                BoxCollider2D col = bagObj.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.3f, 0.45f);

                floatingBaguettes.Add(bagObj.transform);
                floatingBasePos.Add(pos);
            }
        }

        // 2. בניית נקודות הנפילה וסימני האזהרה על הרצפה (נראה מיד בסצנה!)
        if (enableFallingBaguettes)
        {
            Sprite warningSpr = CreateWarningMarkSprite();

            for (int i = 0; i < dropZonesCount; i++)
            {
                float xPos = dropZoneStart.x + i * dropZoneSpacing;
                dropPositions.Add(new Vector2(xPos, dropZoneStart.y));

                // סמן מטרה קטן על הרצפה איפה שהבגט נוחת
                GameObject targetMark = new GameObject("BaguetteLandingMark_" + (i + 1));
                targetMark.transform.SetParent(transform, false);
                targetMark.transform.position = new Vector3(xPos, groundY + 0.05f, 0f);
                targetMark.transform.localScale = new Vector3(1.1f, 0.35f, 1f);

                SpriteRenderer markSr = targetMark.AddComponent<SpriteRenderer>();
                markSr.material = unlitMat;
                markSr.sprite = warningSpr;
                markSr.sortingOrder = 4;

                // במצב עריכה מציג בגט לדוגמה באוויר כדי שתראי איפה הם נופלים
                if (!Application.isPlaying)
                {
                    GameObject previewBag = new GameObject("PreviewFallingBaguette_" + (i + 1));
                    previewBag.transform.SetParent(transform, false);
                    previewBag.transform.position = new Vector3(xPos, dropZoneStart.y, 0f);
                    previewBag.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                    previewBag.transform.localScale = new Vector3(1.4f, 0.85f, 1f);

                    SpriteRenderer pSr = previewBag.AddComponent<SpriteRenderer>();
                    pSr.material = unlitMat;
                    pSr.sprite = cachedBaguetteSprite;
                    pSr.sortingOrder = 7;
                }
            }
        }
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        if (knockbackCooldown > 0f) knockbackCooldown -= Time.deltaTime;

        // תנועת ריחוף עדינה של גשר הבגטים
        for (int i = 0; i < floatingBaguettes.Count; i++)
        {
            if (floatingBaguettes[i] == null) continue;
            float offset = Mathf.Sin(Time.time * 2.2f + i * 1.5f) * bobAmplitude;
            floatingBaguettes[i].position = new Vector3(
                floatingBasePos[i].x,
                floatingBasePos[i].y + offset,
                0f
            );
        }

        // תנועת הבגטים הנופלים ובדיקת פגיעה בשחקן
        for (int i = activeFallingBaguettes.Count - 1; i >= 0; i--)
        {
            Transform b = activeFallingBaguettes[i];
            if (b == null)
            {
                activeFallingBaguettes.RemoveAt(i);
                continue;
            }

            b.position += Vector3.down * fallSpeed * Time.deltaTime;

            // בדיקת פגיעה בשחקן
            if (playerTransform != null && knockbackCooldown <= 0f)
            {
                float dx = Mathf.Abs(playerTransform.position.x - b.position.x);
                float dy = Mathf.Abs(playerTransform.position.y - b.position.y);

                if (dx < 0.65f && dy < 0.85f)
                {
                    knockbackCooldown = 0.85f;
                    SpawnBreadCrumbs(b.position);
                    float pushDir = Mathf.Sign(playerTransform.position.x - b.position.x);
                    if (pushDir == 0f) pushDir = -1f;
                    StartCoroutine(PushPlayerBack(pushDir));

                    activeFallingBaguettes.RemoveAt(i);
                    Destroy(b.gameObject);
                    continue;
                }
            }

            // כשהבגט פוגע ברצפה הוא מתפרק לפירורים
            if (b.position.y <= groundY + 0.3f)
            {
                SpawnBreadCrumbs(b.position);
                activeFallingBaguettes.RemoveAt(i);
                Destroy(b.gameObject);
            }
        }
    }

    IEnumerator SpawnFallingBaguettesRoutine()
    {
        int index = 0;
        while (true)
        {
            if (dropPositions.Count > 0)
            {
                Vector2 spawnPos = dropPositions[index % dropPositions.Count];
                GameObject bag = new GameObject("FallingBaguette");
                bag.transform.SetParent(transform, false);
                bag.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
                bag.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                bag.transform.localScale = new Vector3(1.4f, 0.85f, 1f);

                SpriteRenderer sr = bag.AddComponent<SpriteRenderer>();
                sr.sprite = cachedBaguetteSprite;
                sr.sortingOrder = 7;

                activeFallingBaguettes.Add(bag.transform);
                index++;
            }

            yield return new WaitForSeconds(fallInterval);
        }
    }

    IEnumerator PushPlayerBack(float dir)
    {
        float t = 0f;
        while (t < 0.2f && playerTransform != null)
        {
            t += Time.deltaTime;
            playerTransform.position += new Vector3(dir * 5.2f * Time.deltaTime, 0f, 0f);
            yield return null;
        }
    }

    void SpawnBreadCrumbs(Vector3 pos)
    {
        for (int i = 0; i < 8; i++)
        {
            GameObject c = new GameObject("BreadCrumb");
            c.transform.position = pos;
            c.transform.localScale = new Vector3(0.11f, 0.11f, 1f);
            SpriteRenderer sr = c.AddComponent<SpriteRenderer>();
            sr.sprite = cachedCrumbSprite;
            sr.sortingOrder = 14;

            Rigidbody2D rb = c.AddComponent<Rigidbody2D>();
            rb.gravityScale = 1.5f;
            rb.linearVelocity = new Vector2(Random.Range(-3f, 3f), Random.Range(2f, 4.5f));
            Destroy(c, 0.4f);
        }
    }

    Sprite CreateBaguetteSprite()
    {
        int w = 96;
        int h = 48;
        Texture2D tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Bilinear;

        Color crust = new Color(0.84f, 0.56f, 0.22f, 1f);
        Color darkCrust = new Color(0.62f, 0.38f, 0.12f, 1f);
        Color slash = new Color(0.96f, 0.84f, 0.58f, 1f);

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                float nx = (x - w * 0.5f) / (w * 0.46f);
                float ny = (y - h * 0.5f) / (h * 0.32f);
                float dist = nx * nx + ny * ny;

                if (dist > 1.0f)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else if (dist > 0.82f)
                {
                    tex.SetPixel(x, y, darkCrust);
                }
                else
                {
                    int diag = (x + y) % 18;
                    if (diag >= 0 && diag <= 3 && Mathf.Abs(ny) < 0.65f && Mathf.Abs(nx) < 0.75f)
                        tex.SetPixel(x, y, slash);
                    else
                        tex.SetPixel(x, y, crust);
                }
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
    }

    Sprite CreateWarningMarkSprite()
    {
        int w = 64;
        int h = 32;
        Texture2D tex = new Texture2D(w, h);
        tex.filterMode = FilterMode.Bilinear;

        Color c = new Color(0.85f, 0.25f, 0.2f, 0.55f);

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                float nx = (x - w * 0.5f) / (w * 0.48f);
                float ny = (y - h * 0.5f) / (h * 0.45f);
                tex.SetPixel(x, y, (nx * nx + ny * ny <= 1f) ? c : Color.clear);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
    }

    Sprite CreateSolidSprite(Color c)
    {
        Texture2D tex = new Texture2D(16, 16);
        for (int x = 0; x < 16; x++)
            for (int y = 0; y < 16; y++)
                tex.SetPixel(x, y, c);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}