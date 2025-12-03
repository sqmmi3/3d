using UnityEngine;

public class OrbitCamera : MonoBehaviour
{
    public Transform target;  // usually the player
    public float distance = 5.0f;
    public float xSpeed = 600f;
    public float ySpeed = 350f;

    public float distanceMin = 2f;
    public float distanceMax = 15f;

    float x = 0.0f;
    float y = 0.0f;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;
    }

    void LateUpdate()
    {
        if (!target || !GetComponent<Camera>().enabled) return;

        x += Input.GetAxis("Mouse X") * xSpeed * Time.deltaTime;
        y -= Input.GetAxis("Mouse Y") * ySpeed * Time.deltaTime;

        distance -= Input.GetAxis("Mouse ScrollWheel") * 5;
        distance = Mathf.Clamp(distance, distanceMin, distanceMax);

        Quaternion rotation = Quaternion.Euler(y, x, 0);
        Vector3 negDistance = new Vector3(0.0f, 0.0f, -distance);
        Vector3 position = rotation * negDistance + target.position;

        transform.rotation = rotation;
        transform.position = position;
    }
}
