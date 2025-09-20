// FirebaseManager.cs
// Manages all Firebase operations including real-time synchronization, authentication, and data persistence.
// This is the bridge between Unity and the Firebase backend, handling the cooperative multiplayer features.

using UnityEngine;
using Firebase;
using Firebase.Database;
using Firebase.Auth;
using Firebase.Extensions;
using System;
using System.Collections.Generic;

public class FirebaseManager : MonoBehaviour
{
    [Header("Firebase Status")]
    public static FirebaseManager Instance;
    
    [SerializeField] private bool isFirebaseInitialized = false;
    [SerializeField] private bool isUserAuthenticated = false;
    
    // Firebase references
    private DatabaseReference dbReference;
    private FirebaseAuth auth;
    
    [Header("Game Session")]
    [SerializeField] private string currentGameId = ""; // Set when joining/creating a game
    [SerializeField] private string currentUserId = "";
    [SerializeField] private string partnerUserId = "";
    
    [Header("Connection Status")]
    [SerializeField] private bool isPartnerOnline = false;
    [SerializeField] private bool isConnectedToDatabase = false;

    // Events for notifying other systems
    public System.Action<float> OnCatHappinessChanged;
    public System.Action<float> OnCatWeightChanged;
    public System.Action<bool> OnCatFeedingStatusChanged;
    public System.Action<bool> OnPartnerOnlineStatusChanged;
    public System.Action<ChatMessage> OnNewChatMessage;
    public System.Action<StickyNote> OnNewStickyNote;
    public System.Action<StickyNote> OnStickyNoteRemoved;

    #region Unity Lifecycle
    
    void Awake()
    {
        // Singleton pattern - only one FirebaseManager should exist
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        InitializeFirebase();
    }

    void OnApplicationPause(bool pauseStatus)
    {
        // Handle app going to background/foreground
        if (!pauseStatus && isFirebaseInitialized)
        {
            // App came back to foreground, refresh connection
            RefreshConnection();
        }
    }

    #endregion

    #region Firebase Initialization

    /// <summary>
    /// Initializes Firebase and sets up the foundation for all backend operations.
    /// </summary>
    private void InitializeFirebase()
    {
        Debug.Log("Initializing Firebase...");
        
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task => {
            if (task.Exception != null)
            {
                Debug.LogError($"Failed to initialize Firebase: {task.Exception}");
                return;
            }

            var dependencyStatus = task.Result;
            if (dependencyStatus == DependencyStatus.Available)
            {
                Debug.Log("Firebase initialized successfully!");
                isFirebaseInitialized = true;
                
                // Initialize Firebase services
                dbReference = FirebaseDatabase.DefaultInstance.RootReference;
                auth = FirebaseAuth.DefaultInstance;
                
                // Set up database connection monitoring
                SetupConnectionMonitoring();
                
                // Try to authenticate user (anonymous for now)
                AuthenticateUser();
            }
            else
            {
                Debug.LogError($"Could not resolve Firebase dependencies: {dependencyStatus}");
            }
        });
    }

    /// <summary>
    /// Sets up monitoring for database connection status.
    /// </summary>
    private void SetupConnectionMonitoring()
    {
        DatabaseReference connectedRef = FirebaseDatabase.DefaultInstance.GetReference(".info/connected");
        connectedRef.ValueChanged += HandleConnectionChanged;
    }

    private void HandleConnectionChanged(object sender, ValueChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.LogError($"Connection monitoring error: {args.DatabaseError.Message}");
            return;
        }

        isConnectedToDatabase = args.Snapshot.GetValue<bool>();
        Debug.Log($"Database connection status: {(isConnectedToDatabase ? "Connected" : "Disconnected")}");
        
        if (isConnectedToDatabase && !string.IsNullOrEmpty(currentGameId))
        {
            RefreshConnection();
        }
    }

    #endregion

    #region Authentication

    /// <summary>
    /// Authenticates the user (anonymously for now, but can be extended to email/password).
    /// </summary>
    private void AuthenticateUser()
    {
        auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(task => {
            if (task.IsCanceled)
            {
                Debug.LogError("Authentication was canceled.");
                return;
            }
            if (task.IsFaulted)
            {
                Debug.LogError($"Authentication failed: {task.Exception}");
                return;
            }

            FirebaseUser newUser = task.Result;
            currentUserId = newUser.UserId;
            isUserAuthenticated = true;
            Debug.Log($"User authenticated successfully: {currentUserId}");
        });
    }

    #endregion

    #region Game Session Management

    /// <summary>
    /// Creates a new solo game that can later be shared with a partner.
    /// </summary>
    /// <param name="catName">The name for the new cat</param>
    public void CreateNewGame(string catName)
    {
        if (!isUserAuthenticated)
        {
            Debug.LogError("Cannot create game: User not authenticated");
            return;
        }

        // Generate a unique game ID
        currentGameId = dbReference.Child("games").Push().Key;
        
        // Create the initial game data structure as per the design document
        Dictionary<string, object> gameData = new Dictionary<string, object>
        {
            ["players"] = new Dictionary<string, object>
            {
                [currentUserId] = true
            },
            ["cat"] = new Dictionary<string, object>
            {
                ["name"] = catName,
                ["weight"] = 5.0f,
                ["happiness"] = 85f,
                ["hasBeenFedToday"] = false,
                ["lastFedTimestamp"] = ServerValue.Timestamp
            },
            ["corkboard"] = new Dictionary<string, object>(),
            ["inventory"] = new Dictionary<string, object>(),
            ["createdAt"] = ServerValue.Timestamp
        };

        dbReference.Child("games").Child(currentGameId).SetValueAsync(gameData)
            .ContinueWithOnMainThread(task => {
                if (task.IsCompletedSuccessfully)
                {
                    Debug.Log($"Game created successfully with ID: {currentGameId}");
                    StartListeningToGameData();
                }
                else
                {
                    Debug.LogError($"Failed to create game: {task.Exception}");
                }
            });
    }

    /// <summary>
    /// Joins an existing game using a game code.
    /// </summary>
    /// <param name="gameCode">The game ID to join</param>
    public void JoinGame(string gameCode)
    {
        if (!isUserAuthenticated)
        {
            Debug.LogError("Cannot join game: User not authenticated");
            return;
        }

        currentGameId = gameCode;
        
        // Add this user to the game's player list
        dbReference.Child("games").Child(currentGameId).Child("players").Child(currentUserId)
            .SetValueAsync(true)
            .ContinueWithOnMainThread(task => {
                if (task.IsCompletedSuccessfully)
                {
                    Debug.Log($"Successfully joined game: {currentGameId}");
                    StartListeningToGameData();
                }
                else
                {
                    Debug.LogError($"Failed to join game: {task.Exception}");
                }
            });
    }

    /// <summary>
    /// Gets the current game ID for sharing with a partner.
    /// </summary>
    /// <returns>The current game's ID for sharing</returns>
    public string GetGameCode()
    {
        return currentGameId;
    }

    #endregion

    #region Real-time Data Synchronization

    /// <summary>
    /// Sets up all the real-time listeners for game data synchronization.
    /// This is the core of the cooperative experience.
    /// </summary>
    private void StartListeningToGameData()
    {
        if (string.IsNullOrEmpty(currentGameId)) return;

        // Listen for cat data changes (happiness, weight, feeding status)
        ListenForCatDataChanges();
        
        // Listen for player online status
        ListenForPlayerStatusChanges();
        
        // Listen for chat messages
        ListenForChatMessages();
        
        // Listen for sticky notes (corkboard)
        ListenForStickyNotes();
    }

    /// <summary>
    /// Listens for changes to the cat's core data (happiness, weight, feeding status).
    /// This ensures both players see the same cat state in real-time.
    /// </summary>
    private void ListenForCatDataChanges()
    {
        string catPath = $"games/{currentGameId}/cat";
        
        dbReference.Child(catPath).ValueChanged += HandleCatDataChanged;
    }

    private void HandleCatDataChanged(object sender, ValueChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.LogError($"Cat data error: {args.DatabaseError.Message}");
            return;
        }

        if (args.Snapshot.Exists)
        {
            var catData = args.Snapshot.Value as Dictionary<string, object>;
            if (catData != null)
            {
                // Parse and notify about cat data changes
                if (catData.ContainsKey("happiness"))
                {
                    float happiness = Convert.ToSingle(catData["happiness"]);
                    OnCatHappinessChanged?.Invoke(happiness);
                }
                
                if (catData.ContainsKey("weight"))
                {
                    float weight = Convert.ToSingle(catData["weight"]);
                    OnCatWeightChanged?.Invoke(weight);
                }
                
                if (catData.ContainsKey("hasBeenFedToday"))
                {
                    bool hasBeenFed = Convert.ToBoolean(catData["hasBeenFedToday"]);
                    OnCatFeedingStatusChanged?.Invoke(hasBeenFed);
                }
                
                Debug.Log("Cat data synchronized from database");
            }
        }
    }

    /// <summary>
    /// Monitors partner's online status for enabling/disabling real-time chat.
    /// </summary>
    private void ListenForPlayerStatusChanges()
    {
        string playersPath = $"games/{currentGameId}/players";
        
        dbReference.Child(playersPath).ValueChanged += HandlePlayerStatusChanged;
    }

    private void HandlePlayerStatusChanged(object sender, ValueChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.LogError($"Player status error: {args.DatabaseError.Message}");
            return;
        }

        if (args.Snapshot.Exists)
        {
            var players = args.Snapshot.Value as Dictionary<string, object>;
            if (players != null)
            {
                // Find partner's user ID (the one that's not us)
                foreach (var player in players.Keys)
                {
                    if (player != currentUserId)
                    {
                        partnerUserId = player;
                        break;
                    }
                }
                
                // For now, assume partner is online if they're in the game
                // In a more advanced implementation, you'd track actual online presence
                bool wasPartnerOnline = isPartnerOnline;
                isPartnerOnline = !string.IsNullOrEmpty(partnerUserId);
                
                if (wasPartnerOnline != isPartnerOnline)
                {
                    OnPartnerOnlineStatusChanged?.Invoke(isPartnerOnline);
                    Debug.Log($"Partner {(isPartnerOnline ? "joined" : "left")} the game");
                }
            }
        }
    }

    #endregion

    #region Cat Data Updates

    /// <summary>
    /// Updates the cat's happiness in the database.
    /// </summary>
    /// <param name="newHappiness">The new happiness value (0-100)</param>
    public void UpdateCatHappiness(float newHappiness)
    {
        if (!isConnectedToDatabase || string.IsNullOrEmpty(currentGameId)) return;
        
        string path = $"games/{currentGameId}/cat/happiness";
        dbReference.Child(path).SetValueAsync(newHappiness)
            .ContinueWithOnMainThread(task => {
                if (!task.IsCompletedSuccessfully)
                {
                    Debug.LogError($"Failed to update happiness: {task.Exception}");
                }
            });
    }

    /// <summary>
    /// Updates the cat's weight in the database.
    /// </summary>
    /// <param name="newWeight">The new weight value</param>
    public void UpdateCatWeight(float newWeight)
    {
        if (!isConnectedToDatabase || string.IsNullOrEmpty(currentGameId)) return;
        
        string path = $"games/{currentGameId}/cat/weight";
        dbReference.Child(path).SetValueAsync(newWeight)
            .ContinueWithOnMainThread(task => {
                if (!task.IsCompletedSuccessfully)
                {
                    Debug.LogError($"Failed to update weight: {task.Exception}");
                }
            });
    }

    /// <summary>
    /// Updates the cat's feeding status for today.
    /// </summary>
    /// <param name="hasBeenFed">Whether the cat has been fed today</param>
    public void UpdateCatFeedingStatus(bool hasBeenFed)
    {
        if (!isConnectedToDatabase || string.IsNullOrEmpty(currentGameId)) return;
        
        var updates = new Dictionary<string, object>
        {
            [$"games/{currentGameId}/cat/hasBeenFedToday"] = hasBeenFed,
            [$"games/{currentGameId}/cat/lastFedTimestamp"] = ServerValue.Timestamp
        };
        
        dbReference.UpdateChildrenAsync(updates)
            .ContinueWithOnMainThread(task => {
                if (!task.IsCompletedSuccessfully)
                {
                    Debug.LogError($"Failed to update feeding status: {task.Exception}");
                }
            });
    }

    #endregion

    #region Communication Features

    /// <summary>
    /// Sends a chat message to the partner (real-time chat).
    /// </summary>
    /// <param name="message">The message to send</param>
    public void SendChatMessage(string message)
    {
        if (!isPartnerOnline || string.IsNullOrEmpty(currentGameId)) return;
        
        var messageData = new Dictionary<string, object>
        {
            ["author"] = currentUserId,
            ["text"] = message,
            ["timestamp"] = ServerValue.Timestamp
        };
        
        dbReference.Child($"games/{currentGameId}/chat").Push().SetValueAsync(messageData)
            .ContinueWithOnMainThread(task => {
                if (!task.IsCompletedSuccessfully)
                {
                    Debug.LogError($"Failed to send chat message: {task.Exception}");
                }
            });
    }

    /// <summary>
    /// Listens for new chat messages.
    /// </summary>
    private void ListenForChatMessages()
    {
        string chatPath = $"games/{currentGameId}/chat";
        
        dbReference.Child(chatPath).ChildAdded += HandleNewChatMessage;
    }

    private void HandleNewChatMessage(object sender, ChildChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.LogError($"Chat message error: {args.DatabaseError.Message}");
            return;
        }

        var messageData = args.Snapshot.Value as Dictionary<string, object>;
        if (messageData != null)
        {
            var chatMessage = new ChatMessage
            {
                id = args.Snapshot.Key,
                author = messageData["author"].ToString(),
                text = messageData["text"].ToString(),
                timestamp = Convert.ToInt64(messageData["timestamp"])
            };
            
            OnNewChatMessage?.Invoke(chatMessage);
        }
    }

    /// <summary>
    /// Creates a new sticky note on the corkboard.
    /// </summary>
    /// <param name="noteText">The text content of the note</param>
    /// <param name="positionX">X position on the corkboard</param>
    /// <param name="positionY">Y position on the corkboard</param>
    public void CreateStickyNote(string noteText, float positionX = 0f, float positionY = 0f)
    {
        if (string.IsNullOrEmpty(currentGameId)) return;
        
        var noteData = new Dictionary<string, object>
        {
            ["author"] = currentUserId,
            ["text"] = noteText,
            ["positionX"] = positionX,
            ["positionY"] = positionY,
            ["timestamp"] = ServerValue.Timestamp
        };
        
        dbReference.Child($"games/{currentGameId}/corkboard").Push().SetValueAsync(noteData)
            .ContinueWithOnMainThread(task => {
                if (!task.IsCompletedSuccessfully)
                {
                    Debug.LogError($"Failed to create sticky note: {task.Exception}");
                }
            });
    }

    /// <summary>
    /// Listens for changes to the corkboard (sticky notes).
    /// </summary>
    private void ListenForStickyNotes()
    {
        string corkboardPath = $"games/{currentGameId}/corkboard";
        
        dbReference.Child(corkboardPath).ChildAdded += HandleNewStickyNote;
        dbReference.Child(corkboardPath).ChildRemoved += HandleStickyNoteRemoved;
    }

    private void HandleNewStickyNote(object sender, ChildChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.LogError($"Sticky note error: {args.DatabaseError.Message}");
            return;
        }

        var noteData = args.Snapshot.Value as Dictionary<string, object>;
        if (noteData != null)
        {
            var stickyNote = new StickyNote
            {
                id = args.Snapshot.Key,
                author = noteData["author"].ToString(),
                text = noteData["text"].ToString(),
                positionX = Convert.ToSingle(noteData["positionX"]),
                positionY = Convert.ToSingle(noteData["positionY"]),
                timestamp = Convert.ToInt64(noteData["timestamp"])
            };
            
            OnNewStickyNote?.Invoke(stickyNote);
        }
    }

    private void HandleStickyNoteRemoved(object sender, ChildChangedEventArgs args)
    {
        if (args.DatabaseError != null)
        {
            Debug.LogError($"Sticky note removal error: {args.DatabaseError.Message}");
            return;
        }

        var stickyNote = new StickyNote { id = args.Snapshot.Key };
        OnStickyNoteRemoved?.Invoke(stickyNote);
    }

    #endregion

    #region Utility Methods

    /// <summary>
    /// Refreshes the connection and re-establishes listeners.
    /// </summary>
    private void RefreshConnection()
    {
        if (!string.IsNullOrEmpty(currentGameId))
        {
            StartListeningToGameData();
        }
    }

    /// <summary>
    /// Checks if the Firebase system is ready for operations.
    /// </summary>
    /// <returns>True if Firebase is initialized and user is authenticated</returns>
    public bool IsReady()
    {
        return isFirebaseInitialized && isUserAuthenticated;
    }

    /// <summary>
    /// Gets the current partner's online status.
    /// </summary>
    /// <returns>True if partner is currently online</returns>
    public bool IsPartnerOnline()
    {
        return isPartnerOnline;
    }

    #endregion
}

// Data structures for communication features
[System.Serializable]
public class ChatMessage
{
    public string id;
    public string author;
    public string text;
    public long timestamp;
}

[System.Serializable]
public class StickyNote
{
    public string id;
    public string author;
    public string text;
    public float positionX;
    public float positionY;
    public long timestamp;
}
