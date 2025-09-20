// ChatSystem.cs
// Manages the real-time chat functionality between cooperative partners.
// Only active when both players are online simultaneously.

using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class ChatSystem : MonoBehaviour
{
    [Header("UI References")]
    public GameObject chatPanel;
    public InputField messageInput;
    public Button sendButton;
    public ScrollRect chatScrollRect;
    public Transform messageContainer;
    public GameObject messageTemplate;
    
    [Header("Settings")]
    public int maxMessagesDisplayed = 50;
    public bool autoScrollToBottom = true;
    
    [Header("Visual Settings")]
    public Color myMessageColor = Color.blue;
    public Color partnerMessageColor = Color.green;
    
    private List<GameObject> messageObjects = new List<GameObject>();
    private bool isChatEnabled = false;

    void Start()
    {
        InitializeChat();
        SetupUI();
    }

    void Update()
    {
        // Handle Enter key for sending messages
        if (isChatEnabled && Input.GetKeyDown(KeyCode.Return) && messageInput.isFocused)
        {
            SendMessage();
        }
    }

    #region Initialization

    /// <summary>
    /// Initializes the chat system and subscribes to Firebase events.
    /// </summary>
    private void InitializeChat()
    {
        // Subscribe to Firebase events
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.OnPartnerOnlineStatusChanged += OnPartnerStatusChanged;
            FirebaseManager.Instance.OnNewChatMessage += OnNewChatMessage;
        }
        
        // Initially disable chat (until partner comes online)
        SetChatEnabled(false);
        
        // Hide message template
        if (messageTemplate != null)
            messageTemplate.SetActive(false);
    }

    /// <summary>
    /// Sets up UI button listeners and input field events.
    /// </summary>
    private void SetupUI()
    {
        if (sendButton != null)
            sendButton.onClick.AddListener(SendMessage);
        
        if (messageInput != null)
        {
            messageInput.onEndEdit.AddListener(OnMessageInputEndEdit);
        }
    }

    #endregion

    #region Chat State Management

    /// <summary>
    /// Enables or disables the chat interface based on partner availability.
    /// </summary>
    /// <param name="enabled">Whether chat should be enabled</param>
    private void SetChatEnabled(bool enabled)
    {
        isChatEnabled = enabled;
        
        if (chatPanel != null)
            chatPanel.SetActive(enabled);
        
        if (messageInput != null)
            messageInput.interactable = enabled;
        
        if (sendButton != null)
            sendButton.interactable = enabled;
        
        Debug.Log($"Chat {(enabled ? "enabled" : "disabled")}");
    }

    /// <summary>
    /// Called when partner's online status changes.
    /// </summary>
    /// <param name="isOnline">Whether partner is currently online</param>
    private void OnPartnerStatusChanged(bool isOnline)
    {
        SetChatEnabled(isOnline);
        
        if (isOnline)
        {
            AddSystemMessage("Partner joined the chat!");
        }
        else
        {
            AddSystemMessage("Partner left the chat.");
        }
    }

    #endregion

    #region Message Sending

    /// <summary>
    /// Sends a chat message to the partner.
    /// </summary>
    public void SendMessage()
    {
        if (!isChatEnabled || messageInput == null) return;
        
        string messageText = messageInput.text.Trim();
        if (string.IsNullOrEmpty(messageText)) return;
        
        // Send message through Firebase
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.SendChatMessage(messageText);
        }
        
        // Clear input field
        messageInput.text = "";
        messageInput.ActivateInputField(); // Keep focus for rapid messaging
    }

    /// <summary>
    /// Handles when the message input field editing ends.
    /// </summary>
    /// <param name="message">The final message text</param>
    private void OnMessageInputEndEdit(string message)
    {
        // If user pressed Enter, send the message
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            SendMessage();
        }
    }

    #endregion

    #region Message Display

    /// <summary>
    /// Called when a new chat message is received from Firebase.
    /// </summary>
    /// <param name="chatMessage">The received chat message</param>
    private void OnNewChatMessage(ChatMessage chatMessage)
    {
        if (chatMessage == null) return;
        
        // Determine if this message is from us or our partner
        string currentUserId = FirebaseManager.Instance != null ? 
            FirebaseManager.Instance.gameObject.GetComponent<FirebaseManager>().currentUserId : "";
        
        bool isMyMessage = chatMessage.author == currentUserId;
        
        // Display the message
        DisplayMessage(chatMessage.text, isMyMessage, chatMessage.timestamp);
    }

    /// <summary>
    /// Displays a chat message in the UI.
    /// </summary>
    /// <param name="messageText">The text of the message</param>
    /// <param name="isMyMessage">Whether this message was sent by the current player</param>
    /// <param name="timestamp">When the message was sent</param>
    private void DisplayMessage(string messageText, bool isMyMessage, long timestamp = 0)
    {
        if (messageTemplate == null || messageContainer == null) return;
        
        // Create new message object from template
        GameObject newMessage = Instantiate(messageTemplate, messageContainer);
        newMessage.SetActive(true);
        
        // Set up message content
        Text messageTextComponent = newMessage.GetComponentInChildren<Text>();
        if (messageTextComponent != null)
        {
            messageTextComponent.text = messageText;
            messageTextComponent.color = isMyMessage ? myMessageColor : partnerMessageColor;
        }
        
        // Add timestamp if available
        // Format timestamp and add to message if you have a timestamp display component
        
        // Add to our tracking list
        messageObjects.Add(newMessage);
        
        // Remove old messages if we exceed the limit
        while (messageObjects.Count > maxMessagesDisplayed)
        {
            GameObject oldMessage = messageObjects[0];
            messageObjects.RemoveAt(0);
            if (oldMessage != null)
                Destroy(oldMessage);
        }
        
        // Auto-scroll to bottom
        if (autoScrollToBottom && chatScrollRect != null)
        {
            // Wait one frame for layout to update, then scroll
            StartCoroutine(ScrollToBottomCoroutine());
        }
    }

    /// <summary>
    /// Displays a system message (like partner joining/leaving).
    /// </summary>
    /// <param name="messageText">The system message text</param>
    private void AddSystemMessage(string messageText)
    {
        if (messageTemplate == null || messageContainer == null) return;
        
        GameObject newMessage = Instantiate(messageTemplate, messageContainer);
        newMessage.SetActive(true);
        
        Text messageTextComponent = newMessage.GetComponentInChildren<Text>();
        if (messageTextComponent != null)
        {
            messageTextComponent.text = $"<i>{messageText}</i>";
            messageTextComponent.color = Color.gray;
        }
        
        messageObjects.Add(newMessage);
        
        // Auto-scroll to show system message
        if (autoScrollToBottom && chatScrollRect != null)
        {
            StartCoroutine(ScrollToBottomCoroutine());
        }
    }

    /// <summary>
    /// Scrolls the chat to the bottom to show the latest message.
    /// </summary>
    private System.Collections.IEnumerator ScrollToBottomCoroutine()
    {
        yield return new WaitForEndOfFrame();
        
        if (chatScrollRect != null)
        {
            chatScrollRect.verticalNormalizedPosition = 0f;
        }
    }

    #endregion

    #region Public API

    /// <summary>
    /// Checks if chat is currently enabled.
    /// </summary>
    /// <returns>True if chat is enabled</returns>
    public bool IsChatEnabled()
    {
        return isChatEnabled;
    }

    /// <summary>
    /// Clears all chat messages.
    /// </summary>
    public void ClearChat()
    {
        foreach (GameObject messageObj in messageObjects)
        {
            if (messageObj != null)
                Destroy(messageObj);
        }
        messageObjects.Clear();
    }

    /// <summary>
    /// Manually focuses the message input field.
    /// </summary>
    public void FocusMessageInput()
    {
        if (messageInput != null && isChatEnabled)
        {
            messageInput.ActivateInputField();
        }
    }

    #endregion

    #region Cleanup

    void OnDestroy()
    {
        // Unsubscribe from Firebase events
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.OnPartnerOnlineStatusChanged -= OnPartnerStatusChanged;
            FirebaseManager.Instance.OnNewChatMessage -= OnNewChatMessage;
        }
    }

    #endregion
}
