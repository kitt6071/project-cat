// PlayingState.cs
// The state when the cat is actively playing with a toy or engaging in playful behavior.
// This state increases happiness over time and has a natural duration.

using UnityEngine;

public class PlayingState : IState
{
    private CatController catController;
    private float playTimer;
    private float playDuration;
    private float happinessBoostInterval = 2f; // How often to boost happiness while playing
    private float lastHappinessBoost;

    public void OnEnter(CatController cat)
    {
        this.catController = cat;
        playTimer = 0f;
        lastHappinessBoost = 0f;
        playDuration = Random.Range(8f, 15f); // Random play session length
        
        Debug.Log("Cat is now Playing! *pounces energetically*");
        
        // Trigger playing animation
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetBool("IsPlaying", true);
            catController.catAnimator.SetBool("IsIdle", false);
            catController.catAnimator.SetBool("IsSad", false);
        }
        
        // Play a happy sound effect or particle effect here
        // This is where you'd add "game juice" - screen shake, particles, etc.
    }

    public void UpdateState()
    {
        playTimer += Time.deltaTime;
        
        // Periodically boost happiness while playing
        if (playTimer - lastHappinessBoost >= happinessBoostInterval)
        {
            catController.IncreaseHappiness(3f); // Small but consistent happiness gain
            lastHappinessBoost = playTimer;
            Debug.Log("Cat is having fun! +3 happiness");
        }
        
        // Check if play session should end
        if (playTimer >= playDuration)
        {
            EndPlaySession();
        }
        
        // Emergency exit if cat becomes sad (though this should be rare during play)
        if (catController.ShouldBeSad())
        {
            catController.ChangeState(catController.sadState);
        }
    }

    public void OnExit()
    {
        Debug.Log("Cat finished playing and feels satisfied.");
        
        // Clean up playing animations
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetBool("IsPlaying", false);
        }
        
        // Give a final happiness boost for completing a play session
        catController.IncreaseHappiness(5f);
    }

    /// <summary>
    /// Ends the play session and transitions back to idle state.
    /// This creates a natural rhythm to the cat's activities.
    /// </summary>
    private void EndPlaySession()
    {
        catController.ChangeState(catController.idleState);
    }

    /// <summary>
    /// Extends the current play session. Can be called by player interactions
    /// like using additional toys while already playing.
    /// </summary>
    public void ExtendPlaySession(float additionalTime = 5f)
    {
        playDuration += additionalTime;
        Debug.Log($"Play session extended by {additionalTime} seconds!");
        
        // Extra happiness for continuous play
        catController.IncreaseHappiness(2f);
    }
}
