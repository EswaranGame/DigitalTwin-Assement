
using UnityEngine;

public class RoofController : MonoBehaviour
{
    [Header("Roof Animator")]
    public Animator roofAnimator;

    // Public Method 1 - Open Roof
    public void OpenRoof()
    {
        roofAnimator.SetBool("Open", true);
        roofAnimator.SetBool("Close", false);
    }

    // Public Method 2 - Close Roof
    public void CloseRoof()
    {
        roofAnimator.SetBool("Close", true);
        roofAnimator.SetBool("Open", false);
    }
}
