using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShufflepuckGameManager : MonoBehaviour
{
    public enum Difficulty
    {
        Facile,
        Moyen,
        Difficile
    }

    [Header("Match")]
    [SerializeField] private int winningScore = 3;
    [SerializeField] private Difficulty defaultDifficulty = Difficulty.Facile;
    [SerializeField] private bool showDifficultyMenuOnStart = true;

    [Header("Scene")]
    [SerializeField] private Transform puck;
    [SerializeField] private Rigidbody puckBody;
    [SerializeField] private Transform playerPaddle;
    [SerializeField] private Transform aiPaddle;
    [SerializeField] private TextMeshProUGUI debugText;

    [Header("Table")]
    [SerializeField] private float tableHalfWidth = 1.35f;
    [SerializeField] private float playerPaddleZ = -5f;
    [SerializeField] private float aiPaddleZ = 5f;
    [SerializeField] private float playerGoalZ = -5.55f;
    [SerializeField] private float aiGoalZ = 5.55f;
    [SerializeField] private float puckY = 1.1f;
    [SerializeField] private float serveSpeed = 5.5f;

    private int playerScore;
    private int aiScore;
    private Difficulty currentDifficulty;
    private ShufflepuckAIController aiController;
    private Canvas runtimeCanvas;
    private GameObject menuPanel;
    private TextMeshProUGUI scoreText;
    private TextMeshProUGUI messageText;
    private TMP_FontAsset styleFontAsset;
    private Sprite scoreBarSprite;
    private CollisionScript puckCollision;
    private bool matchStarted;
    private bool matchFinished;
    private float resetTimer;
    private int nextServeDirection = 1;
    private float currentServeSpeed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindFirstObjectByType<ShufflepuckGameManager>() != null)
            return;

        GameObject manager = new GameObject("ShufflepuckGameManager");
        manager.AddComponent<ShufflepuckGameManager>();
    }

    private void Awake()
    {
        ShufflepuckAudioManager.EnsureInstance();
        ResolveSceneReferences();
        EnsureAiPaddle();
        ConfigurePhysicsObjects();
        LoadStyleAssets();
        ApplySceneStyle();
        EnsureRuntimeUi();
    }

    private void Start()
    {
        ShufflepuckAudioManager.Instance?.PlayAmbience();
        currentDifficulty = defaultDifficulty;
        SetMatchActive(false);

        if (showDifficultyMenuOnStart)
        {
            ShowDifficultyMenu();
            UpdateMessage("Choisis une difficulte");
        }
        else
        {
            StartMatch(currentDifficulty);
        }
    }

    private void Update()
    {
        if (!matchStarted || matchFinished || puck == null)
            return;

        if (resetTimer > 0f)
        {
            HoldPuckAtCenter();
            resetTimer -= Time.deltaTime;
            if (resetTimer <= 0f)
                Serve(nextServeDirection);

            return;
        }

        if (puck.position.z <= playerGoalZ)
            ScorePoint(false);
        else if (puck.position.z >= aiGoalZ)
            ScorePoint(true);
    }

    public void StartMatch(Difficulty difficulty)
    {
        ShufflepuckAudioManager.Instance?.PlayMenuSelect();
        currentDifficulty = difficulty;
        playerScore = 0;
        aiScore = 0;
        matchStarted = true;
        matchFinished = false;
        resetTimer = 0f;

        if (menuPanel != null)
            menuPanel.SetActive(false);

        ConfigureAi();
        ConfigurePuckPhysicsForDifficulty();
        SetMatchActive(true);
        UpdateScore();
        UpdateMessage("Adversaire: " + GetOpponentName(currentDifficulty));
        Serve(1);
    }

    public void RestartSelection()
    {
        playerScore = 0;
        aiScore = 0;
        matchStarted = false;
        matchFinished = false;
        SetMatchActive(false);
        ResetPuck();
        ShowDifficultyMenu();
        UpdateScore();
        UpdateMessage("Choisis une difficulte");
    }

    private void ResolveSceneReferences()
    {
        if (puck == null)
        {
            GameObject puckObject = GameObject.Find("Palet");
            if (puckObject != null)
                puck = puckObject.transform;
        }

        if (puckBody == null && puck != null)
            puckBody = puck.GetComponent<Rigidbody>();
        if (puckCollision == null && puck != null)
            puckCollision = puck.GetComponent<CollisionScript>();

        if (playerPaddle == null)
        {
            GameObject playerObject = GameObject.Find("RaquetteJoueurPC");
            if (playerObject != null)
                playerPaddle = playerObject.transform;
        }

        if (debugText == null)
        {
            GameObject debugObject = GameObject.Find("Debug");
            if (debugObject != null)
                debugText = debugObject.GetComponent<TextMeshProUGUI>();
        }
    }

    private void EnsureAiPaddle()
    {
        if (aiPaddle == null)
        {
            GameObject existingAi = GameObject.Find("RaquetteIA");
            if (existingAi != null)
                aiPaddle = existingAi.transform;
        }

        if (aiPaddle == null)
        {
            GameObject paddle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            paddle.name = "RaquetteIA";
            paddle.transform.position = new Vector3(0f, 1.14f, aiPaddleZ);
            paddle.transform.localScale = new Vector3(0.4f, 0.2f, 0.2f);

            Rigidbody body = paddle.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.isKinematic = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            Renderer renderer = paddle.GetComponent<Renderer>();
            if (renderer != null)
                renderer.material = CreateLitMaterial("AI Paddle Neon", new Color(0.95f, 0.1f, 0.12f), 0.25f, new Color(1f, 0.04f, 0.02f), 0.8f);

            aiPaddle = paddle.transform;
        }

        aiController = aiPaddle.GetComponent<ShufflepuckAIController>();
        if (aiController == null)
            aiController = aiPaddle.gameObject.AddComponent<ShufflepuckAIController>();
    }

    private void ConfigureAi()
    {
        if (aiController != null && puck != null)
            aiController.Configure(puck, currentDifficulty, tableHalfWidth, aiPaddleZ);
    }

    private void ConfigurePuckPhysicsForDifficulty()
    {
        if (puckCollision == null && puck != null)
            puckCollision = puck.GetComponent<CollisionScript>();

        switch (currentDifficulty)
        {
            case Difficulty.Facile:
                currentServeSpeed = 5.3f;
                puckCollision?.ConfigurePhysics(6.8f, 10.2f, 0.22f, 1.08f);
                break;
            case Difficulty.Moyen:
                currentServeSpeed = 6.2f;
                puckCollision?.ConfigurePhysics(8.0f, 12.8f, 0.36f, 1.12f);
                break;
            default:
                currentServeSpeed = 7.2f;
                puckCollision?.ConfigurePhysics(9.2f, 15.5f, 0.52f, 1.16f);
                break;
        }

        if (currentServeSpeed <= 0f)
            currentServeSpeed = serveSpeed;
    }

    private void ConfigurePhysicsObjects()
    {
        if (puckBody != null)
        {
            puckBody.useGravity = false;
            puckBody.interpolation = RigidbodyInterpolation.Interpolate;
            puckBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            puckBody.maxAngularVelocity = 30f;
        }

        ConfigurePaddleBody(playerPaddle, true, CollisionDetectionMode.ContinuousSpeculative);
        ConfigurePaddleBody(aiPaddle, true, CollisionDetectionMode.Discrete);
    }

    private void ConfigurePaddleBody(Transform paddle, bool kinematic, CollisionDetectionMode collisionDetectionMode)
    {
        if (paddle == null)
            return;

        Rigidbody body = paddle.GetComponent<Rigidbody>();
        if (body == null)
            return;

        body.useGravity = false;
        body.isKinematic = kinematic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = collisionDetectionMode;
    }

    private void LoadStyleAssets()
    {
        scoreBarSprite = LoadSprite("ShufflepuckStyle/UI/bar_blue_gloss");

        Font styleFont = Resources.Load<Font>("ShufflepuckStyle/Fonts/Kenney Future");
        if (styleFont != null)
            styleFontAsset = TMP_FontAsset.CreateFontAsset(styleFont);
    }

    private Sprite LoadSprite(string path)
    {
        Texture2D texture = Resources.Load<Texture2D>(path);
        if (texture == null)
            return null;

        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = texture.name;
        return sprite;
    }

    private void ApplySceneStyle()
    {
        Material tableMaterial = CreateLitMaterial("Arcade Table", new Color(0.02f, 0.18f, 0.17f), 0.15f, new Color(0f, 0.8f, 0.85f), 0.25f);
        Material playerMaterial = CreateLitMaterial("Player Paddle Neon", new Color(0.05f, 0.45f, 1f), 0.35f, new Color(0.1f, 0.5f, 1f), 0.7f);
        Material aiMaterial = CreateLitMaterial("AI Paddle Neon", new Color(1f, 0.12f, 0.1f), 0.3f, new Color(1f, 0.03f, 0f), 0.85f);
        Material puckMaterial = CreateLitMaterial("Puck Chrome", new Color(0.92f, 0.95f, 1f), 0.75f, new Color(0.2f, 0.75f, 1f), 0.2f);
        Material wallMaterial = CreateLitMaterial("Wall Neon", new Color(0.05f, 0.08f, 0.12f), 0.45f, new Color(0f, 0.9f, 1f), 0.65f);

        ApplyMaterialToNamedObject("Plateau", tableMaterial);
        ApplyMaterial(playerPaddle, playerMaterial);
        ApplyMaterial(aiPaddle, aiMaterial);
        ApplyMaterial(puck, puckMaterial);

        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        foreach (Renderer renderer in renderers)
        {
            string objectName = renderer.gameObject.name.ToLowerInvariant();
            string materialName = renderer.sharedMaterial != null ? renderer.sharedMaterial.name.ToLowerInvariant() : "";
            if (objectName.Contains("wall") || objectName.Contains("mur") || materialName.Contains("wall"))
                renderer.material = wallMaterial;
        }
    }

    private Material CreateLitMaterial(string materialName, Color baseColor, float metallic, Color emissionColor, float emissionStrength)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");

        Material material = new Material(shader);
        material.name = materialName;
        material.color = baseColor;

        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", baseColor);

        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", metallic);

        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", 0.72f);
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", 0.72f);

        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emissionColor * emissionStrength);
        }

        return material;
    }

    private void ApplyMaterialToNamedObject(string objectName, Material material)
    {
        GameObject target = GameObject.Find(objectName);
        if (target == null)
            return;

        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null)
            renderer.material = material;
    }

    private void ApplyMaterial(Transform target, Material material)
    {
        if (target == null)
            return;

        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null)
            renderer.material = material;
    }

    private void EnsureRuntimeUi()
    {
        GameObject canvasObject = new GameObject("Shufflepuck UI");
        runtimeCanvas = canvasObject.AddComponent<Canvas>();
        runtimeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        runtimeCanvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject scorePlate = CreateImage("Score Plate", canvasObject.transform, scoreBarSprite, new Color(0.02f, 0.08f, 0.12f, 0.9f));
        RectTransform scorePlateRect = scorePlate.GetComponent<RectTransform>();
        scorePlateRect.anchorMin = new Vector2(0f, 1f);
        scorePlateRect.anchorMax = new Vector2(0f, 1f);
        scorePlateRect.pivot = new Vector2(0f, 1f);
        scorePlateRect.anchoredPosition = new Vector2(16f, -14f);
        scorePlateRect.sizeDelta = new Vector2(500f, 70f);

        scoreText = CreateText("Score", scorePlate.transform, "Joueur 0 - 0 IA", 30, TextAlignmentOptions.Left);
        RectTransform scoreRect = scoreText.GetComponent<RectTransform>();
        scoreRect.anchorMin = Vector2.zero;
        scoreRect.anchorMax = Vector2.one;
        scoreRect.pivot = new Vector2(0f, 1f);
        scoreRect.offsetMin = new Vector2(28f, 0f);
        scoreRect.offsetMax = new Vector2(-20f, 0f);

        messageText = CreateText("Message", canvasObject.transform, "", 26, TextAlignmentOptions.Right);
        RectTransform messageRect = messageText.GetComponent<RectTransform>();
        messageRect.anchorMin = new Vector2(1f, 1f);
        messageRect.anchorMax = new Vector2(1f, 1f);
        messageRect.pivot = new Vector2(1f, 1f);
        messageRect.anchoredPosition = new Vector2(-24f, -24f);
        messageRect.sizeDelta = new Vector2(640f, 48f);

        CreateMenu(canvasObject.transform);
    }

    private void CreateMenu(Transform parent)
    {
        menuPanel = new GameObject("Menu Difficultes");
        menuPanel.transform.SetParent(parent, false);

        Image background = menuPanel.AddComponent<Image>();
        background.color = new Color(0.04f, 0.07f, 0.11f, 0.95f);

        RectTransform panelRect = menuPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        CreateScanline(menuPanel.transform, new Vector2(0f, 198f), new Vector2(460f, 4f), new Color(0.12f, 0.82f, 0.95f, 0.95f));
        CreateScanline(menuPanel.transform, new Vector2(0f, -210f), new Vector2(460f, 4f), new Color(1f, 0.43f, 0.28f, 0.95f));

        GameObject panelFrame = CreateImage("Panneau Central", menuPanel.transform, null, new Color(0.08f, 0.12f, 0.18f, 0.96f));
        RectTransform frameRect = panelFrame.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0.5f, 0.5f);
        frameRect.anchorMax = new Vector2(0.5f, 0.5f);
        frameRect.pivot = new Vector2(0.5f, 0.5f);
        frameRect.anchoredPosition = new Vector2(0f, -8f);
        frameRect.sizeDelta = new Vector2(500f, 430f);

        TextMeshProUGUI title = CreateText("Titre", menuPanel.transform, "Shufflepuck 3D", 44, TextAlignmentOptions.Center);
        RectTransform titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = new Vector2(0f, 130f);
        titleRect.sizeDelta = new Vector2(460f, 64f);

        TextMeshProUGUI subtitle = CreateText("SousTitre", menuPanel.transform, "Choisis la difficulte", 22, TextAlignmentOptions.Center);
        RectTransform subtitleRect = subtitle.GetComponent<RectTransform>();
        subtitleRect.anchorMin = new Vector2(0.5f, 0.5f);
        subtitleRect.anchorMax = new Vector2(0.5f, 0.5f);
        subtitleRect.pivot = new Vector2(0.5f, 0.5f);
        subtitleRect.anchoredPosition = new Vector2(0f, 82f);
        subtitleRect.sizeDelta = new Vector2(420f, 42f);

        CreateDifficultyButton(menuPanel.transform, "Facile", "IA Debutante", new Vector2(0f, 18f), Difficulty.Facile);
        CreateDifficultyButton(menuPanel.transform, "Moyen", "IA Reactive", new Vector2(0f, -62f), Difficulty.Moyen);
        CreateDifficultyButton(menuPanel.transform, "Difficile", "IA Experte", new Vector2(0f, -142f), Difficulty.Difficile);

        TextMeshProUGUI footer = CreateText("Objectif", menuPanel.transform, "Premier a 3 points", 20, TextAlignmentOptions.Center);
        RectTransform footerRect = footer.GetComponent<RectTransform>();
        footerRect.anchorMin = new Vector2(0.5f, 0.5f);
        footerRect.anchorMax = new Vector2(0.5f, 0.5f);
        footerRect.pivot = new Vector2(0.5f, 0.5f);
        footerRect.anchoredPosition = new Vector2(0f, -200f);
        footerRect.sizeDelta = new Vector2(360f, 36f);
    }

    private void CreateDifficultyButton(Transform parent, string label, string opponent, Vector2 position, Difficulty difficulty)
    {
        GameObject buttonObject = new GameObject(label);
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.AddComponent<Image>();
        image.type = Image.Type.Simple;
        image.color = GetDifficultyColor(difficulty);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => StartMatch(difficulty));

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.86f);
        colors.pressedColor = new Color(0.8f, 0.9f, 1f, 0.95f);
        colors.selectedColor = Color.white;
        button.colors = colors;

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(350f, 58f);

        TextMeshProUGUI text = CreateText("Texte", buttonObject.transform, label + "  -  " + opponent, 22, TextAlignmentOptions.Center);
        text.color = Color.white;
        RectTransform textRect = text.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 0f);
        textRect.offsetMax = new Vector2(-14f, 0f);
    }

    private Color GetDifficultyColor(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Facile:
                return new Color(0.08f, 0.72f, 0.48f, 1f);
            case Difficulty.Moyen:
                return new Color(0.95f, 0.58f, 0.16f, 1f);
            default:
                return new Color(0.88f, 0.18f, 0.28f, 1f);
        }
    }

    private TextMeshProUGUI CreateText(string objectName, Transform parent, string value, int fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.enableWordWrapping = false;

        if (styleFontAsset != null)
            text.font = styleFontAsset;

        return text;
    }

    private GameObject CreateImage(string objectName, Transform parent, Sprite sprite, Color color)
    {
        GameObject imageObject = new GameObject(objectName);
        imageObject.transform.SetParent(parent, false);

        Image image = imageObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        return imageObject;
    }

    private void CreateScanline(Transform parent, Vector2 position, Vector2 size, Color color)
    {
        GameObject line = CreateImage("Ligne Neon", parent, null, color);
        RectTransform rect = line.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private void ScorePoint(bool playerPoint)
    {
        if (resetTimer > 0f)
            return;

        if (playerPoint)
            playerScore++;
        else
            aiScore++;

        UpdateScore();

        if (playerScore >= winningScore || aiScore >= winningScore)
        {
            EndMatch(playerScore >= winningScore);
            return;
        }

        ShufflepuckAudioManager.Instance?.PlayPoint();
        UpdateMessage(playerPoint ? "Point joueur" : "Point IA");
        nextServeDirection = playerPoint ? -1 : 1;
        resetTimer = 1.1f;
        HoldPuckAtCenter();
    }

    private void EndMatch(bool playerWon)
    {
        matchFinished = true;
        SetPuckVelocity(Vector3.zero);
        UpdateMessage(playerWon ? "Victoire ! Premier a 3." : "Defaite. L'IA gagne 3 points.");
        if (playerWon)
            ShufflepuckAudioManager.Instance?.PlayVictory();
        else
            ShufflepuckAudioManager.Instance?.PlayDefeat();

        Invoke(nameof(RestartSelection), 3f);
    }

    private void Serve(int direction)
    {
        ResetPuck();
        puckCollision?.ResetSpeed();

        if (puckBody != null)
        {
            puckBody.isKinematic = false;
            puckBody.WakeUp();
        }

        Vector3 directionVector = new Vector3(Random.Range(-0.35f, 0.35f), 0f, direction).normalized;
        SetPuckVelocity(directionVector * currentServeSpeed);
        ShufflepuckAudioManager.Instance?.PlayServe();
    }

    private void ResetPuck()
    {
        if (puck == null)
            return;

        puck.position = new Vector3(0f, puckY, 0f);
        puck.rotation = Quaternion.identity;
        SetPuckVelocity(Vector3.zero);

        if (puckBody != null)
        {
            puckBody.position = puck.position;
            puckBody.rotation = puck.rotation;
        }

        Physics.SyncTransforms();
    }

    private void HoldPuckAtCenter()
    {
        if (puck == null)
            return;

        Vector3 centerPosition = new Vector3(0f, puckY, 0f);
        puck.position = centerPosition;
        puck.rotation = Quaternion.identity;

        if (puckBody != null)
        {
            puckBody.isKinematic = true;
            puckBody.position = centerPosition;
            puckBody.rotation = Quaternion.identity;
            puckBody.linearVelocity = Vector3.zero;
            puckBody.angularVelocity = Vector3.zero;
        }

        Physics.SyncTransforms();
    }

    private void SetPuckVelocity(Vector3 velocity)
    {
        if (puckBody == null)
            return;

        puckBody.linearVelocity = velocity;
        puckBody.angularVelocity = Vector3.zero;
    }

    private void SetMatchActive(bool active)
    {
        if (puckBody != null)
        {
            if (!active)
                SetPuckVelocity(Vector3.zero);

            puckBody.isKinematic = !active;
        }

        if (aiController != null)
            aiController.enabled = active;

        MoveByMouseScript playerMouse = playerPaddle != null ? playerPaddle.GetComponent<MoveByMouseScript>() : null;
        if (playerMouse != null)
            playerMouse.enabled = active;
    }

    private void ShowDifficultyMenu()
    {
        if (menuPanel != null)
            menuPanel.SetActive(true);
    }

    private void UpdateScore()
    {
        string value = "Joueur " + playerScore + " - " + aiScore + " IA";

        if (scoreText != null)
            scoreText.text = value;

        if (debugText != null)
            debugText.text = value;
    }

    private void UpdateMessage(string value)
    {
        if (messageText != null)
            messageText.text = value;

        if (debugText != null && scoreText == null)
            debugText.text = value;
    }

    private string GetOpponentName(Difficulty difficulty)
    {
        switch (difficulty)
        {
            case Difficulty.Facile:
                return "IA Debutante";
            case Difficulty.Moyen:
                return "IA Reactive";
            default:
                return "IA Experte";
        }
    }
}
