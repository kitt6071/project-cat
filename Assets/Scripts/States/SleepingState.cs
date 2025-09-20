// SleepingState.cs
// The state when the cat is sleeping or napping.
// This state makes the cat largely unresponsive and can be time-based or triggered by low energy.

using UnityEngine;

public class SleepingState : IState
{
    private CatController catController;
    private float sleepTimer;
    private float sleepDuration;
    private float happinessRestoreInterval = 10f; // How often sleep restores happiness
    private float lastRestoreTime;

    public void OnEnter(CatController cat)
    {
        this.catController = cat;
        sleepTimer = 0f;
        lastRestoreTime = 0f;
        sleepDuration = Random.Range(20f, 45f); // Random sleep duration
        
        Debug.Log("Cat is now Sleeping. *curls up peacefully* Zzz...");
        
        // Trigger sleeping animation
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetBool("IsSleeping", true);
            catController.catAnimator.SetBool("IsIdle", false);
            catController.catAnimator.SetBool("IsPlaying", false);
        }
        
        // Sleeping should be a peaceful, restorative state
    }

    public void UpdateState()
    {
        sleepTimer += Time.deltaTime;
        
        // Sleep gradually restores happiness
        if (sleepTimer - lastRestoreTime >= happinessRestoreInterval)
        {
            catController.IncreaseHappiness(5f);
            lastRestoreTime = sleepTimer;
            Debug.Log("Cat is having peaceful dreams... +5 happiness");
        }
        
        // Check if sleep should end naturally
        if (sleepTimer >= sleepDuration)
        {
            WakeUp();
        }
        
        // Cat can be woken up early if it becomes sad (nightmare scenario)
        if (catController.ShouldBeSad())
        {
            WakeUpEarly();
        }
    }

    public void OnExit()
    {
        Debug.Log("Cat wakes up feeling refreshed.");
        
        // Clean up sleeping animations
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetBool("IsSleeping", false);
        }
        
        // Give a final restoration bonus for a full sleep
        if (sleepTimer >= sleepDuration * 0.8f) // If cat slept most of the duration
        {
            catController.IncreaseHappiness(10f);
            Debug.Log("Cat had a full, restful sleep! +10 happiness bonus");
        }
    }

    /// <summary>
    /// Natural wake up after a full sleep cycle.
    /// </summary>
    private void WakeUp()
    {
        catController.ChangeState(catController.idleState);
    }

    /// <summary>
    /// Early wake up due to distress or external factors.
    /// </summary>
    private void WakeUpEarly()
    {
        Debug.Log("Cat's sleep was interrupted...");
        catController.ChangeState(catController.sadState);
    }

    /// <summary>
    /// Handles player attempts to interact with sleeping cat.
    /// Should be mostly unresponsive but with gentle feedback.
    /// </summary>
    public void HandlePlayerInteraction()
    {
        // Sleeping cat should be mostly unresponsive
        // But might have a small reaction to gentle petting
        if (Random.Range(0f, 1f) < 0.3f) // 30% chance to respond slightly
        {
            if (catController.catAnimator != null)
            {
                catController.catAnimator.SetTrigger("SleepyPurr");
            }
            Debug.Log("Cat purrs softly in its sleep...");
        }
        else
        {
            Debug.Log("Cat is deeply asleep and doesn't react...");
        }
    }
}
