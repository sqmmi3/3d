using UnityEngine;

public class CameraSwitcher : MonoBehaviour
{
    public Camera firstPersonCamera;
    public Camera thirdPersonCamera;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F))
        {
            bool isFirstActive = firstPersonCamera.enabled;
            firstPersonCamera.enabled = !isFirstActive;
            thirdPersonCamera.enabled = isFirstActive;
        }
    }
}
