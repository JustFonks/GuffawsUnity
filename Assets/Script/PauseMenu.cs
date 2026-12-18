using UnityEngine;

public class PauseMenu : MonoBehaviour
{
    public void Continue()
    {
        if (PauseManager.Instance != null) PauseManager.Instance.Resume();
    }
}