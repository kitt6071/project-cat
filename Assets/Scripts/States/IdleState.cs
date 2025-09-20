// IdleState.cs
// The default state for the cat when no specific activity is happening.
// The cat will perform ambient behaviors and check for transition conditions.

using UnityEngine;

public class IdleState : IState
{
    private CatController catController;
    private float idleTimer;
    private float nextRandomAction;

    public void OnEnter(CatController cat)
    {
        this.catController = cat;
        idleTimer = 0f;
        nextRandomAction = Random.Range(3f, 8f); // Random idle animation timing
        
        Debug.Log("Cat is now Idle. *stares into space thoughtfully*");
        
        // Trigger idle animation
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetBool("IsIdle", true);
            catController.catAnimator.SetBool("IsPlaying", false);
            catController.catAnimator.SetBool("IsSad", false);
        }
    }

    public void UpdateState()
    {
        idleTimer += Time.deltaTime;
        
        // Check for state transitions based on cat's needs
        CheckForStateTransitions();
        
        // Perform random idle behaviors
        if (idleTimer >= nextRandomAction)
        {
            PerformRandomIdleBehavior();
            nextRandomAction = idleTimer + Random.Range(5f, 12f);
        }
    }

    public void OnExit()
    {
        Debug.Log("Cat is no longer Idle.");
        
        // Clean up idle-specific animations
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetBool("IsIdle", false);
        }
    }

    /// <summary>
    /// Checks various conditions to determine if the cat should transition to another state.
    /// This implements the core logic for state transitions based on the cat's needs.
    /// </summary>
    private void CheckForStateTransitions()
    {
        // Priority 1: Check if cat should be sad (low happiness or overweight)
        if (catController.ShouldBeSad())
        {
            catController.ChangeState(catController.sadState);
            return;
        }

        // Priority 2: Check for sleep state (could be time-based or happiness-based)
        // For now, we'll use a simple happiness threshold for sleepiness
        if (catController.happiness < 50f && Random.Range(0f, 1f) < 0.001f) // Small chance each frame
        {
            catController.ChangeState(catController.sleepingState);
            return;
        }

        // Note: Eating and Playing states are typically triggered by player interaction,
        // not by idle state transitions. They would be triggered by CatController.FeedCat()
        // or CatController.PlayWithCat() methods.
    }

    /// <summary>
    /// Performs random ambient behaviors to make the cat feel alive during idle time.
    /// These are purely cosmetic and help with the "cozy" feeling.
    /// </summary>
    private void PerformRandomIdleBehavior()
    {
        int behavior = Random.Range(0, 4);
        
        switch (behavior)
        {
            case 0:
                // Tail twitch
                if (catController.catAnimator != null)
                    catController.catAnimator.SetTrigger("TailTwitch");
                Debug.Log("Cat twitches its tail thoughtfully.");
                break;
                
            case 1:
                // Look around
                if (catController.catAnimator != null)
                    catController.catAnimator.SetTrigger("LookAround");
                Debug.Log("Cat looks around the room curiously.");
                break;
                
            case 2:
                // Groom
                if (catController.catAnimator != null)
                    catController.catAnimator.SetTrigger("Groom");
                Debug.Log("Cat grooms itself gracefully.");
                break;
                
            case 3:
                // Stretch
                if (catController.catAnimator != null)
                    catController.catAnimator.SetTrigger("Stretch");
                Debug.Log("Cat stretches luxuriously.");
                break;
        }
    }
}
