// IState.cs
// This is the blueprint for all behavior states that the cat can be in.
// Every state must implement these three core methods to work with the FSM.

public interface IState
{
    /// <summary>
    /// Called once when the state is first entered.
    /// Use this to set up animations, play sounds, or initialize state-specific data.
    /// </summary>
    /// <param name="cat">Reference to the CatController managing this state</param>
    void OnEnter(CatController cat);

    /// <summary>
    /// Called every frame while the state is active.
    /// Use this to handle ongoing state logic, check for transition conditions, 
    /// and update animations or behaviors.
    /// </summary>
    void UpdateState();

    /// <summary>
    /// Called once just before switching to a new state.
    /// Use this to clean up any state-specific resources, stop animations, or save data.
    /// </summary>
    void OnExit();
}
