// GameSession.cs
// Manages the overall game session, including solo/cooperative mode transitions
// and coordinating between different game systems.

using UnityEngine;
using UnityEngine.UI;

public class GameSession : MonoBehaviour
{
    [Header("Game Mode")]
    public GameMode currentMode = GameMode.Solo;
    
    [Header("References")]
    public CatController catController;
    public CatDataSync catDataSync;
    
    [Header("UI References")]
    public Button feedButton;
    public Button playButton;
    public Button petButton;
    public Text statusText;
    public Text partnerStatusText;
    public InputField gameCodeInput;
    public Button joinGameButton;
    public Button createGameButton;
    
    [Header("Game State")]
    public bool isGameActive = false;
    public string currentGameCode = "";

    public enum GameMode
    {
        Solo,        // Single player mode
        Cooperative  // Two player shared mode
    }

    void Start()
    {
        InitializeGame();
        SetupUI();
    }

    void Update()
    {
        UpdateUI();
    }

    #region Initialization

    /// <summary>
    /// Initializes the game session and sets up initial state.
    /// </summary>
    private void InitializeGame()
    {
        // Subscribe to Firebase manager events
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.OnPartnerOnlineStatusChanged += OnPartnerStatusChanged;
        }
        
        // Start in solo mode
        StartSoloGame();
    }

    /// <summary>
    /// Sets up UI button listeners and initial states.
    /// </summary>
    private void SetupUI()
    {
        if (feedButton != null)
            feedButton.onClick.AddListener(OnFeedButtonClicked);
        
        if (playButton != null)
            playButton.onClick.AddListener(OnPlayButtonClicked);
        
        if (petButton != null)
            petButton.onClick.AddListener(OnPetButtonClicked);
        
        if (joinGameButton != null)
            joinGameButton.onClick.AddListener(OnJoinGameClicked);
        
        if (createGameButton != null)
            createGameButton.onClick.AddListener(OnCreateGameClicked);
    }

    #endregion

    #region Game Mode Management

    /// <summary>
    /// Starts a solo game session.
    /// </summary>
    public void StartSoloGame()
    {
        currentMode = GameMode.Solo;
        isGameActive = true;
        
        Debug.Log("Started solo game mode");
        
        // In solo mode, the cat data is only local
        if (catDataSync != null)
            catDataSync.enableAutoSync = false;
    }

    /// <summary>
    /// Transitions to cooperative mode by creating a new shared game.
    /// </summary>
    public void CreateCooperativeGame()
    {
        if (FirebaseManager.Instance == null || !FirebaseManager.Instance.IsReady())
        {
            Debug.LogError("Cannot create cooperative game: Firebase not ready");
            return;
        }
        
        // Create new game with current cat's name
        string catName = catController != null ? catController.catName : "Mittens";
        FirebaseManager.Instance.CreateNewGame(catName);
        
        // Transition to cooperative mode
        currentMode = GameMode.Cooperative;
        currentGameCode = FirebaseManager.Instance.GetGameCode();
        
        // Enable data syncing
        if (catDataSync != null)
        {
            catDataSync.enableAutoSync = true;
            catDataSync.ForceSyncToFirebase(); // Sync current cat state
        }
        
        Debug.Log($"Created cooperative game with code: {currentGameCode}");
    }

    /// <summary>
    /// Joins an existing cooperative game using a game code.
    /// </summary>
    /// <param name="gameCode">The game code to join</param>
    public void JoinCooperativeGame(string gameCode)
    {
        if (FirebaseManager.Instance == null || !FirebaseManager.Instance.IsReady())
        {
            Debug.LogError("Cannot join cooperative game: Firebase not ready");
            return;
        }
        
        FirebaseManager.Instance.JoinGame(gameCode);
        
        // Transition to cooperative mode
        currentMode = GameMode.Cooperative;
        currentGameCode = gameCode;
        
        // Enable data syncing
        if (catDataSync != null)
            catDataSync.enableAutoSync = true;
        
        Debug.Log($"Joined cooperative game with code: {gameCode}");
    }

    #endregion

    #region UI Event Handlers

    /// <summary>
    /// Handles the feed button being clicked.
    /// </summary>
    private void OnFeedButtonClicked()
    {
        if (catController != null)
        {
            catController.FeedCat();
        }
    }

    /// <summary>
    /// Handles the play button being clicked.
    /// </summary>
    private void OnPlayButtonClicked()
    {
        if (catController != null)
        {
            catController.PlayWithCat();
        }
    }

    /// <summary>
    /// Handles the pet button being clicked.
    /// </summary>
    private void OnPetButtonClicked()
    {
        if (catController != null)
        {
            catController.PetCat();
        }
    }

    /// <summary>
    /// Handles creating a new cooperative game.
    /// </summary>
    private void OnCreateGameClicked()
    {
        CreateCooperativeGame();
    }

    /// <summary>
    /// Handles joining an existing cooperative game.
    /// </summary>
    private void OnJoinGameClicked()
    {
        if (gameCodeInput != null && !string.IsNullOrEmpty(gameCodeInput.text))
        {
            JoinCooperativeGame(gameCodeInput.text);
        }
    }

    #endregion

    #region Firebase Event Handlers

    /// <summary>
    /// Called when partner's online status changes.
    /// </summary>
    private void OnPartnerStatusChanged(bool isOnline)
    {
        Debug.Log($"Partner is now {(isOnline ? "online" : "offline")}");
        
        // Update UI to reflect partner status
        // Enable/disable real-time chat based on partner status
    }

    #endregion

    #region UI Updates

    /// <summary>
    /// Updates the UI elements based on current game state.
    /// </summary>
    private void UpdateUI()
    {
        // Update status text
        if (statusText != null)
        {
            string modeText = currentMode == GameMode.Solo ? "Solo Mode" : "Cooperative Mode";
            string feedStatus = catController != null && catController.hasBeenFedToday ? "Fed today" : "Not fed today";
            statusText.text = $"{modeText}\n{feedStatus}";
        }
        
        // Update partner status
        if (partnerStatusText != null)
        {
            if (currentMode == GameMode.Cooperative)
            {
                bool partnerOnline = FirebaseManager.Instance != null && FirebaseManager.Instance.IsPartnerOnline();
                partnerStatusText.text = $"Partner: {(partnerOnline ? "Online" : "Offline")}";
            }
            else
            {
                partnerStatusText.text = "Solo Mode";
            }
        }
        
        // Update feed button interactability
        if (feedButton != null && catController != null)
        {
            // In cooperative mode, always allow feeding (consequences handled by game logic)
            // In solo mode, you might want different rules
            feedButton.interactable = true;
            
            // Change button text based on feeding status
            Text buttonText = feedButton.GetComponentInChildren<Text>();
            if (buttonText != null)
            {
                buttonText.text = catController.hasBeenFedToday ? "Feed Again? (Overfeeding!)" : "Feed Cat";
            }
        }
    }

    #endregion

    #region Public API

    /// <summary>
    /// Gets the current game mode.
    /// </summary>
    /// <returns>Current game mode</returns>
    public GameMode GetCurrentMode()
    {
        return currentMode;
    }

    /// <summary>
    /// Gets the current game code for sharing.
    /// </summary>
    /// <returns>Game code string, empty if in solo mode</returns>
    public string GetGameCode()
    {
        return currentGameCode;
    }

    /// <summary>
    /// Checks if the game is in cooperative mode.
    /// </summary>
    /// <returns>True if in cooperative mode</returns>
    public bool IsCooperativeMode()
    {
        return currentMode == GameMode.Cooperative;
    }

    #endregion
}
