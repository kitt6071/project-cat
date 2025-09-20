// CorkboardSystem.cs
// Manages the asynchronous sticky note corkboard system.
// This is a key feature for communication between partners who aren't online simultaneously.

using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class CorkboardSystem : MonoBehaviour
{
    [Header("UI References")]
    public GameObject corkboardPanel;
    public Transform corkboardContainer;
    public GameObject stickyNoteTemplate;
    public Button addNoteButton;
    public InputField newNoteInput;
    public GameObject noteCreationPanel;
    public Button saveNoteButton;
    public Button cancelNoteButton;
    
    [Header("Visual Settings")]
    public Color myNoteColor = Color.yellow;
    public Color partnerNoteColor = Color.lightblue;
    public Vector2 noteSize = new Vector2(150f, 100f);
    public Vector2 corkboardSize = new Vector2(800f, 600f);
    
    [Header("Interaction Settings")]
    public bool allowNoteRepositioning = true;
    public bool allowNoteDeletion = true;
    
    private Dictionary<string, GameObject> stickyNoteObjects = new Dictionary<string, GameObject>();
    private bool isCreatingNote = false;
    private Vector2 nextNotePosition = Vector2.zero;

    void Start()
    {
        InitializeCorkboard();
        SetupUI();
    }

    #region Initialization

    /// <summary>
    /// Initializes the corkboard system and subscribes to Firebase events.
    /// </summary>
    private void InitializeCorkboard()
    {
        // Subscribe to Firebase events
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.OnNewStickyNote += OnNewStickyNote;
            FirebaseManager.Instance.OnStickyNoteRemoved += OnStickyNoteRemoved;
        }
        
        // Hide note creation panel initially
        if (noteCreationPanel != null)
            noteCreationPanel.SetActive(false);
        
        // Hide sticky note template
        if (stickyNoteTemplate != null)
            stickyNoteTemplate.SetActive(false);
    }

    /// <summary>
    /// Sets up UI button listeners and events.
    /// </summary>
    private void SetupUI()
    {
        if (addNoteButton != null)
            addNoteButton.onClick.AddListener(StartNoteCreation);
        
        if (saveNoteButton != null)
            saveNoteButton.onClick.AddListener(SaveNewNote);
        
        if (cancelNoteButton != null)
            cancelNoteButton.onClick.AddListener(CancelNoteCreation);
        
        if (newNoteInput != null)
        {
            newNoteInput.onEndEdit.AddListener(OnNoteInputEndEdit);
        }
    }

    #endregion

    #region Note Creation

    /// <summary>
    /// Starts the process of creating a new sticky note.
    /// </summary>
    public void StartNoteCreation()
    {
        if (isCreatingNote) return;
        
        isCreatingNote = true;
        
        if (noteCreationPanel != null)
            noteCreationPanel.SetActive(true);
        
        if (newNoteInput != null)
        {
            newNoteInput.text = "";
            newNoteInput.ActivateInputField();
        }
        
        // Find a good position for the new note
        nextNotePosition = FindGoodNotePosition();
    }

    /// <summary>
    /// Saves the new sticky note to Firebase.
    /// </summary>
    public void SaveNewNote()
    {
        if (!isCreatingNote || newNoteInput == null) return;
        
        string noteText = newNoteInput.text.Trim();
        if (string.IsNullOrEmpty(noteText))
        {
            CancelNoteCreation();
            return;
        }
        
        // Create the note through Firebase
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.CreateStickyNote(noteText, nextNotePosition.x, nextNotePosition.y);
        }
        
        CancelNoteCreation();
    }

    /// <summary>
    /// Cancels the note creation process.
    /// </summary>
    public void CancelNoteCreation()
    {
        isCreatingNote = false;
        
        if (noteCreationPanel != null)
            noteCreationPanel.SetActive(false);
        
        if (newNoteInput != null)
            newNoteInput.text = "";
    }

    /// <summary>
    /// Handles when the note input field editing ends.
    /// </summary>
    /// <param name="noteText">The note text</param>
    private void OnNoteInputEndEdit(string noteText)
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            SaveNewNote();
        }
    }

    /// <summary>
    /// Finds a good position for a new note that doesn't overlap existing ones.
    /// </summary>
    /// <returns>A position vector for the new note</returns>
    private Vector2 FindGoodNotePosition()
    {
        int maxAttempts = 20;
        int attempts = 0;
        
        while (attempts < maxAttempts)
        {
            // Try random positions within the corkboard
            Vector2 candidatePosition = new Vector2(
                Random.Range(-corkboardSize.x / 2 + noteSize.x / 2, corkboardSize.x / 2 - noteSize.x / 2),
                Random.Range(-corkboardSize.y / 2 + noteSize.y / 2, corkboardSize.y / 2 - noteSize.y / 2)
            );
            
            // Check if this position overlaps with existing notes
            bool overlaps = false;
            foreach (var noteObj in stickyNoteObjects.Values)
            {
                if (noteObj != null)
                {
                    Vector2 existingPos = noteObj.GetComponent<RectTransform>().anchoredPosition;
                    float distance = Vector2.Distance(candidatePosition, existingPos);
                    
                    if (distance < (noteSize.x + noteSize.y) / 2) // Simple overlap check
                    {
                        overlaps = true;
                        break;
                    }
                }
            }
            
            if (!overlaps)
                return candidatePosition;
            
            attempts++;
        }
        
        // If we can't find a good position, just use a grid-based one
        int noteCount = stickyNoteObjects.Count;
        int gridX = noteCount % 4;
        int gridY = noteCount / 4;
        
        return new Vector2(
            (gridX - 1.5f) * noteSize.x * 1.2f,
            (1.5f - gridY) * noteSize.y * 1.2f
        );
    }

    #endregion

    #region Note Display and Management

    /// <summary>
    /// Called when a new sticky note is received from Firebase.
    /// </summary>
    /// <param name="stickyNote">The received sticky note data</param>
    private void OnNewStickyNote(StickyNote stickyNote)
    {
        if (stickyNote == null || string.IsNullOrEmpty(stickyNote.id)) return;
        
        // Don't duplicate notes we already have
        if (stickyNoteObjects.ContainsKey(stickyNote.id)) return;
        
        CreateStickyNoteObject(stickyNote);
    }

    /// <summary>
    /// Called when a sticky note is removed from Firebase.
    /// </summary>
    /// <param name="stickyNote">The removed sticky note data</param>
    private void OnStickyNoteRemoved(StickyNote stickyNote)
    {
        if (stickyNote == null || string.IsNullOrEmpty(stickyNote.id)) return;
        
        RemoveStickyNoteObject(stickyNote.id);
    }

    /// <summary>
    /// Creates a visual sticky note object in the UI.
    /// </summary>
    /// <param name="stickyNote">The sticky note data</param>
    private void CreateStickyNoteObject(StickyNote stickyNote)
    {
        if (stickyNoteTemplate == null || corkboardContainer == null) return;
        
        // Create new note object from template
        GameObject newNoteObj = Instantiate(stickyNoteTemplate, corkboardContainer);
        newNoteObj.SetActive(true);
        
        // Set up the note's visual components
        RectTransform rectTransform = newNoteObj.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = new Vector2(stickyNote.positionX, stickyNote.positionY);
            rectTransform.sizeDelta = noteSize;
        }
        
        // Set note text
        Text noteText = newNoteObj.GetComponentInChildren<Text>();
        if (noteText != null)
        {
            noteText.text = stickyNote.text;
        }
        
        // Set note color based on author
        Image noteBackground = newNoteObj.GetComponent<Image>();
        if (noteBackground != null)
        {
            // Determine if this note is from us or our partner
            string currentUserId = ""; // You'd get this from FirebaseManager
            bool isMyNote = stickyNote.author == currentUserId;
            noteBackground.color = isMyNote ? myNoteColor : partnerNoteColor;
        }
        
        // Set up note interaction (dragging, deletion)
        SetupNoteInteraction(newNoteObj, stickyNote);
        
        // Add to our tracking dictionary
        stickyNoteObjects[stickyNote.id] = newNoteObj;
        
        Debug.Log($"Created sticky note: {stickyNote.text}");
    }

    /// <summary>
    /// Removes a sticky note object from the UI.
    /// </summary>
    /// <param name="noteId">The ID of the note to remove</param>
    private void RemoveStickyNoteObject(string noteId)
    {
        if (stickyNoteObjects.ContainsKey(noteId))
        {
            GameObject noteObj = stickyNoteObjects[noteId];
            if (noteObj != null)
                Destroy(noteObj);
            
            stickyNoteObjects.Remove(noteId);
            Debug.Log($"Removed sticky note: {noteId}");
        }
    }

    /// <summary>
    /// Sets up interaction capabilities for a sticky note (dragging, deletion).
    /// </summary>
    /// <param name="noteObj">The note GameObject</param>
    /// <param name="stickyNote">The note data</param>
    private void SetupNoteInteraction(GameObject noteObj, StickyNote stickyNote)
    {
        // Add a component for handling note interactions
        StickyNoteInteraction interaction = noteObj.GetComponent<StickyNoteInteraction>();
        if (interaction == null)
            interaction = noteObj.AddComponent<StickyNoteInteraction>();
        
        interaction.Initialize(stickyNote, this);
    }

    #endregion

    #region Public API

    /// <summary>
    /// Removes a sticky note by ID (called by note interaction component).
    /// </summary>
    /// <param name="noteId">The ID of the note to remove</param>
    public void RemoveNote(string noteId)
    {
        if (!allowNoteDeletion) return;
        
        // Remove from Firebase (this will trigger the removal event)
        if (FirebaseManager.Instance != null)
        {
            // You'd implement a RemoveStickyNote method in FirebaseManager
            // FirebaseManager.Instance.RemoveStickyNote(noteId);
        }
    }

    /// <summary>
    /// Updates a sticky note's position (called when user drags a note).
    /// </summary>
    /// <param name="noteId">The ID of the note</param>
    /// <param name="newPosition">The new position</param>
    public void UpdateNotePosition(string noteId, Vector2 newPosition)
    {
        if (!allowNoteRepositioning) return;
        
        // Update position in Firebase
        if (FirebaseManager.Instance != null)
        {
            // You'd implement an UpdateStickyNotePosition method in FirebaseManager
            // FirebaseManager.Instance.UpdateStickyNotePosition(noteId, newPosition);
        }
    }

    /// <summary>
    /// Gets the count of sticky notes on the corkboard.
    /// </summary>
    /// <returns>Number of notes</returns>
    public int GetNoteCount()
    {
        return stickyNoteObjects.Count;
    }

    /// <summary>
    /// Clears all sticky notes from the corkboard.
    /// </summary>
    public void ClearAllNotes()
    {
        foreach (var noteObj in stickyNoteObjects.Values)
        {
            if (noteObj != null)
                Destroy(noteObj);
        }
        stickyNoteObjects.Clear();
    }

    #endregion

    #region Cleanup

    void OnDestroy()
    {
        // Unsubscribe from Firebase events
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.OnNewStickyNote -= OnNewStickyNote;
            FirebaseManager.Instance.OnStickyNoteRemoved -= OnStickyNoteRemoved;
        }
    }

    #endregion
}
