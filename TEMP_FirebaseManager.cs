// TEMPORARY FirebaseManager.cs - Use this until Firebase SDK is installed
// Replace this file with the real FirebaseManager.cs after Firebase setup

using UnityEngine;
using System;

public class FirebaseManager : MonoBehaviour
{
    public static FirebaseManager Instance;
    
    // Temporary dummy events
    public System.Action<float> OnCatHappinessChanged;
    public System.Action<float> OnCatWeightChanged;
    public System.Action<bool> OnCatFeedingStatusChanged;
    public System.Action<bool> OnPartnerOnlineStatusChanged;
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        Debug.Log("TEMPORARY Firebase Manager - Replace after Firebase setup!");
    }

    // Dummy methods that do nothing but prevent errors
    public void UpdateCatHappiness(float happiness) { Debug.Log($"Temp: Update happiness to {happiness}"); }
    public void UpdateCatWeight(float weight) { Debug.Log($"Temp: Update weight to {weight}"); }
    public void UpdateCatFeedingStatus(bool fed) { Debug.Log($"Temp: Update feeding status to {fed}"); }
    public void CreateNewGame(string catName) { Debug.Log($"Temp: Create game with cat {catName}"); }
    public void JoinGame(string gameCode) { Debug.Log($"Temp: Join game {gameCode}"); }
    public string GetGameCode() { return "TEMP123"; }
    public bool IsReady() { return true; }
    public bool IsPartnerOnline() { return false; }
    public void SendChatMessage(string message) { Debug.Log($"Temp: Send message: {message}"); }
    public void CreateStickyNote(string text, float x, float y) { Debug.Log($"Temp: Create note: {text}"); }
}

// Temporary data structures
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
