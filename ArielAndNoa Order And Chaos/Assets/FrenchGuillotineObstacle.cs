using UnityEngine;

public class FrenchGuillotineObstacle : MonoBehaviour
{
    [Header("הגדרות תנועה (מבוסס על WaypointFollower)")]
    public Vector2 topPoint = new Vector2(-6.5f, 1.5f);
    public Vector2 bottomPoint = new Vector2(-6.5f, -2.8f);
    public float dropSpeed = 6.0f;
    public float liftSpeed = 2.0f;

    private Vector2 currentTarget;
    private Transform playerTransform;
    private float hitCooldown = 0f;

    void OnEnable()
    {
        BuildVisuals();
    }

    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && !Application.isPlaying)
            {
                BuildVisuals();
            }
        };
#endif
    }

    void Start()
    {
        if (transform.parent != null) transform.SetParent(null);
        BuildVisuals();

        transform.position = topPoint;
        currentTarget = bottomPoint;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) playerTransform = player.transform;
    }

    void BuildVisuals()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        transform.position = topPoint;
        Material unlitMat = new Material(Shader.Find("Sprites/Default"));

        // להב מתכת של גליוטינה צרפתית
        GameObject blade = new GameObject("GuillotineBlade");
        blade.transform.SetParent(transform, false);
        blade.transform.localScale = new Vector3(1.8f, 0.7f, 1f);
        SpriteRenderer sr = blade.AddComponent<SpriteRenderer>();
        sr.material = unlitMat;
        sr.sprite = CreateBladeSprite();
        sr.sortingOrder = 7;

        // קורת עץ עליונה שמחזיקה את הלהב
        GameObject beam = new GameObject("WoodenTopBeam");
        beam.transform.SetParent(transform, false);
        beam.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        beam.transform.localScale = new Vector3(2.0f, 0.25f, 1f);
        SpriteRenderer beamSr = beam.AddComponent<SpriteRenderer>();
        beamSr.material = unlitMat;
        beamSr.sprite = CreateSolidSprite(new Color(0.38f, 0.22f, 0.1f, 1f));
        beamSr.sortingOrder = 8;
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        if (hitCooldown > 0f) hitCooldown -= Time.deltaTime;

        // לוגיקת Waypoint Follower מהמדריך: יורד מהר, עולה לאט
        float speed = (currentTarget == bottomPoint) ? dropSpeed : liftSpeed;
        transform.position = Vector2.MoveTowards(transform.position, currentTarget, speed * Time.deltaTime);

        if (Vector2.Distance(transform.position, currentTarget) < 0.05f)
        {
            currentTarget = (currentTarget == bottomPoint) ? topPoint : bottomPoint;
        }

        // בדיקת פגיעה בשחקן והדיפה אחורה
        if (playerTransform != null && hitCooldown <= 0f)
        {
            float dx = Mathf.Abs(playerTransform.position.x - transform.position.x);
            float dy = Mathf.Abs(playerTransform.position.y - transform.position.y);

            if (dx < 0.95f && dy < 0.55f)
            {
                hitCooldown = 0.8f;
                playerTransform.position += Vector3.left * 1.6f;
            }
        }
    }

    Sprite CreateBladeSprite()
    {
        int w = 64;
        int h = 32;
        Texture2D tex = new Texture2D(w, h);
        Color steel = new Color(0.78f, 0.82f, 0.86f, 1f);
        Color edge = new Color(0.95f, 0.97f, 1f, 1f);

        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                // חיתוך אלכסוני אופייני ללהב גליוטינה
                int cutLine = (int)((float)x / w * 12f);
                if (y < cutLine)
                    tex.SetPixel(x, y, Color.clear);
                else if (y < cutLine + 3)
                    tex.SetPixel(x, y, edge);
                else
                    tex.SetPixel(x, y, steel);
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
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