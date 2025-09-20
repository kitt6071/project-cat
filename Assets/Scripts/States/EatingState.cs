// EatingState.cs
// A short-duration state triggered when the cat is fed.
// This state provides immediate visual feedback for the feeding action.

using UnityEngine;

public class EatingState : IState
{
    private CatController catController;
    private float eatingTimer;
    private float eatingDuration = 3f; // How long the eating animation lasts

    public void OnEnter(CatController cat)
    {
        this.catController = cat;
        eatingTimer = 0f;
        
        Debug.Log("Cat is now Eating! *nom nom nom*");
        
        // Trigger eating animation
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetBool("IsEating", true);
            catController.catAnimator.SetBool("IsIdle", false);
        }
        
        // Play eating sound effects here
        // This is a great place for satisfying audio feedback
    }

    public void UpdateState()
    {
        eatingTimer += Time.deltaTime;
        
        // Eating is a short, simple state that automatically transitions back to idle
        if (eatingTimer >= eatingDuration)
        {
            FinishEating();
        }
    }

    public void OnExit()
    {
        Debug.Log("Cat finished eating and looks satisfied.");
        
        // Clean up eating animations
        if (catController.catAnimator != null)
        {
            catController.catAnimator.SetBool("IsEating", false);
        }
    }

    /// <summary>
    /// Completes the eating action and transitions back to idle state.
    /// </summary>
    private void FinishEating()
    {
        // After eating, the cat should feel content
        catController.ChangeState(catController.idleState);
    }
}
