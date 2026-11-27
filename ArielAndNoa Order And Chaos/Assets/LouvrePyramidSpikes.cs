using UnityEngine;
using System.Collections.Generic;

public class LouvrePyramidSpikes : MonoBehaviour
{
    [Header("מיקום וכמות פירמידות הלובר על הרצפה")]
    public Vector2 startPosition = new Vector2(-6.5f, -3.1f);
    public int pyramidCount = 3;
    public float spacing = 1.15f;
    public float pyramidSize = 1.0f;

    [Header("לאן השחקן חוזר אם הוא נוגע בפירמידה")]
    public Vector2 safeRespawnPoint = new Vector2(-8.5f, -2.5f);

    private Transform playerTransform;
    private List<Vector3> pyramidPositions = new List<Vector3>();
    private float hitCooldown = 0f;

    void OnEnable()
    {
        BuildPyramidsInScene();
    }

    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && !Application.isPlaying)
            {
                BuildPyramidsInScene();
            }
        };
#endif
    }

    void Start()
    {
        if (transform.parent != null) transform.SetParent(null);
        BuildPyramidsInScene();

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerTransform = player.transform;
    }

    [ContextMenu("Rebuild Louvre Pyramids")]
    public void BuildPyramidsInScene()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        pyramidPositions.Clear();
        Material unlitMat = new Material(Shader.Find("Sprites/Default"));
        Sprite louvreSpr = CreateLouvrePyramidSprite();

        int count = Mathf.Max(1, pyramidCount);
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = new Vector3(startPosition.x + i * spacing, startPosition.y, 0f);
            pyramidPositions.Add(pos);

            GameObject pObj = new GameObject("LouvrePyramidSpike_" + (i + 1));
            pObj.transform.SetParent(transform, false);
            pObj.transform.position = pos;
            pObj.transform.localScale = new Vector3(pyramidSize, pyramidSize, 1f);

            SpriteRenderer sr = pObj.AddComponent<SpriteRenderer>();
            sr.material = unlitMat;
            sr.sprite = louvreSpr;
            sr.sortingOrder = 6;
        }
    }

    void Update()
    {
        if (!Application.isPlaying || playerTransform == null) return;

        if (hitCooldown > 0f)
        {
            hitCooldown -= Time.deltaTime;
            return;
        }

        // בדיקת פגיעה בפירמידה והחזרה לנקודת ההתחלה של המכשול
        for (int i = 0; i < pyramidPositions.Count; i++)
        {
            float dx = Mathf.Abs(playerTransform.position.x - pyramidPositions[i].x);
            float dy = Mathf.Abs(playerTransform.position.y - pyramidPositions[i].y);

            if (dx < 0.42f * pyramidSize && dy < 0.48f * pyramidSize)
            {
                hitCooldown = 0.6f;
                playerTransform.position = new Vector3(safeRespawnPoint.x, safeRespawnPoint.y, playerTransform.position.z);
                break;
            }
        }
    }

    // מצייר פירמידת זכוכית קטנה של מוזיאון הלובר עם מסגרת זהב
    Sprite CreateLouvrePyramidSprite()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size);
        tex.filterMode = FilterMode.Bilinear;

        Color glassBlue = new Color(0.55f, 0.82f, 0.96f, 0.88f);
        Color glassHighlight = new Color(0.85f, 0.96f, 1.0f, 0.95f);
        Color goldFrame = new Color(0.88f, 0.70f, 0.25f, 1f);

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                float normY = (float)y / size;
                float halfWidth = (1f - normY) * (size * 0.46f);
                float distFromCenter = Mathf.Abs(x - size * 0.5f);

                if (distFromCenter > halfWidth)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else if (distFromCenter > halfWidth - 3f || y < 3)
                {
                    // מסגרת זהב חיצונית לפירמידה
                    tex.SetPixel(x, y, goldFrame);
                }
                else if ((x + y) % 10 == 0 || (x - y + 64) % 10 == 0)
                {
                    // קווי רשת הזכוכית של פירמידת הלובר
                    tex.SetPixel(x, y, goldFrame);
                }
                else if (x < size * 0.5f)
                {
                    // צד מואר של הזכוכית
                    tex.SetPixel(x, y, glassHighlight);
                }
                else
                {
                    // צד מוצל של הזכוכית
                    tex.SetPixel(x, y, glassBlue);
                }
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
    }
}