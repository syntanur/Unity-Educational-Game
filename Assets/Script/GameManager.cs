using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Game Settings")]
    public int totalNumbersToCollect = 5;

    private List<int> collectedNumbers = new List<int>();
    private bool isSortingActive = false;

    // HUD UI References
    private GameObject hudCanvasObj;
    private Text hudText;

    // Sorting UI References
    private GameObject sortingCanvasObj;
    private Text statusText;
    private List<Button> numberButtons = new List<Button>();
    private List<Text> buttonTexts = new List<Text>();
    private List<int> currentOrder = new List<int>();
    private int selectedButtonIndex = -1;
    private GameObject verifyBtnObj;
    private GameObject nextLevelBtnObj;

    // Timer Settings
    private float timeRemaining = 60f;
    private bool isTimerRunning = true;

    [Header("Audio Settings")]
    public AudioClip collectClip;
    public AudioClip buttonClip;
    public AudioClip gameMusicClip;
    public AudioClip gameOverClip;
    public AudioClip kenaDinoClip;
    public AudioClip menangClip;
    public AudioClip meninggoyClip;
    public AudioClip waktuHabisClip;

    private AudioSource musicSource;
    private AudioSource sfxSource;
    private bool hasPlayedTimeWarning = false;
    private bool isMuted = false;

    public bool IsSortingActive => isSortingActive;
    public bool IsMuted => isMuted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInitialize()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("GameManager");
            Instance = go.AddComponent<GameManager>();
            DontDestroyOnLoad(go);
        }
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAudioSources();
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void InitializeAudioSources()
    {
        // Add AudioSource components if they don't exist
        musicSource = gameObject.GetComponent<AudioSource>();
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
        }
        musicSource.loop = true;
        musicSource.playOnAwake = false;

        sfxSource = gameObject.GetComponent<AudioSource>();
        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
        }
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;

        LoadAudioClips();
    }

    private void LoadAudioClips()
    {
        if (collectClip == null) collectClip = Resources.Load<AudioClip>("Music/angka");
        if (buttonClip == null) buttonClip = Resources.Load<AudioClip>("Music/button");
        if (gameMusicClip == null) gameMusicClip = Resources.Load<AudioClip>("Music/game music");
        if (gameOverClip == null) gameOverClip = Resources.Load<AudioClip>("Music/game over");
        if (kenaDinoClip == null) kenaDinoClip = Resources.Load<AudioClip>("Music/kena dino");
        if (menangClip == null) menangClip = Resources.Load<AudioClip>("Music/menang");
        if (meninggoyClip == null) meninggoyClip = Resources.Load<AudioClip>("Music/meninggoy");
        if (waktuHabisClip == null) waktuHabisClip = Resources.Load<AudioClip>("Music/waktu mau abis");
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public void PlayButtonSound()
    {
        PlaySFX(buttonClip);
    }

    public void PlayMusic(AudioClip clip, bool forceRestart = false)
    {
        if (isMuted)
        {
            if (musicSource != null) musicSource.Stop();
            return;
        }

        if (clip != null && musicSource != null)
        {
            if (!forceRestart && musicSource.clip == clip && musicSource.isPlaying) return;
            musicSource.clip = clip;
            musicSource.Play();
        }
    }

    public void StopMusic()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
        }
    }

    public void ToggleMusic()
    {
        isMuted = !isMuted;
        if (isMuted)
        {
            StopMusic();
        }
        else
        {
            PlayMusic(gameMusicClip, true);
        }
        PlayButtonSound();
    }

    private System.Collections.IEnumerator PlayMeninggoyDelayed(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        PlaySFX(meninggoyClip);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        collectedNumbers.Clear();
        isSortingActive = false;
        hasPlayedTimeWarning = false;
        
        // Hanya aktifkan timer dan HUD jika berada di scene gameplay ("GamePlay")
        if (scene.name == "GamePlay")
        {
            // Reset timer
            timeRemaining = 60f;
            isTimerRunning = true;
            
            // Reset game state timescale and cursor
            Time.timeScale = 1f;
            PlayerMovement.canMove = true;
            MouseLook.canLook = true;

            // Recreate HUD
            if (hudCanvasObj != null) Destroy(hudCanvasObj);
            if (sortingCanvasObj != null) Destroy(sortingCanvasObj);
            
            CreateHUD();
            SetupCollectibles();
            SetupPortal();

            // Play background music (restart from beginning when loading scene)
            PlayMusic(gameMusicClip, true);
        }
        else
        {
            // Matikan timer dan bersihkan HUD jika di luar gameplay (seperti MainMenu)
            isTimerRunning = false;
            if (hudCanvasObj != null) Destroy(hudCanvasObj);
            if (sortingCanvasObj != null) Destroy(sortingCanvasObj);

            // Play music in MainMenu, otherwise stop
            if (scene.name.Contains("Menu") || scene.buildIndex == 0)
            {
                PlayMusic(gameMusicClip);
            }
            else
            {
                StopMusic();
            }
        }
    }

    private void Start()
    {
        // Hanya inisialisasi gameplay jika scene yang aktif saat mulai adalah GamePlay
        if (SceneManager.GetActiveScene().name == "GamePlay")
        {
            timeRemaining = 60f;
            isTimerRunning = true;
            SetupCollectibles();
            SetupPortal();
            PlayMusic(gameMusicClip, true);
        }
        else
        {
            isTimerRunning = false;
            string activeSceneName = SceneManager.GetActiveScene().name;
            if (activeSceneName.Contains("Menu") || SceneManager.GetActiveScene().buildIndex == 0)
            {
                PlayMusic(gameMusicClip);
            }
            else
            {
                StopMusic();
            }
        }
    }

    private void Update()
    {
        if (isTimerRunning)
        {
            if (timeRemaining > 0)
            {
                timeRemaining -= Time.deltaTime;
                UpdateHUD();

                // Play warning sound when time is low (<= 5 seconds)
                if (timeRemaining <= 5f && !hasPlayedTimeWarning)
                {
                    hasPlayedTimeWarning = true;
                    PlaySFX(waktuHabisClip);
                }
            }
            else
            {
                timeRemaining = 0;
                isTimerRunning = false;
                UpdateHUD();
                ShowGameOverUI("WAKTU HABIS!\nKamu gagal mengumpulkan angka & membawa ke portal tepat waktu.");
            }
        }
    }

    // --- HUD MANAGEMENT ---
    private void CreateHUD()
    {
        hudCanvasObj = new GameObject("HUDCanvas");
        Canvas canvas = hudCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvasObj.AddComponent<CanvasScaler>();
        hudCanvasObj.AddComponent<GraphicRaycaster>();

        // Text HUD
        GameObject textObj = new GameObject("HUDText");
        textObj.transform.SetParent(hudCanvasObj.transform, false);
        
        hudText = textObj.AddComponent<Text>();
        hudText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hudText.fontSize = 24;
        hudText.color = Color.yellow;
        hudText.alignment = TextAnchor.UpperLeft;

        // Shadow / Outline Effect for readability
        Outline outline = textObj.AddComponent<Outline>();
        outline.effectColor = Color.black;
        outline.effectDistance = new Vector2(2, -2);

        RectTransform rect = textObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = new Vector2(400, 100);
        rect.anchoredPosition = new Vector2(20, -20);

        UpdateHUD();
    }

    private void UpdateHUD()
    {
        if (hudText != null)
        {
            string timeString = "";
            if (isTimerRunning)
            {
                int seconds = Mathf.Max(0, Mathf.CeilToInt(timeRemaining));
                timeString = $"\nWaktu Tersisa: {seconds} detik";
                
                // Jika waktu di bawah 5 detik, buat warna teks HUD merah
                if (timeRemaining <= 5f)
                {
                    hudText.color = new Color(0.9f, 0.2f, 0.2f);
                }
                else
                {
                    hudText.color = Color.yellow;
                }
            }

            if (collectedNumbers.Count < totalNumbersToCollect)
            {
                hudText.text = $"Angka Terkumpul: {collectedNumbers.Count} / {totalNumbersToCollect}{timeString}";
            }
            else
            {
                hudText.text = $"Semua Angka Terkumpul!\nCari Portal LowWithFix!{timeString}";
                if (timeRemaining > 5f)
                {
                    hudText.color = Color.green;
                }
            }
        }
    }

    // --- COLLECTION SYSTEM ---
    public void CollectNumber(int val)
    {
        if (!collectedNumbers.Contains(val))
        {
            collectedNumbers.Add(val);
            Debug.Log($"Angka {val} terkumpul!");
            UpdateHUD();
            PlaySFX(collectClip);
        }
    }

    public bool AreAllNumbersCollected()
    {
        return collectedNumbers.Count >= totalNumbersToCollect;
    }

    // --- SORTING MINIGAME UI (Programmatic Canvas) ---
    public void ShowSortingUI()
    {
        if (isSortingActive) return;
        isSortingActive = true;
        isTimerRunning = false; // Hentikan timer karena player sudah sampai di portal!

        // Pause Game Physics/Movement
        Time.timeScale = 0f;
        PlayerMovement.canMove = false;
        MouseLook.canLook = false;

        // Unlock Cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Hide HUD
        if (hudCanvasObj != null) hudCanvasObj.SetActive(false);

        // Build Sorting Canvas
        BuildSortingUI();
    }

    private void BuildSortingUI()
    {
        // Pastikan ada EventSystem agar UI bisa menerima klik/sentuhan
        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        sortingCanvasObj = new GameObject("SortingCanvas");
        Canvas canvas = sortingCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        
        CanvasScaler scaler = sortingCanvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080); // Resolusi acuan HD
        sortingCanvasObj.AddComponent<GraphicRaycaster>();

        // Background Panel
        GameObject panelObj = new GameObject("BackgroundPanel");
        panelObj.transform.SetParent(sortingCanvasObj.transform, false);
        Image panelImage = panelObj.AddComponent<Image>();
        panelImage.color = new Color(0.05f, 0.05f, 0.08f, 0.98f); // Slate gelap mewah
        
        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;

        // Container Utama (Vertical Layout Group)
        GameObject layoutContainer = new GameObject("LayoutContainer");
        layoutContainer.transform.SetParent(panelObj.transform, false);
        
        VerticalLayoutGroup vLayout = layoutContainer.AddComponent<VerticalLayoutGroup>();
        vLayout.childAlignment = TextAnchor.MiddleCenter;
        vLayout.spacing = 35f; // Jarak antar baris elemen
        vLayout.childControlHeight = false;
        vLayout.childControlWidth = false;
        vLayout.childForceExpandHeight = false;
        vLayout.childForceExpandWidth = false;

        RectTransform containerRect = layoutContainer.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.1f, 0.1f);
        containerRect.anchorMax = new Vector2(0.9f, 0.9f);
        containerRect.pivot = new Vector2(0.5f, 0.5f);
        containerRect.sizeDelta = Vector2.zero;

        // 1. Title Text
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(layoutContainer.transform, false);
        Text titleText = titleObj.AddComponent<Text>();
        titleText.text = "URUTKAN ANGKA (1 - 5)";
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 46;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = new Color(0.95f, 0.76f, 0.13f); // Emas
        
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.sizeDelta = new Vector2(800, 75);

        // 2. Info Text
        GameObject infoObj = new GameObject("InfoText");
        infoObj.transform.SetParent(layoutContainer.transform, false);
        Text infoText = infoObj.AddComponent<Text>();
        infoText.text = "Klik dua tombol angka untuk menukar posisinya.\nUrutkan dari yang terkecil (ONE) ke terbesar (FIVE).";
        infoText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        infoText.fontSize = 20;
        infoText.alignment = TextAnchor.MiddleCenter;
        infoText.color = new Color(0.8f, 0.8f, 0.85f);
        
        RectTransform infoRect = infoObj.GetComponent<RectTransform>();
        infoRect.sizeDelta = new Vector2(800, 60);

        // 3. Baris Tombol Angka (Horizontal Layout Group)
        GameObject rowObj = new GameObject("NumbersRow");
        rowObj.transform.SetParent(layoutContainer.transform, false);
        
        HorizontalLayoutGroup hLayout = rowObj.AddComponent<HorizontalLayoutGroup>();
        hLayout.childAlignment = TextAnchor.MiddleCenter;
        hLayout.spacing = 20f; // Jarak antar tombol angka
        hLayout.childControlHeight = false;
        hLayout.childControlWidth = false;
        hLayout.childForceExpandHeight = false;
        hLayout.childForceExpandWidth = false;

        RectTransform rowRect = rowObj.GetComponent<RectTransform>();
        rowRect.sizeDelta = new Vector2(850, 100);

        // Inisialisasi list order
        currentOrder = new List<int> { 3, 5, 1, 4, 2 };
        selectedButtonIndex = -1;
        numberButtons.Clear();
        buttonTexts.Clear();

        float buttonWidth = 135f;
        float buttonHeight = 90f;

        for (int i = 0; i < 5; i++)
        {
            int index = i;
            GameObject btnObj = new GameObject($"NumberButton_{i}");
            btnObj.transform.SetParent(rowObj.transform, false);
            
            Button btn = btnObj.AddComponent<Button>();
            Image btnImg = btnObj.AddComponent<Image>();
            btnImg.color = new Color(0.18f, 0.24f, 0.38f);
            
            RectTransform btnRect = btnObj.GetComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(buttonWidth, buttonHeight);

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(btnObj.transform, false);
            Text txt = txtObj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 26;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            
            RectTransform txtRect = txtObj.GetComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.sizeDelta = Vector2.zero;

            buttonTexts.Add(txt);
            numberButtons.Add(btn);

            btn.onClick.AddListener(() => OnNumberButtonClick(index));
        }

        // 4. Status Text
        GameObject statusObj = new GameObject("StatusText");
        statusObj.transform.SetParent(layoutContainer.transform, false);
        statusText = statusObj.AddComponent<Text>();
        statusText.text = "";
        statusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        statusText.fontSize = 24;
        statusText.alignment = TextAnchor.MiddleCenter;
        statusText.color = Color.white;

        RectTransform statusRect = statusObj.GetComponent<RectTransform>();
        statusRect.sizeDelta = new Vector2(800, 50);

        // 5. Container Tombol Aksi (Menumpuk Verifikasi & Lanjut Level di tempat yang sama)
        GameObject actionContainerObj = new GameObject("ActionButtonsContainer");
        actionContainerObj.transform.SetParent(layoutContainer.transform, false);
        RectTransform actionContainerRect = actionContainerObj.AddComponent<RectTransform>();
        actionContainerRect.sizeDelta = new Vector2(300, 70);

        // Tombol Verifikasi
        verifyBtnObj = new GameObject("VerifyButton");
        verifyBtnObj.transform.SetParent(actionContainerObj.transform, false);
        Button verifyBtn = verifyBtnObj.AddComponent<Button>();
        Image verifyImg = verifyBtnObj.AddComponent<Image>();
        verifyImg.color = new Color(0.13f, 0.59f, 0.28f); // Hijau
        
        RectTransform verifyRect = verifyBtnObj.GetComponent<RectTransform>();
        verifyRect.anchorMin = Vector2.zero;
        verifyRect.anchorMax = Vector2.one;
        verifyRect.sizeDelta = Vector2.zero;

        GameObject verifyTxtObj = new GameObject("Label");
        verifyTxtObj.transform.SetParent(verifyBtnObj.transform, false);
        Text verifyTxt = verifyTxtObj.AddComponent<Text>();
        verifyTxt.text = "VERIFIKASI";
        verifyTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        verifyTxt.fontSize = 22;
        verifyTxt.fontStyle = FontStyle.Bold;
        verifyTxt.alignment = TextAnchor.MiddleCenter;
        verifyTxt.color = Color.white;
        
        RectTransform verifyTxtRect = verifyTxtObj.GetComponent<RectTransform>();
        verifyTxtRect.anchorMin = Vector2.zero;
        verifyTxtRect.anchorMax = Vector2.one;
        verifyTxtRect.sizeDelta = Vector2.zero;

        verifyBtn.onClick.AddListener(VerifySorting);

        // Tombol Lanjut Level
        nextLevelBtnObj = new GameObject("NextLevelButton");
        nextLevelBtnObj.transform.SetParent(actionContainerObj.transform, false);
        Button nextLevelBtn = nextLevelBtnObj.AddComponent<Button>();
        Image nextLevelImg = nextLevelBtnObj.AddComponent<Image>();
        nextLevelImg.color = new Color(0.12f, 0.45f, 0.85f); // Biru terang mewah
        
        RectTransform nextLevelRect = nextLevelBtnObj.GetComponent<RectTransform>();
        nextLevelRect.anchorMin = Vector2.zero;
        nextLevelRect.anchorMax = Vector2.one;
        nextLevelRect.sizeDelta = Vector2.zero;

        GameObject nextLevelTxtObj = new GameObject("Label");
        nextLevelTxtObj.transform.SetParent(nextLevelBtnObj.transform, false);
        Text nextLevelTxt = nextLevelTxtObj.AddComponent<Text>();
        nextLevelTxt.text = "LANJUT LEVEL";
        nextLevelTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        nextLevelTxt.fontSize = 22;
        nextLevelTxt.fontStyle = FontStyle.Bold;
        nextLevelTxt.alignment = TextAnchor.MiddleCenter;
        nextLevelTxt.color = Color.white;

        RectTransform nextLevelTxtRect = nextLevelTxtObj.GetComponent<RectTransform>();
        nextLevelTxtRect.anchorMin = Vector2.zero;
        nextLevelTxtRect.anchorMax = Vector2.one;
        nextLevelTxtRect.sizeDelta = Vector2.zero;

        nextLevelBtn.onClick.AddListener(LoadNextLevel);
        nextLevelBtnObj.SetActive(false);

        UpdateButtonsUI();
    }

    private void OnNumberButtonClick(int index)
    {
        PlayButtonSound();
        if (selectedButtonIndex == -1)
        {
            selectedButtonIndex = index;
        }
        else if (selectedButtonIndex == index)
        {
            selectedButtonIndex = -1;
        }
        else
        {
            // Swap values
            int temp = currentOrder[selectedButtonIndex];
            currentOrder[selectedButtonIndex] = currentOrder[index];
            currentOrder[index] = temp;
            
            selectedButtonIndex = -1;
        }
        
        UpdateButtonsUI();
    }

    private void UpdateButtonsUI()
    {
        string[] names = { "", "ONE", "TWO", "THREE", "FOUR", "FIVE" };
        for (int i = 0; i < 5; i++)
        {
            int val = currentOrder[i];
            buttonTexts[i].text = names[val];
            
            Image img = numberButtons[i].GetComponent<Image>();
            if (i == selectedButtonIndex)
            {
                img.color = new Color(0.9f, 0.65f, 0.1f); // Selected gold color
            }
            else
            {
                img.color = new Color(0.18f, 0.24f, 0.38f); // Normal color
            }
        }
    }

    private void VerifySorting()
    {
        PlayButtonSound();
        bool correct = true;
        for (int i = 0; i < 5; i++)
        {
            if (currentOrder[i] != i + 1)
            {
                correct = false;
                break;
            }
        }

        if (correct)
        {
            statusText.text = "URUTAN BENAR! Silakan klik tombol di bawah untuk lanjut.";
            statusText.color = Color.green;
            
            // Disable all buttons to prevent clicks
            foreach (var btn in numberButtons) btn.interactable = false;

            // Toggle buttons: Hide Verify, Show Next Level
            if (verifyBtnObj != null) verifyBtnObj.SetActive(false);
            if (nextLevelBtnObj != null) nextLevelBtnObj.SetActive(true);

            PlaySFX(menangClip);
        }
        else
        {
            statusText.text = "URUTAN SALAH! Coba lagi.";
            statusText.color = Color.red;
        }
    }

    private void LoadNextLevel()
    {
        PlayButtonSound();
        // Reset game state timescale and cursor
        Time.timeScale = 1f;
        PlayerMovement.canMove = true;
        MouseLook.canLook = true;
        
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Try to load next scene, if none exists, loop back to main menu
        int nextSceneIndex = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextSceneIndex);
        }
        else
        {
            Debug.Log("Game Selesai! Kembali ke Main Menu.");
            SceneManager.LoadScene(0); // Load MainMenu
        }
    }

    private void SetupCollectibles()
    {
        string[] names = { "One", "Two", "Three", "Four", "Five" };
        
        // Find all active and inactive GameObjects
        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        
        foreach (GameObject go in allObjects)
        {
            // Only affect objects that belong to the loaded scene (ignore project asset prefabs)
            if (go.hideFlags != HideFlags.None || !go.scene.isLoaded)
                continue;

            for (int i = 0; i < names.Length; i++)
            {
                if (go.name.Equals(names[i], System.StringComparison.OrdinalIgnoreCase))
                {
                    int numVal = i + 1;

                    // Ensure it has a Collider set as trigger
                    Collider col = go.GetComponent<Collider>();
                    if (col == null)
                    {
                        col = go.AddComponent<BoxCollider>();
                    }
                    col.isTrigger = true;

                    // Add and configure NumberCollectible
                    NumberCollectible collectible = go.GetComponent<NumberCollectible>();
                    if (collectible == null)
                    {
                        collectible = go.AddComponent<NumberCollectible>();
                    }
                    collectible.numberValue = numVal;
                    
                    Debug.Log($"Otomatis mengonfigurasi objek collectible: {go.name} dengan nilai: {numVal}");
                }
            }
        }

        // Jalankan pengaman tembok agar tidak tembus
        EnsureWallColliders();
    }

    private void EnsureWallColliders()
    {
        // Cari semua GameObject di scene
        GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
        
        foreach (GameObject go in allObjects)
        {
            if (go.hideFlags != HideFlags.None || !go.scene.isLoaded)
                continue;

            string nameLower = go.name.ToLower();
            // Cek apakah objek ini bagian dari labirin/tembok
            if (nameLower.Contains("wall") || nameLower.Contains("tembok") || nameLower.Contains("labirin") || nameLower.Contains("labirinto"))
            {
                MeshFilter mf = go.GetComponent<MeshFilter>();
                if (mf != null)
                {
                    Collider col = go.GetComponent<Collider>();
                    if (col == null)
                    {
                        // Tambahkan MeshCollider untuk bentuk yang kompleks agar presisi
                        col = go.AddComponent<MeshCollider>();
                        Debug.Log($"Secara dinamis memasang MeshCollider pada tembok: {go.name}");
                    }
                }
            }
        }
    }

    private void SetupPortal()
    {
        // Cari script Portal di scene
        Portal portalComponent = FindObjectOfType<Portal>();
        if (portalComponent != null)
        {
            GameObject portalGO = portalComponent.gameObject;

            // 1. Jadikan portal fisik UTAMA padat (MeshCollider) agar tangga bisa dinaiki
            // Hapus BoxCollider lama jika sebelumnya ditambahkan oleh script kita
            BoxCollider oldBoxCol = portalGO.GetComponent<BoxCollider>();
            if (oldBoxCol != null)
            {
                Destroy(oldBoxCol);
            }

            MeshCollider meshCol = portalGO.GetComponent<MeshCollider>();
            if (meshCol == null)
            {
                meshCol = portalGO.AddComponent<MeshCollider>();
            }
            meshCol.isTrigger = false; // TIDAK trigger, melainkan solid!

            // 2. Tambahkan Rigidbody kinematic di objek utama untuk mendeteksi trigger anak
            Rigidbody rb = portalGO.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = portalGO.AddComponent<Rigidbody>();
            }
            rb.isKinematic = true;
            rb.useGravity = false;

            // 3. Buat objek anak khusus (Trigger Zone) untuk mendeteksi ketika player melewati pintu portal
            Transform triggerZoneTransform = portalGO.transform.Find("PortalTriggerZone");
            GameObject triggerZoneGO;
            if (triggerZoneTransform == null)
            {
                triggerZoneGO = new GameObject("PortalTriggerZone");
                triggerZoneGO.transform.SetParent(portalGO.transform, false);
            }
            else
            {
                triggerZoneGO = triggerZoneTransform.gameObject;
            }

            // Atur posisi trigger zone di tengah lengkungan pintu portal (agak tinggi dari tangga)
            triggerZoneGO.transform.localPosition = new Vector3(0f, 2.5f, 0f);
            
            BoxCollider triggerCol = triggerZoneGO.GetComponent<BoxCollider>();
            if (triggerCol == null)
            {
                triggerCol = triggerZoneGO.AddComponent<BoxCollider>();
            }
            triggerCol.isTrigger = true;
            triggerCol.size = new Vector3(3f, 4f, 1.5f); // Ukuran pintu portal

            // 4. Berdirikan visual portal agar tegak
            // Cari transform visual portal (biasanya bernama "LowWithFix" atau objek pertama)
            Transform visualTransform = portalGO.transform.Find("LowWithFix");
            if (visualTransform == null && portalGO.name.Contains("LowWithFix"))
            {
                visualTransform = portalGO.transform;
            }
            if (visualTransform == null && portalGO.transform.childCount > 0)
            {
                visualTransform = portalGO.transform.GetChild(0);
            }

            if (visualTransform != null)
            {
                // Hilangkan kemiringan X dan Z (mengubahnya menjadi 0) agar berdiri tegak
                Vector3 currentAngles = visualTransform.localEulerAngles;
                visualTransform.localEulerAngles = new Vector3(0, currentAngles.y, 0);
                
                Debug.Log($"Portal visual: {visualTransform.name} diatur berdiri tegak lurus.");
            }
        }
    }

    public void ShowGameOverUI(string reason = "Kamu tertangkap oleh Dino penjaga labirin!")
    {
        isTimerRunning = false; // Matikan timer saat game over

        if (reason.Contains("WAKTU HABIS"))
        {
            PlaySFX(gameOverClip);
        }
        else
        {
            PlaySFX(kenaDinoClip);
            StartCoroutine(PlayMeninggoyDelayed(0.6f));
        }

        // Pastikan game dijeda
        Time.timeScale = 0f;
        PlayerMovement.canMove = false;
        MouseLook.canLook = false;

        // Buka kunci kursor agar bisa klik tombol retry
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Pastikan ada EventSystem agar UI bisa menerima klik/sentuhan
        if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // Buat Canvas Game Over jika belum ada
        GameObject gameOverCanvasObj = new GameObject("GameOverCanvas");
        Canvas canvas = gameOverCanvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        
        CanvasScaler scaler = gameOverCanvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        gameOverCanvasObj.AddComponent<GraphicRaycaster>();

        // Background Panel (Overlay merah gelap semi-transparan)
        GameObject panelObj = new GameObject("GameOverPanel");
        panelObj.transform.SetParent(gameOverCanvasObj.transform, false);
        Image panelImage = panelObj.AddComponent<Image>();
        panelImage.color = new Color(0.12f, 0.02f, 0.02f, 0.95f); // Background merah darah pekat
        
        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;

        // Container Utama (Vertical Layout Group)
        GameObject layoutContainer = new GameObject("LayoutContainer");
        layoutContainer.transform.SetParent(panelObj.transform, false);
        
        VerticalLayoutGroup vLayout = layoutContainer.AddComponent<VerticalLayoutGroup>();
        vLayout.childAlignment = TextAnchor.MiddleCenter;
        vLayout.spacing = 40f;
        vLayout.childControlHeight = false;
        vLayout.childControlWidth = false;
        vLayout.childForceExpandHeight = false;
        vLayout.childForceExpandWidth = false;

        RectTransform containerRect = layoutContainer.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.1f, 0.1f);
        containerRect.anchorMax = new Vector2(0.9f, 0.9f);
        containerRect.pivot = new Vector2(0.5f, 0.5f);
        containerRect.sizeDelta = Vector2.zero;

        // 1. GAME OVER Text
        GameObject titleObj = new GameObject("GameOverText");
        titleObj.transform.SetParent(layoutContainer.transform, false);
        Text titleText = titleObj.AddComponent<Text>();
        titleText.text = "GAME OVER";
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = 90;
        titleText.fontStyle = FontStyle.Bold;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = new Color(0.85f, 0.1f, 0.1f); // Merah darah
        
        Outline titleOutline = titleObj.AddComponent<Outline>();
        titleOutline.effectColor = Color.black;
        titleOutline.effectDistance = new Vector2(3, -3);

        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.sizeDelta = new Vector2(800, 120);

        // 2. Subtitle Text
        GameObject subObj = new GameObject("GameOverSubtitle");
        subObj.transform.SetParent(layoutContainer.transform, false);
        Text subText = subObj.AddComponent<Text>();
        subText.text = reason;
        subText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        subText.fontSize = 24;
        subText.alignment = TextAnchor.MiddleCenter;
        subText.color = new Color(0.85f, 0.85f, 0.9f);
        
        RectTransform subRect = subObj.GetComponent<RectTransform>();
        subRect.sizeDelta = new Vector2(800, 50);

        // 3. Tombol Coba Lagi (Retry Button)
        GameObject retryBtnObj = new GameObject("RetryButton");
        retryBtnObj.transform.SetParent(layoutContainer.transform, false);
        Button retryBtn = retryBtnObj.AddComponent<Button>();
        Image retryImg = retryBtnObj.AddComponent<Image>();
        retryImg.color = new Color(0.6f, 0.12f, 0.12f); // Tombol merah tua
        
        Outline btnOutline = retryBtnObj.AddComponent<Outline>();
        btnOutline.effectColor = Color.black;
        btnOutline.effectDistance = new Vector2(1, -1);

        RectTransform retryRect = retryBtnObj.GetComponent<RectTransform>();
        retryRect.sizeDelta = new Vector2(250f, 65f);

        GameObject retryTxtObj = new GameObject("Label");
        retryTxtObj.transform.SetParent(retryBtnObj.transform, false);
        Text retryTxt = retryTxtObj.AddComponent<Text>();
        retryTxt.text = "COBA LAGI";
        retryTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        retryTxt.fontSize = 22;
        retryTxt.fontStyle = FontStyle.Bold;
        retryTxt.alignment = TextAnchor.MiddleCenter;
        retryTxt.color = Color.white;

        RectTransform retryTxtRect = retryTxtObj.GetComponent<RectTransform>();
        retryTxtRect.anchorMin = Vector2.zero;
        retryTxtRect.anchorMax = Vector2.one;
        retryTxtRect.sizeDelta = Vector2.zero;

        retryBtn.onClick.AddListener(() => {
            PlayButtonSound();
            // Reset timescale dan reload scene
            Time.timeScale = 1f;
            PlayerMovement.canMove = true;
            MouseLook.canLook = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
    }
}
