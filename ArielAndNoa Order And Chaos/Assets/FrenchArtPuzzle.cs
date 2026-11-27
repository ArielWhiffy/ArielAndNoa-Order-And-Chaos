using UnityEngine;
using System.Collections;

public class FrenchArtPuzzle : MonoBehaviour
{
    [Header("התמונה למיני-גיים (גררי לכאן תמונה של הלובר / אייפל)")]
    public Sprite artworkSprite;

    [Header("מיקום וגודל הפאזל בסצנה")]
    public Vector2 puzzlePosition = new Vector2(-2.0f, -1.2f);
    public float puzzleWidth = 3.2f;
    public float puzzleHeight = 3.2f;

    [Header("מחסום מוזיאון שחוסם פיזית את המעבר עד לפתרון")]
    public bool blockPlayerUntilSolved = true;
    public float barrierOffsetX = 2.4f; // מרחק המחסום מימין לפאזל
    public float floorY = -3.5f;

    [Header("אינטראקציה")]
    public float interactDistance = 4.0f;

    private Transform playerTransform;
    private Transform[] pieceTransforms = new Transform[4];
    private int[] pieceRotations = new int[4];
    private GameObject barrierObj;
    private GameObject promptObj;
    private TextMesh promptText;
    private bool isSolved = false;
    private float exactBarrierX;

    void OnEnable()
    {
        BuildPuzzleInScene();
    }

    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && !Application.isPlaying)
            {
                BuildPuzzleInScene();
            }
        };
#endif
    }

    void Start()
    {
        // מנתק את הפאזל אם בטעות שמו אותו בתוך השחקן או המצלמה
        if (transform.parent != null)
        {
            transform.SetParent(null);
        }

        BuildPuzzleInScene();

        if (!Application.isPlaying) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerTransform = player.transform;
        }
    }

    [ContextMenu("Rebuild Art Puzzle")]
    public void BuildPuzzleInScene()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }

        Material unlitMat = new Material(Shader.Find("Sprites/Default"));
        Texture2D sourceTex = GetReadableTexture(artworkSprite);
        exactBarrierX = puzzlePosition.x + barrierOffsetX;

        // 1. מסגרת זהב חיצונית לפאזל
        GameObject frameObj = new GameObject("PuzzleGoldFrame");
        frameObj.transform.SetParent(transform, false);
        frameObj.transform.position = new Vector3(puzzlePosition.x, puzzlePosition.y, 0.05f);
        frameObj.transform.localScale = new Vector3(puzzleWidth + 0.35f, puzzleHeight + 0.35f, 1f);
        SpriteRenderer frameSr = frameObj.AddComponent<SpriteRenderer>();
        frameSr.material = unlitMat;
        frameSr.sprite = CreateSolidSprite(new Color(0.85f, 0.65f, 0.2f, 1f));
        frameSr.sortingOrder = 3;

        // 2. יצירת 4 חלקי הפאזל (2x2)
        int halfW = sourceTex.width / 2;
        int halfH = sourceTex.height / 2;
        float pieceWorldW = (puzzleWidth * 0.5f) - 0.04f;
        float pieceWorldH = (puzzleHeight * 0.5f) - 0.04f;

        int[] initialRots = new int[] { 1, 2, 3, 1 };

        Vector2[] offsets = new Vector2[]
        {
            new Vector2(-puzzleWidth * 0.25f,  puzzleHeight * 0.25f),
            new Vector2( puzzleWidth * 0.25f,  puzzleHeight * 0.25f),
            new Vector2(-puzzleWidth * 0.25f, -puzzleHeight * 0.25f),
            new Vector2( puzzleWidth * 0.25f, -puzzleHeight * 0.25f)
        };

        Rect[] cropRects = new Rect[]
        {
            new Rect(0, halfH, halfW, halfH),
            new Rect(halfW, halfH, halfW, halfH),
            new Rect(0, 0, halfW, halfH),
            new Rect(halfW, 0, halfW, halfH)
        };

        for (int i = 0; i < 4; i++)
        {
            GameObject pObj = new GameObject("PuzzlePiece_" + (i + 1));
            pObj.transform.SetParent(transform, false);
            pObj.transform.position = new Vector3(
                puzzlePosition.x + offsets[i].x,
                puzzlePosition.y + offsets[i].y,
                -0.02f
            );

            Sprite pieceSpr = Sprite.Create(
                sourceTex,
                cropRects[i],
                new Vector2(0.5f, 0.5f),
                100f
            );

            SpriteRenderer sr = pObj.AddComponent<SpriteRenderer>();
            sr.material = unlitMat;
            sr.sprite = pieceSpr;
            sr.sortingOrder = 5;

            Vector2 sprSize = pieceSpr.bounds.size;
            pObj.transform.localScale = new Vector3(
                pieceWorldW / Mathf.Max(0.01f, sprSize.x),
                pieceWorldH / Mathf.Max(0.01f, sprSize.y),
                1f
            );

            BoxCollider2D col = pObj.AddComponent<BoxCollider2D>();
            PuzzlePieceClick clickHandler = pObj.AddComponent<PuzzlePieceClick>();
            clickHandler.Init(this, i);

            pieceRotations[i] = initialRots[i];
            pObj.transform.rotation = Quaternion.Euler(0f, 0f, -90f * pieceRotations[i]);
            pieceTransforms[i] = pObj.transform;

            GameObject numObj = new GameObject("NumLabel_" + (i + 1));
            numObj.transform.SetParent(transform, false);
            numObj.transform.position = pObj.transform.position + new Vector3(-pieceWorldW * 0.35f, pieceWorldH * 0.35f, -0.05f);
            TextMesh numTm = numObj.AddComponent<TextMesh>();
            numTm.text = (i + 1).ToString();
            numTm.fontSize = 28;
            numTm.characterSize = 0.12f;
            numTm.anchor = TextAnchor.MiddleCenter;
            numTm.color = new Color(1f, 0.92f, 0.45f, 0.95f);
            MeshRenderer numMr = numObj.GetComponent<MeshRenderer>();
            if (numMr != null) numMr.sortingOrder = 8;
        }

        // 3. מחסום קטיפה אדום גבוה שחוסם לגמרי את המעבר
        if (blockPlayerUntilSolved)
        {
            barrierObj = new GameObject("LouvreVelvetBarrier");
            barrierObj.transform.SetParent(transform, false);
            barrierObj.transform.position = new Vector3(exactBarrierX, floorY + 2.5f, 0f);

            GameObject post = new GameObject("GoldPost");
            post.transform.SetParent(barrierObj.transform, false);
            post.transform.localScale = new Vector3(0.3f, 5.0f, 1f);
            SpriteRenderer postSr = post.AddComponent<SpriteRenderer>();
            postSr.material = unlitMat;
            postSr.sprite = CreateSolidSprite(new Color(0.9f, 0.72f, 0.22f, 1f));
            postSr.sortingOrder = 6;

            GameObject rope = new GameObject("RedVelvetRope");
            rope.transform.SetParent(barrierObj.transform, false);
            rope.transform.localScale = new Vector3(0.55f, 4.8f, 1f);
            SpriteRenderer ropeSr = rope.AddComponent<SpriteRenderer>();
            ropeSr.material = unlitMat;
            ropeSr.sprite = CreateSolidSprite(new Color(0.78f, 0.12f, 0.18f, 0.92f));
            ropeSr.sortingOrder = 5;
        }

        // 4. שלט הוראות מעל הפאזל
        promptObj = new GameObject("PuzzleInstruction");
        promptObj.transform.SetParent(transform, false);
        promptObj.transform.position = new Vector3(puzzlePosition.x, puzzlePosition.y + (puzzleHeight * 0.5f) + 0.55f, -0.1f);
        promptText = promptObj.AddComponent<TextMesh>();
        promptText.text = "Solve the Painting to Pass! [1-4] or Click";
        promptText.fontSize = 30;
        promptText.characterSize = 0.10f;
        promptText.anchor = TextAnchor.MiddleCenter;
        promptText.color = Color.white;
        MeshRenderer pMr = promptObj.GetComponent<MeshRenderer>();
        if (pMr != null) pMr.sortingOrder = 12;
    }

    void Update()
    {
        if (!Application.isPlaying) return;

        // קלט מקלדת לפתרון הפאזל
        if (!isSolved)
        {
            bool isNear = playerTransform == null ||
                          Mathf.Abs(playerTransform.position.x - puzzlePosition.x) <= interactDistance;

            if (isNear)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) RotatePiece(0);
                if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) RotatePiece(1);
                if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) RotatePiece(2);
                if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) RotatePiece(3);
            }
        }
    }

    // LateUpdate רץ אחרי התנועה של השחקן ונועל אותו מלעבור את המחסום עד שהפאזל נפתר!
    void LateUpdate()
    {
        if (!Application.isPlaying || isSolved || !blockPlayerUntilSolved || playerTransform == null) return;

        float maxAllowedX = exactBarrierX - 0.55f;
        if (playerTransform.position.x > maxAllowedX)
        {
            Vector3 clampedPos = playerTransform.position;
            clampedPos.x = maxAllowedX;
            playerTransform.position = clampedPos;
        }
    }

    public void RotatePiece(int index)
    {
        if (isSolved || index < 0 || index >= 4) return;

        pieceRotations[index] = (pieceRotations[index] + 1) % 4;
        if (pieceTransforms[index] != null)
        {
            pieceTransforms[index].rotation = Quaternion.Euler(0f, 0f, -90f * pieceRotations[index]);
        }

        CheckIfSolved();
    }

    void CheckIfSolved()
    {
        for (int i = 0; i < 4; i++)
        {
            if (pieceRotations[i] != 0) return;
        }

        isSolved = true;
        if (promptText != null)
        {
            promptText.text = "Painting Restored! Path Open!";
            promptText.color = new Color(0.45f, 1f, 0.55f, 1f);
        }

        StartCoroutine(OpenBarrierRoutine());
    }

    IEnumerator OpenBarrierRoutine()
    {
        if (barrierObj == null) yield break;

        Vector3 start = barrierObj.transform.position;
        Vector3 end = start + new Vector3(0f, -5.5f, 0f);
        float t = 0f;

        while (t < 0.8f)
        {
            t += Time.deltaTime;
            barrierObj.transform.position = Vector3.Lerp(start, end, t / 0.8f);
            yield return null;
        }

        barrierObj.SetActive(false);
    }

    Texture2D GetReadableTexture(Sprite spr)
    {
        if (spr != null && spr.texture != null)
        {
            Texture2D src = spr.texture;
            RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Linear);
            Graphics.Blit(src, rt);
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;

            Rect r = spr.textureRect;
            Texture2D readable = new Texture2D((int)r.width, (int)r.height);
            readable.ReadPixels(new Rect(r.x, src.height - r.y - r.height, r.width, r.height), 0, 0);
            readable.Apply();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            return readable;
        }

        int size = 128;
        Texture2D fallback = new Texture2D(size, size);
        Color sky = new Color(0.22f, 0.35f, 0.58f, 1f);
        Color tower = new Color(0.88f, 0.72f, 0.35f, 1f);

        for (int x = 0; x < size; x++)
        {
            for (int y = 0; y < size; y++)
            {
                float normY = (float)y / size;
                float halfWidthAtY = Mathf.Lerp(38f, 3f, normY);
                float distFromCenter = Mathf.Abs(x - size * 0.5f);

                if (distFromCenter < halfWidthAtY && (y % 12 < 8 || normY > 0.75f))
                    fallback.SetPixel(x, y, tower);
                else
                    fallback.SetPixel(x, y, sky);
            }
        }
        fallback.Apply();
        return fallback;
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

public class PuzzlePieceClick : MonoBehaviour
{
    private FrenchArtPuzzle puzzle;
    private int pieceIndex;

    public void Init(FrenchArtPuzzle parentPuzzle, int index)
    {
        puzzle = parentPuzzle;
        pieceIndex = index;
    }

    void OnMouseDown()
    {
        if (puzzle != null)
        {
            puzzle.RotatePiece(pieceIndex);
        }
    }
}