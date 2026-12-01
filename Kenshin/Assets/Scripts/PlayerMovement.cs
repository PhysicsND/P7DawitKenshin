using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour // Not just a movement script.
{
     public float Health, MaxHealth;
     [SerializeField]private HealthScript healthBar;



    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private Sword sword;
    [SerializeField] private Animator swordAnimator;
    [SerializeField] private string punchSheetTrigger = "PunchSheet";
    [SerializeField] private string swingTrigger = "Swing";
    

   [SerializeField] private Transform groundCheck;
    [SerializeField]private float groundDistance = 0.4f;
    [SerializeField]private LayerMask groundMask;

    private CharacterController controller;
    [SerializeField] private Transform cameraTransform;
    private CameraFollow cameraFollow;
    private Vector3 velocity;
    private bool isGrounded;
    private bool jumpRequested;
    public event System.Action PauseRequested;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
      healthBar.SetMaxHealth(MaxHealth);
      healthBar.SetHealth(Health); // sync the bar with the starting health
        controller = GetComponent<CharacterController>();

        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
        if (cameraTransform != null)
            cameraFollow = cameraTransform.GetComponent<CameraFollow>();
    }

    private void OnDisable()
    {
        if (cameraFollow != null)
            cameraFollow.EndMouseLook();
    }

    // Update is called once per frame
    void Update()
      {
        if (Input.GetKeyDown(KeyCode.Escape) && PauseRequested != null)
        {
            PauseRequested.Invoke();
            return;
        }

        bool useMouseLook = cameraFollow != null && cameraFollow.isActiveAndEnabled;
        bool canSwing = !useMouseLook || cameraFollow.UpdateMouseLook();
        if (useMouseLook)
            transform.rotation = cameraFollow.FacingRotation;

        GroundCheck();

        Movement(useMouseLook);
       
        if (Input.GetButtonDown("Jump"))
        {
            jumpRequested = true;
            Debug.Log("Jump requested");
        }

        JumpAndGravity();

        if (canSwing && Input.GetMouseButtonDown(0))
            SwingSword();
      }

    public void SwingSword()
    {
        if (isActiveAndEnabled && sword != null && sword.TrySwing())
            PlaySwingAnimation();
    }

    public void PlayPunchSheetAnimation()
    {
        PlaySwordAnimation(punchSheetTrigger);
    }

    public void PlaySwingAnimation()
    {
        PlaySwordAnimation(swingTrigger);
    }

    private void PlaySwordAnimation(string trigger)
    {
        if (swordAnimator == null || !swordAnimator.isActiveAndEnabled ||
            swordAnimator.runtimeAnimatorController == null || string.IsNullOrEmpty(trigger))
            return;

        foreach (AnimatorControllerParameter parameter in swordAnimator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger && parameter.name == trigger)
            {
                swordAnimator.SetTrigger(parameter.nameHash);
                return;
            }
        }
    }

    private void GroundCheck()
    {
     /* Checks if the groundcheck object is colliding with anything
      on ground layer */
      if (groundCheck != null)
      {
        // Also trust the CharacterController, so floors on the wrong layer still count as ground
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask) || controller.isGrounded;
      }
      else
      {
        // precaution if noah forgets
       isGrounded = controller.isGrounded;
      }
      // makes jumping less buggy
      if (isGrounded && velocity.y < 0)
      {
        velocity.y = -2f;
      }
    }
    private void Movement(bool useMouseLook)
    {
        // Raw = WASD
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");
        if (useMouseLook)
        {
            Vector3 moveDirection = transform.right * horizontal + transform.forward * vertical;
            controller.Move(Vector3.ClampMagnitude(moveDirection, 1f) * moveSpeed * Time.deltaTime);
            return;
        }

         Vector3 inputDirection = new Vector3(horizontal, 0f, vertical).normalized;

         if (inputDirection.magnitude >= 0.1f && cameraTransform != null)
         {
            //aligns to face camera direction
            Vector3 camForward = cameraTransform.forward;
            Vector3 camRight = cameraTransform.right;
            //aligns to face camera direction//prevents player from running upwards or downwards
            camForward.y = 0f;
            camRight.y = 0f;
            //prevents player from running upwards or downwards
            camForward.Normalize();
            camRight.Normalize();
           // Calculate the finalized direction vector
            Vector3 moveDirection = (camForward * vertical) + (camRight * horizontal);

            // Execute lateral movement
            controller.Move(moveDirection.normalized * moveSpeed * Time.deltaTime);
            //Rotates character into the direction  their walking
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);

         }
    }
    private void JumpAndGravity()
    {
         if (jumpRequested && isGrounded)
        {
        //Calculates velocity required to reach jump height
        velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        if (jumpRequested)
        {
            jumpRequested = false;
        }
        
          // Apply downward velocity over time (Gravity acceleration formula: change in v = a * t)
        velocity.y += gravity * Time.deltaTime;
         controller.Move(velocity * Time.deltaTime);
    }
    public void Respawn(Transform respawnPoint)
    {
        CharacterController characterController = GetComponent<CharacterController>();
        bool controllerWasEnabled = characterController.enabled;
        characterController.enabled = false;

        if (respawnPoint != null)
            transform.SetPositionAndRotation(respawnPoint.position, respawnPoint.rotation);

        velocity = Vector3.zero;
        isGrounded = false;
        jumpRequested = false;
        ChangeHealth(MaxHealth - Health);

        characterController.enabled = controllerWasEnabled;
        gameObject.SetActive(true);
    }

    // Adds healthChange to Health (use a negative number for damage)
    public void ChangeHealth(float healthChange)
    {
     Health += healthChange;
     Health = Mathf.Clamp(Health, 0, MaxHealth);

     healthBar.SetHealth(Health);
    }
}
