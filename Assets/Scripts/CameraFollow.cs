using UnityEngine;

public class CameraFollow : MonoBehaviour
{
  
    [SerializeField] private Transform playerTransform;
    [SerializeField] private Vector3 cameraOffset = new Vector3(0f, 5f, -10f);
    
   
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private bool followX = true;
    [SerializeField] private bool followY = true;
    [SerializeField, Min(0f)] private float mouseSensitivity = 3f;

    private float initialYaw;
    private float initialPitch;
    private float yaw;
    private float pitch;
    private Vector3 followPosition;
    private bool mouseLookStarted;

    public Quaternion FacingRotation => Quaternion.Euler(0f, yaw, 0f);

    private void Awake()
    {
        initialYaw = yaw = transform.eulerAngles.y;
        initialPitch = pitch = Mathf.DeltaAngle(0f, transform.eulerAngles.x);
        followPosition = transform.position - cameraOffset;
    }

    public bool UpdateMouseLook()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            UnlockCursor();
            return false;
        }

        if (!mouseLookStarted || Cursor.lockState != CursorLockMode.Locked)
        {
            if (!mouseLookStarted || Input.GetMouseButtonDown(0))
            {
                mouseLookStarted = true;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            return false;
        }

        yaw = Mathf.Repeat(yaw + Input.GetAxisRaw("Mouse X") * mouseSensitivity, 360f);
        pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * mouseSensitivity, -25f, 70f);
        return true;
    }

    public void EndMouseLook()
    {
        if (!mouseLookStarted)
            return;

        mouseLookStarted = false;
        UnlockCursor();
    }

    private void OnDisable()
    {
        EndMouseLook();
    }

    private static void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void LateUpdate()
    {
        if (playerTransform == null)
            return;

        Vector3 targetPosition = playerTransform.position;
        if (!followX)
            targetPosition.x = followPosition.x;
        if (!followY)
            targetPosition.y = followPosition.y;

        followPosition = Vector3.Lerp(followPosition, targetPosition, smoothSpeed * Time.deltaTime);
        Quaternion orbit = FacingRotation * Quaternion.Euler(pitch - initialPitch, 0f, 0f) *
                           Quaternion.Euler(0f, -initialYaw, 0f);
        transform.SetPositionAndRotation(followPosition + orbit * cameraOffset, Quaternion.Euler(pitch, yaw, 0f));
    }
}
