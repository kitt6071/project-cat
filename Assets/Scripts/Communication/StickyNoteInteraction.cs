// StickyNoteInteraction.cs
// Handles user interactions with individual sticky notes (dragging, deletion, etc.).
// This component is dynamically added to sticky note GameObjects.

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class StickyNoteInteraction : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [Header("Interaction Settings")]
    public bool isDraggable = true;
    public bool isDeletable = true;
    public float deleteHoldTime = 2f; // How long to hold for deletion
    
    [Header("Visual Feedback")]
    public float dragAlpha = 0.7f;
    public Color deleteWarningColor = Color.red;
    
    private StickyNote noteData;
    private CorkboardSystem corkboardSystem;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Image backgroundImage;
    private Vector2 originalPosition;
    private Color originalColor;
    private float holdStartTime;
    private bool isHolding = false;
    private bool isDragging = false;

    #region Initialization

    /// <summary>
    /// Initializes the sticky note interaction with data and references.
    /// </summary>
    /// <param name="data">The sticky note data</param>
    /// <param name="corkboard">Reference to the corkboard system</param>
    public void Initialize(StickyNote data, CorkboardSystem corkboard)
    {
        noteData = data;
        corkboardSystem = corkboard;
        
        SetupComponents();
        SetupVisualFeedback();
    }

    /// <summary>
    /// Sets up required components.
    /// </summary>
    private void SetupComponents()
    {
        rectTransform = GetComponent<RectTransform>();
        
        // Add CanvasGroup for alpha control if not present
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        
        // Get background image for color changes
        backgroundImage = GetComponent<Image>();
        if (backgroundImage != null)
            originalColor = backgroundImage.color;
    }

    /// <summary>
    /// Sets up visual feedback systems.
    /// </summary>
    private void SetupVisualFeedback()
    {
        // Store original position
        if (rectTransform != null)
            originalPosition = rectTransform.anchoredPosition;
    }

    #endregion

    #region Drag Handling

    /// <summary>
    /// Called when dragging begins.
    /// </summary>
    /// <param name="eventData">Pointer event data</param>
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!isDraggable) return;
        
        isDragging = true;
        
        // Visual feedback for dragging
        if (canvasGroup != null)
            canvasGroup.alpha = dragAlpha;
        
        // Bring to front by setting as last sibling
        transform.SetAsLastSibling();
        
        Debug.Log($"Started dragging note: {noteData.text}");
    }

    /// <summary>
    /// Called during dragging.
    /// </summary>
    /// <param name="eventData">Pointer event data</param>
    public void OnDrag(PointerEventData eventData)
    {
        if (!isDraggable || !isDragging) return;
        
        // Move the note with the pointer
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition += eventData.delta;
        }
    }

    /// <summary>
    /// Called when dragging ends.
    /// </summary>
    /// <param name="eventData">Pointer event data</param>
    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDraggable) return;
        
        isDragging = false;
        
        // Restore visual feedback
        if (canvasGroup != null)
            canvasGroup.alpha = 1f;
        
        // Update position in Firebase if it changed significantly
        if (rectTransform != null && Vector2.Distance(originalPosition, rectTransform.anchoredPosition) > 5f)
        {
            Vector2 newPosition = rectTransform.anchoredPosition;
            originalPosition = newPosition;
            
            if (corkboardSystem != null)
            {
                corkboardSystem.UpdateNotePosition(noteData.id, newPosition);
            }
            
            Debug.Log($"Note moved to new position: {newPosition}");
        }
    }

    #endregion

    #region Click and Hold Handling

    /// <summary>
    /// Called when the note is clicked.
    /// </summary>
    /// <param name="eventData">Pointer event data</param>
    public void OnPointerClick(PointerEventData eventData)
    {
        // Handle different click types
        if (eventData.clickCount == 2)
        {
            OnDoubleClick();
        }
        else if (eventData.clickCount == 1)
        {
            OnSingleClick();
        }
    }

    /// <summary>
    /// Handles single click on the note.
    /// </summary>
    private void OnSingleClick()
    {
        // Could be used for selection, editing, etc.
        Debug.Log($"Clicked note: {noteData.text}");
    }

    /// <summary>
    /// Handles double click on the note.
    /// </summary>
    private void OnDoubleClick()
    {
        // Could open an edit dialog
        Debug.Log($"Double-clicked note: {noteData.text}");
    }

    #endregion

    #region Hold for Delete

    void Update()
    {
        HandleHoldForDelete();
    }

    /// <summary>
    /// Handles the hold-to-delete functionality.
    /// </summary>
    private void HandleHoldForDelete()
    {
        if (!isDeletable || isDragging) return;
        
        // Check if we're holding down on this note
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePos = Input.mousePosition;
            if (RectTransformUtility.RectangleContainsScreenPoint(rectTransform, mousePos))
            {
                StartHolding();
            }
        }
        
        if (Input.GetMouseButtonUp(0) && isHolding)
        {
            StopHolding();
        }
        
        // Update hold progress
        if (isHolding)
        {
            float holdProgress = (Time.time - holdStartTime) / deleteHoldTime;
            
            // Visual feedback for delete progress
            UpdateDeleteVisualFeedback(holdProgress);
            
            // Check if hold time is complete
            if (holdProgress >= 1f)
            {
                DeleteNote();
            }
        }
    }

    /// <summary>
    /// Starts the holding process.
    /// </summary>
    private void StartHolding()
    {
        isHolding = true;
        holdStartTime = Time.time;
        Debug.Log("Started holding note for deletion...");
    }

    /// <summary>
    /// Stops the holding process.
    /// </summary>
    private void StopHolding()
    {
        isHolding = false;
        
        // Restore original visual state
        if (backgroundImage != null)
            backgroundImage.color = originalColor;
        
        Debug.Log("Stopped holding note.");
    }

    /// <summary>
    /// Updates visual feedback during the delete hold process.
    /// </summary>
    /// <param name="progress">Delete progress (0-1)</param>
    private void UpdateDeleteVisualFeedback(float progress)
    {
        if (backgroundImage != null)
        {
            // Lerp between original color and delete warning color
            Color currentColor = Color.Lerp(originalColor, deleteWarningColor, progress);
            backgroundImage.color = currentColor;
        }
    }

    /// <summary>
    /// Deletes the note after successful hold.
    /// </summary>
    private void DeleteNote()
    {
        Debug.Log($"Deleting note: {noteData.text}");
        
        if (corkboardSystem != null)
        {
            corkboardSystem.RemoveNote(noteData.id);
        }
        
        StopHolding();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Sets whether this note can be dragged.
    /// </summary>
    /// <param name="draggable">Whether the note should be draggable</param>
    public void SetDraggable(bool draggable)
    {
        isDraggable = draggable;
    }

    /// <summary>
    /// Sets whether this note can be deleted.
    /// </summary>
    /// <param name="deletable">Whether the note should be deletable</param>
    public void SetDeletable(bool deletable)
    {
        isDeletable = deletable;
    }

    /// <summary>
    /// Gets the note data associated with this interaction.
    /// </summary>
    /// <returns>The sticky note data</returns>
    public StickyNote GetNoteData()
    {
        return noteData;
    }

    /// <summary>
    /// Updates the note's position programmatically.
    /// </summary>
    /// <param name="newPosition">The new position</param>
    public void SetPosition(Vector2 newPosition)
    {
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = newPosition;
            originalPosition = newPosition;
        }
    }

    #endregion

    #region Cleanup

    void OnDestroy()
    {
        // Clean up any ongoing operations
        StopHolding();
    }

    #endregion
}
