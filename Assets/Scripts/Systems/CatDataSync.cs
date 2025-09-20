// CatDataSync.cs
// Handles synchronization between the local CatController and Firebase data.
// This ensures the cat's state stays consistent across both players' devices.

using UnityEngine;

public class CatDataSync : MonoBehaviour
{
    [Header("References")]
    public CatController catController;
    
    [Header("Sync Settings")]
    public bool enableAutoSync = true;
    public float syncInterval = 1f; // How often to sync data if needed
    
    private float lastSyncTime;
    private bool isReceivingUpdate = false; // Prevents feedback loops

    void Start()
    {
        // Get CatController reference if not assigned
        if (catController == null)
            catController = FindObjectOfType<CatController>();
        
        // Subscribe to Firebase events
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.OnCatHappinessChanged += OnRemoteHappinessChanged;
            FirebaseManager.Instance.OnCatWeightChanged += OnRemoteWeightChanged;
            FirebaseManager.Instance.OnCatFeedingStatusChanged += OnRemoteFeedingStatusChanged;
        }
        else
        {
            Debug.LogWarning("FirebaseManager not found. Cat data will not sync.");
        }
    }

    void Update()
    {
        if (enableAutoSync && Time.time - lastSyncTime >= syncInterval)
        {
            CheckForLocalChanges();
            lastSyncTime = Time.time;
        }
    }

    void OnDestroy()
    {
        // Unsubscribe from Firebase events
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.OnCatHappinessChanged -= OnRemoteHappinessChanged;
            FirebaseManager.Instance.OnCatWeightChanged -= OnRemoteWeightChanged;
            FirebaseManager.Instance.OnCatFeedingStatusChanged -= OnRemoteFeedingStatusChanged;
        }
    }

    #region Remote Data Handlers

    /// <summary>
    /// Called when the cat's happiness changes in Firebase (from partner's actions).
    /// </summary>
    private void OnRemoteHappinessChanged(float newHappiness)
    {
        if (catController == null) return;
        
        isReceivingUpdate = true;
        catController.happiness = newHappiness;
        isReceivingUpdate = false;
        
        Debug.Log($"Cat happiness synced from partner: {newHappiness}");
        
        // Check if state should change based on new happiness
        CheckStateTransitions();
    }

    /// <summary>
    /// Called when the cat's weight changes in Firebase.
    /// </summary>
    private void OnRemoteWeightChanged(float newWeight)
    {
        if (catController == null) return;
        
        isReceivingUpdate = true;
        catController.weight = newWeight;
        isReceivingUpdate = false;
        
        Debug.Log($"Cat weight synced from partner: {newWeight}");
        
        // Check if state should change based on new weight
        CheckStateTransitions();
    }

    /// <summary>
    /// Called when the cat's feeding status changes in Firebase.
    /// </summary>
    private void OnRemoteFeedingStatusChanged(bool hasBeenFed)
    {
        if (catController == null) return;
        
        isReceivingUpdate = true;
        catController.hasBeenFedToday = hasBeenFed;
        isReceivingUpdate = false;
        
        Debug.Log($"Cat feeding status synced: {(hasBeenFed ? "Fed" : "Not fed")} today");
    }

    #endregion

    #region Local Data Monitoring

    /// <summary>
    /// Monitors local cat data for changes that need to be synced to Firebase.
    /// This prevents the need to manually sync every change.
    /// </summary>
    private void CheckForLocalChanges()
    {
        // Only sync if we're not currently receiving an update from Firebase
        if (isReceivingUpdate || catController == null || FirebaseManager.Instance == null)
            return;
        
        // In a more advanced version, you'd track previous values
        // and only sync when they actually change
    }

    /// <summary>
    /// Checks if the cat should transition states based on current data.
    /// Called after receiving remote updates.
    /// </summary>
    private void CheckStateTransitions()
    {
        if (catController == null) return;
        
        // If cat should be sad and isn't already
        if (catController.ShouldBeSad() && !(catController.currentState is SadState))
        {
            catController.ChangeState(catController.sadState);
        }
        // If cat shouldn't be sad but is currently sad
        else if (!catController.ShouldBeSad() && catController.currentState is SadState)
        {
            catController.ChangeState(catController.idleState);
        }
    }

    #endregion

    #region Manual Sync Methods

    /// <summary>
    /// Manually forces a sync of all cat data to Firebase.
    /// Useful for critical moments like feeding or major state changes.
    /// </summary>
    public void ForceSyncToFirebase()
    {
        if (catController == null || FirebaseManager.Instance == null) return;
        
        FirebaseManager.Instance.UpdateCatHappiness(catController.happiness);
        FirebaseManager.Instance.UpdateCatWeight(catController.weight);
        FirebaseManager.Instance.UpdateCatFeedingStatus(catController.hasBeenFedToday);
        
        Debug.Log("Forced sync of all cat data to Firebase");
    }

    /// <summary>
    /// Syncs only the cat's happiness value.
    /// </summary>
    public void SyncHappiness()
    {
        if (catController != null && FirebaseManager.Instance != null && !isReceivingUpdate)
        {
            FirebaseManager.Instance.UpdateCatHappiness(catController.happiness);
        }
    }

    /// <summary>
    /// Syncs only the cat's weight value.
    /// </summary>
    public void SyncWeight()
    {
        if (catController != null && FirebaseManager.Instance != null && !isReceivingUpdate)
        {
            FirebaseManager.Instance.UpdateCatWeight(catController.weight);
        }
    }

    #endregion
}
