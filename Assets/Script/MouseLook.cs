using UnityEngine;

public class MouseLook : MonoBehaviour
{
    public float sensitivity = 200f;

    public static bool canLook = true;

    float xRotation = 0f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (!canLook)
            return;

        float mouseX =
            Input.GetAxis("Mouse X")
            * sensitivity
            * Time.deltaTime;

        float mouseY =
            Input.GetAxis("Mouse Y")
            * sensitivity
            * Time.deltaTime;

        xRotation -= mouseY;

        xRotation = Mathf.Clamp(
            xRotation,
            -90f,
            90f
        );

        transform.localRotation =
            Quaternion.Euler(
                xRotation,
                0f,
                0f
            );

        transform.parent.Rotate(
            Vector3.up * mouseX
        );
    }
}