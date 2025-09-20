// SadState.cs
// The state when the cat is unhappy due to low happiness, being overweight, or neglect.
// This state provides visual feedback to players that they need to take care of their cat.

using UnityEngine;

public class SadState : IState
{
    private CatController catController;
    private float sadTimer;
    private float mopingInterval = 4f; // How often the cat does sad behaviors
    private float lastMopingTime;

    public void OnEnter(CatController cat)
    {
        this.catController = cat;
        sadTimer = 0f;
        lastMopingTime = 0f;
        
        Debug.Log("Cat is now Sad. *looks dejected and lethargic*");
        
        // Trigger sad animation state
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetBool("IsSad", true);
            catController.catAnimator.SetBool("IsPlaying", false);
            catController.catAnimator.SetBool("IsIdle", false);
        }
        
        // Determine why the cat is sad for appropriate messaging
        if (catController.IsOverweight())
        {
            Debug.Log("Cat is sad because it's overweight. Consider using the kitty treadmill!");
        }
        else if (catController.happiness < catController.sadnessThreshold)
        {
            Debug.Log("Cat is sad due to low happiness. Try playing with it or petting it!");
        }
    }

    public void UpdateState()
    {
        sadTimer += Time.deltaTime;
        
        // Perform sad behaviors periodically
        if (sadTimer - lastMopingTime >= mopingInterval)
        {
            PerformSadBehavior();
            lastMopingTime = sadTimer;
        }
        
        // Check if the cat should exit the sad state
        CheckForRecovery();
    }

    public void OnExit()
    {
        Debug.Log("Cat is no longer sad and is feeling better!");
        
        // Clean up sad animations
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetBool("IsSad", false);
        }
    }

    /// <summary>
    /// Checks if the conditions that made the cat sad have been resolved.
    /// If so, transitions back to a more positive state.
    /// </summary>
    private void CheckForRecovery()
    {
        // Cat can recover if it's no longer overweight AND happiness is above the threshold
        if (!catController.IsOverweight() && catController.happiness >= catController.sadnessThreshold + 5f) // Small buffer to prevent oscillation
        {
            // Transition back to idle state
            catController.ChangeState(catController.idleState);
        }
    }

    /// <summary>
    /// Performs visual behaviors that communicate the cat's sad state to players.
    /// These behaviors should evoke empathy and motivate players to care for the cat.
    /// </summary>
    private void PerformSadBehavior()
    {
        int behavior = Random.Range(0, 3);
        
        switch (behavior)
        {
            case 0:
                // Slow head droop
                if (catController.catAnimator != null)
                    catController.catAnimator.SetTrigger("HeadDroop");
                Debug.Log("Cat droops its head sadly...");
                break;
                
            case 1:
                // Lethargic movement
                if (catController.catAnimator != null)
                    catController.catAnimator.SetTrigger("LethargicMove");
                Debug.Log("Cat moves around slowly and without energy...");
                break;
                
            case 2:
                // Sad meow
                if (catController.catAnimator != null)
                    catController.catAnimator.SetTrigger("SadMeow");
                Debug.Log("Cat lets out a pitiful meow...");
                break;
        }
    }

    /// <summary>
    /// Responds to player attempts to cheer up the cat.
    /// Even in sad state, positive interactions should have some effect,
    /// though perhaps reduced compared to normal state.
    /// </summary>
    public void RespondToPlayerCare()
    {
        // Reduced happiness gain when sad, but still some progress
        catController.IncreaseHappiness(2f);
        Debug.Log("Cat appreciates the care, but is still feeling down...");
        
        // Show a small positive reaction animation
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetTrigger("SmallPurr");
        }
    }
}
