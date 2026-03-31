using UnityEngine;

// Clone this for each of the 10 interactions.
// Change: subIndex, the class name, and PlayEffect().
public class ButtonEffect1 : MonoBehaviour
{
    // Which sub-interaction this script responds to (0-based, matches Arduino sub-ID)
    private const int subIndex = 0;

    void OnEnable()
    {
        InteractionManager.Instance.OnButtonInteraction += HandleButton;
    }

    void OnDisable()
    {
        InteractionManager.Instance.OnButtonInteraction -= HandleButton;
    }

    void HandleButton(int id)
    {
        if (id != subIndex) return;
        PlayEffect();
    }

    void PlayEffect()
    {
        // Replace this with your actual Unity effect
        // e.g. launch a rigidbody, play a particle, trigger an animation
        Debug.Log("[ButtonEffect1] Playing effect: object flies up.");
    }
}