// CatController.cs
// The main script that manages the cat's behavior through a Finite State Machine.
// This script should be attached to the cat's GameObject in Unity.

using UnityEngine;

public class CatController : MonoBehaviour
{
    [Header("State Machine")]
    // Reference to the currently active state
    public IState currentState;
    
    // State instances - these are created once and reused
    [System.NonSerialized] public IdleState idleState = new IdleState();
    [System.NonSerialized] public PlayingState playingState = new PlayingState();
    [System.NonSerialized] public SadState sadState = new SadState();
    [System.NonSerialized] public EatingState eatingState = new EatingState();
    [System.NonSerialized] public SleepingState sleepingState = new SleepingState();

    [Header("Cat Properties")]
    [Range(1f, 20f)]
    public float weight = 5.0f; // Cat's current weight
    
    [Range(0f, 100f)]
    public float happiness = 85f; // Cat's happiness level (0-100)
    
    public string catName = "Mittens"; // The cat's name
    
    [Header("Game Rules")]
    public bool hasBeenFedToday = false; // Critical for the daily feeding mechanic
    public float overweightThreshold = 8.0f; // Weight above this triggers overweight state
    public float sadnessThreshold = 30f; // Happiness below this triggers sad state

    [Header("Visual Components")]
    public Animator catAnimator; // Reference to the cat's Animator component
    public SpriteRenderer catRenderer; // Reference for visual changes

    void Start()
    {
        // Initialize with required components
        if (catAnimator == null)
            catAnimator = GetComponent<Animator>();
        if (catRenderer == null)
            catRenderer = GetComponent<SpriteRenderer>();
            
        // The cat always starts in the Idle state
        ChangeState(idleState);
    }

    void Update()
    {
        // Execute the current state's logic every frame
        if (currentState != null)
        {
            currentState.UpdateState();
        }
    }

    /// <summary>
    /// Handles the transition from one state to another.
    /// This is the only way states should be changed to ensure proper cleanup.
    /// </summary>
    /// <param name="newState">The state to transition to</param>
    public void ChangeState(IState newState)
    {
        // Don't change to the same state
        if (currentState == newState) return;
        
        // Call the exit method on the old state
        if (currentState != null)
        {
            currentState.OnExit();
        }

        // Set the new state and call its enter method
        currentState = newState;
        currentState.OnEnter(this);
        
        Debug.Log($"Cat state changed to: {newState.GetType().Name}");
    }

    /// <summary>
    /// Increases the cat's happiness by the specified amount.
    /// Automatically caps at 100 and updates Firebase if connected.
    /// </summary>
    /// <param name="amount">Amount to increase happiness</param>
    public void IncreaseHappiness(float amount)
    {
        happiness = Mathf.Clamp(happiness + amount, 0f, 100f);
        
        // Update Firebase if available
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.UpdateCatHappiness(happiness);
        }
    }

    /// <summary>
    /// Decreases the cat's happiness by the specified amount.
    /// Automatically prevents going below 0.
    /// </summary>
    /// <param name="amount">Amount to decrease happiness</param>
    public void DecreaseHappiness(float amount)
    {
        happiness = Mathf.Clamp(happiness - amount, 0f, 100f);
        
        // Update Firebase if available
        if (FirebaseManager.Instance != null)
        {
            FirebaseManager.Instance.UpdateCatHappiness(happiness);
        }
    }

    /// <summary>
    /// Checks if the cat is currently overweight based on the threshold.
    /// </summary>
    /// <returns>True if the cat's weight exceeds the overweight threshold</returns>
    public bool IsOverweight()
    {
        return weight > overweightThreshold;
    }

    /// <summary>
    /// Checks if the cat should be in a sad state based on happiness or weight.
    /// </summary>
    /// <returns>True if the cat should be sad</returns>
    public bool ShouldBeSad()
    {
        return happiness < sadnessThreshold || IsOverweight();
    }

    /// <summary>
    /// Feeds the cat. This is the core mechanic of the game.
    /// Can only be done once per day, and overfeeding has consequences.
    /// </summary>
    public void FeedCat()
    {
        if (hasBeenFedToday)
        {
            // Overfeeding consequences as per the design document
            weight += 0.5f; // Cat gains weight
            DecreaseHappiness(15f); // Cat becomes sad from overfeeding
            Debug.Log("Cat has already been fed today! Weight increased and happiness decreased.");
        }
        else
        {
            // Normal feeding
            hasBeenFedToday = true;
            IncreaseHappiness(20f);
            ChangeState(eatingState);
            Debug.Log("Cat has been fed successfully!");
            
            // Update Firebase
            if (FirebaseManager.Instance != null)
            {
                FirebaseManager.Instance.UpdateCatFeedingStatus(true);
                FirebaseManager.Instance.UpdateCatWeight(weight);
            }
        }
    }

    /// <summary>
    /// Plays with the cat using a toy. Increases happiness and triggers playing state.
    /// </summary>
    /// <param name="toyType">The type of toy being used</param>
    public void PlayWithCat(string toyType = "generic")
    {
        IncreaseHappiness(10f);
        ChangeState(playingState);
        Debug.Log($"Playing with cat using {toyType}!");
    }

    /// <summary>
    /// Pets the cat. A simple interaction that always increases happiness.
    /// </summary>
    public void PetCat()
    {
        IncreaseHappiness(5f);
        
        // Play a petting animation or particle effect here
        if (catAnimator != null)
        {
            catAnimator.SetTrigger("Pet");
        }
        
        Debug.Log("Cat has been petted!");
    }

    /// <summary>
    /// Resets the daily feeding status. This should be called by Firebase Cloud Functions.
    /// </summary>
    public void ResetDailyFeeding()
    {
        hasBeenFedToday = false;
        Debug.Log("Daily feeding status has been reset.");
    }
}
