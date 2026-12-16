using UnityEngine;
using System.Collections;

public class ClickExplosion : MonoBehaviour
{
    public ParticleSystem explosionParticles;

    [Header("הגדרות השמש והמעבר")]
    public Camera mainCamera;
    public GameObject sunObject;
    public int totalClicksToGalaxy = 5;

    [Header("הגדרות טקסט הנחיה (ללא Canvas)")]
    public string promptMessage = "Click the screen!";
    public int promptFontSize = 36;
    public float promptYOffset = 150f; // מרחק ממרכז המסך (חיובי = למטה, שלילי = למעלה)

    [Header("הגדרות גלקסיה ומוזיקה")]
    public Color galaxyBackgroundColor = new Color(0.01f, 0.01f, 0.05f);
    public AudioSource backgroundMusic;
    public GameObject groundObject;
    public maincaracter playerCharacter;

    [Header("הגדרות מעקב מצלמה")]
    public float cameraSmoothSpeed = 5f;
    public float fixedCameraY = -1.5f; // ערך שלילי מנמיך את המצלמה לכיוון הרצפה

    private int clickCount = 0;
    private bool galaxyActivated = false;
    private bool canFollowPlayer = false;
    private bool hasPlayerStartedWalking = false;
    private GameObject backgroundStarsObject;
    private GUIStyle promptStyle;

    // מתחלף רק בין צהוב ללבן בכל לחיצה
    private Color[] textColors = new Color[]
    {
        Color.yellow,
        Color.white
    };
    private Color currentPromptColor;

    void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        currentPromptColor = textColors[0]; // מתחיל בצהוב

        if (explosionParticles != null)
        {
            var main = explosionParticles.main;
            main.playOnAwake = false;

            var emission = explosionParticles.emission;
            emission.rateOverTime = 0;

            explosionParticles.Stop();
        }

        if (groundObject != null)
        {
            groundObject.SetActive(false);
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (!galaxyActivated)
            {
                Vector3 mousePos = Input.mousePosition;
                mousePos.z = 10f;
                Vector3 worldPos = mainCamera.ScreenToWorldPoint(mousePos);

                if (explosionParticles != null)
                {
                    explosionParticles.transform.position = worldPos;
                    explosionParticles.Emit(20);
                }

                clickCount++;

                // מחליף בין צהוב ללבן בכל לחיצה
                currentPromptColor = textColors[clickCount % textColors.Length];

                if (clickCount >= totalClicksToGalaxy)
                {
                    galaxyActivated = true;
                    StartCoroutine(TransitionToGalaxy());
                }
            }
        }

        // בודק אם השחקן התחיל ללכת ימינה או שמאלה אחרי שנחת
        if (canFollowPlayer && !hasPlayerStartedWalking)
        {
            if (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.01f)
            {
                hasPlayerStartedWalking = true;
            }
        }
    }

    void OnGUI()
    {
        // מציג את הטקסט כל עוד המעבר לגלקסיה לא הופעל
        if (!galaxyActivated)
        {
            if (promptStyle == null)
            {
                promptStyle = new GUIStyle(GUI.skin.label);
                promptStyle.alignment = TextAnchor.MiddleCenter;
                promptStyle.fontStyle = FontStyle.Bold;
            }

            promptStyle.fontSize = promptFontSize;
            promptStyle.normal.textColor = currentPromptColor;

            float width = 600f;
            float height = 100f;
            float x = (Screen.width - width) / 2f;
            float y = (Screen.height - height) / 2f + promptYOffset;

            GUI.Label(new Rect(x, y, width, height), promptMessage, promptStyle);
        }
    }

    void LateUpdate()
    {
        // המצלמה נשארת סטטית בהתחלה, ומתיישרת ועוקבת רק מרגע שהשחקן מתחיל ללכת!
        if (hasPlayerStartedWalking && playerCharacter != null && mainCamera != null)
        {
            Vector3 targetPosition = new Vector3(
                playerCharacter.transform.position.x,
                fixedCameraY,
                playerCharacter.transform.position.z - 10f
            );

            mainCamera.transform.position = Vector3.Lerp(
                mainCamera.transform.position,
                targetPosition,
                cameraSmoothSpeed * Time.deltaTime
            );
        }
    }

    IEnumerator TransitionToGalaxy()
    {
        if (backgroundMusic != null)
        {
            StartCoroutine(FadeOutMusic(1.5f));
        }

        mainCamera.backgroundColor = galaxyBackgroundColor;
        CreateScreenFullOfTwinklingStars();

        float screenHeight = mainCamera.orthographicSize;
        float screenWidth = screenHeight * mainCamera.aspect;
        Vector3 targetPosition = new Vector3(screenWidth * 1.8f, screenHeight * 1.8f, 0f);
        Vector3 targetScale = Vector3.one * 0.6f;

        if (sunObject != null)
        {
            Vector3 startPosition = sunObject.transform.position;
            Vector3 startScale = sunObject.transform.localScale;

            float duration = 2.2f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                t = Mathf.SmoothStep(0f, 1f, t);

                sunObject.transform.position = Vector3.Lerp(startPosition, targetPosition, t);
                sunObject.transform.localScale = Vector3.Lerp(startScale, targetScale, t);

                yield return null;
            }
        }

        if (groundObject != null)
        {
            groundObject.SetActive(true);

            if (playerCharacter != null)
            {
                float groundYPos = groundObject.transform.position.y;
                playerCharacter.StartFallingEntry(groundYPos);
            }
        }

        yield return new WaitForSeconds(2.0f);

        if (backgroundStarsObject != null)
        {
            ParticleSystem ps = backgroundStarsObject.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                float fadeDuration = 2f;
                float elapsedFade = 0f;
                var mainModule = ps.main;
                Color initialColor = mainModule.startColor.color;

                while (elapsedFade < fadeDuration)
                {
                    elapsedFade += Time.deltaTime;
                    float alpha = Mathf.Lerp(1f, 0f, elapsedFade / fadeDuration);
                    mainModule.startColor = new Color(initialColor.r, initialColor.g, initialColor.b, alpha);
                    yield return null;
                }

                Destroy(backgroundStarsObject);
            }
        }

        canFollowPlayer = true;
    }

    IEnumerator FadeOutMusic(float fadeDuration)
    {
        float startVolume = backgroundMusic.volume;

        while (backgroundMusic.volume > 0)
        {
            backgroundMusic.volume -= startVolume * Time.deltaTime / fadeDuration;
            yield return null;
        }

        backgroundMusic.Stop();
        backgroundMusic.volume = startVolume;
    }

    void CreateScreenFullOfTwinklingStars()
    {
        backgroundStarsObject = new GameObject("BackgroundTwinklingStars");
        backgroundStarsObject.transform.position = new Vector3(0, 0, 5f);

        ParticleSystem ps = backgroundStarsObject.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.playOnAwake = false;
        main.startColor = Color.white;
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
        main.startLifetime = 100f;
        main.maxParticles = 300;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(mainCamera.orthographicSize * mainCamera.aspect * 2f, mainCamera.orthographicSize * 2f, 1f);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;

        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(Color.white, 0.0f),
                new GradientColorKey(Color.white, 1.0f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(0.2f, 0.0f),
                new GradientAlphaKey(1.0f, 0.5f),
                new GradientAlphaKey(0.2f, 1.0f)
            }
        );
        colorOverLifetime.color = grad;

        var emission = ps.emission;
        emission.rateOverTime = 0;

        ps.Play();
        ps.Emit(180);
    }
}