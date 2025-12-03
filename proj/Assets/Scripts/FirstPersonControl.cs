using UnityEngine;

public class FirstPersonControl : MonoBehaviour
{
    public float speed = 500f;
    public float horizontalSensitivity = 600f;
    public float verticalSensitivity = 350f;
    public Transform playerCamera;

    private float xRotation = 0f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        // Mouse movement
        float mouseX = Input.GetAxis("Mouse X") * horizontalSensitivity * Time.deltaTime * 1.5f;
        float mouseY = Input.GetAxis("Mouse Y") * verticalSensitivity * Time.deltaTime;

        // Vertical look (camera only)
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);
        playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        // Force zero roll (Z-axis), even if something else tries to influence it
        Vector3 euler = playerCamera.localEulerAngles;
        playerCamera.localRotation = Quaternion.Euler(euler.x, 0f, 0f);

        // Horizontal look (player body)
        transform.Rotate(Vector3.up * mouseX);

        // WASD + Space/Shift Movement
        Vector3 direction = new Vector3();

        if (Input.GetKey(KeyCode.W)) direction += transform.forward;
        if (Input.GetKey(KeyCode.S)) direction -= transform.forward;
        if (Input.GetKey(KeyCode.A)) direction -= transform.right;
        if (Input.GetKey(KeyCode.D)) direction += transform.right;
        if (Input.GetKey(KeyCode.Space)) direction += Vector3.up;
        if (Input.GetKey(KeyCode.LeftShift)) direction -= Vector3.up;

        transform.position += direction.normalized * speed * Time.deltaTime * 5f;
    }

}
