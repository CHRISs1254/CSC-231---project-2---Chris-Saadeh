using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float moveSpeed = 8f;
    public float jumpForce = 14f;
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;
    public bool canMove = true;         // false while dead, so the player can't move

    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.1f;
    public float jumpCutMultiplier = 0.5f;
    public float fallMultiplier = 1.6f;

    // DASH settings
    public float dashSpeed = 20f;       // how fast the dash goes
    public float dashDuration = 0.15f;  // how long the dash lasts (seconds)
    public float dashCooldown = 1.5f;   // wait time before you can dash again (keep it longer than dashDuration + dashSafeTime,
                                        // or the player can spam dash and never get hurt)
    public float dashSafeTime = 0.5f;   // extra immune time AFTER the dash ends, so you can escape the enemy

    // PlayerHealth asks this before taking damage.
    // True while dashing AND for a short time after, so dashing through an enemy is safe.
    public bool IsDashing => isDashing || dashSafeTimer > 0f;

    // True only during the dash itself (DashTrail uses it to draw the afterimages)
    public bool DashActive => isDashing;

    // The blue dash bar (DashBar) reads these two.
    // DashCharge: 0 = just dashed, 1 = full. DashReady: can we dash right now?
    public float DashCharge => 1f - Mathf.Clamp01(dashCooldownTimer / dashCooldown);
    public bool DashReady => canDash && dashCooldownTimer <= 0f;

    private Rigidbody2D rb;
    private float moveInput;
    private bool isGrounded;
    private bool wasGrounded;           // was the player on the ground last frame? (for the land sound)
    private bool facingRight = true;
    private float platformSpeed;        // sideways speed we get from the moving platform we stand on (0 on normal ground)

    private float coyoteCounter;
    private float jumpBufferCounter;
    private float normalGravity;

    // DASH state
    private bool isDashing;
    private bool canDash = true;        // false after an air dash, until you land
    private float dashTimer;            // counts down while dashing
    private float dashCooldownTimer;    // counts down after a dash
    private float dashDirection;        // 1 = right, -1 = left
    private float dashSafeTimer;        // counts down the immune time after a dash

    // ANIM state
    private Animator anim;              // plays the animation clips
    private string currentAnim;         // name of the clip playing right now
    private float lockedAnimTimer;      // while above 0, keep the hurt/attack animation playing

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();
        normalGravity = rb.gravityScale;

        // No friction, so the player slides down walls instead of sticking to them
        rb.sharedMaterial = new PhysicsMaterial2D { friction = 0f, bounciness = 0f };
    }

    void Update()
    {
        if (!canMove) return;           // dead = no input, no animation changes

        // DASH 0. Count down the after-dash immunity
        if (dashSafeTimer > 0f)
            dashSafeTimer -= Time.deltaTime;

        // 1. Read left/right keys
        moveInput = 0f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            moveInput = -1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            moveInput = 1f;

        // 2. Ground check
        wasGrounded = isGrounded;
        Collider2D ground = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        isGrounded = ground != null;

        // MOVING PLATFORM: remember its speed. In the air we keep the last one,
        // so jumping straight up lands back on the platform.
        if (isGrounded)
        {
            MovingPlatform platform = ground.GetComponent<MovingPlatform>();
            platformSpeed = platform != null ? platform.Velocity.x : 0f;
        }

        // SOUND: just touched the ground this frame = landing
        if (isGrounded && !wasGrounded && AudioManager.instance != null)
            AudioManager.instance.PlayLand();

        // 3. Coyote timer
        if (isGrounded)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= Time.deltaTime;

        // DASH A. Landing gives the dash back
        if (isGrounded)
            canDash = true;

        // DASH B. Cooldown counts down
        dashCooldownTimer -= Time.deltaTime;

        // DASH C. While dashing, count down and skip everything else
        if (isDashing)
        {
            dashTimer -= Time.deltaTime;
            if (dashTimer <= 0f)
                EndDash();
            PlayAnim("run");   // show run frames during the dash
            return;            // no jumping or turning around in the middle of a dash
        }

        // DASH D. Start a dash with Q or Left Shift
        bool dashPressed = Keyboard.current.qKey.wasPressedThisFrame
                        || Keyboard.current.leftShiftKey.wasPressedThisFrame;
        if (dashPressed && DashReady)
        {
            StartDash();
            return;
        }

        // 4. Jump buffer
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            jumpBufferCounter = jumpBufferTime;
        else
            jumpBufferCounter -= Time.deltaTime;

        // 5. Jump
        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;

            if (AudioManager.instance != null)
                AudioManager.instance.PlayJump();   // SOUND: jump
        }

        // 6. Variable jump height
        if (Keyboard.current.spaceKey.wasReleasedThisFrame && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
        }

        // 7. Face the direction we're moving
        if (moveInput > 0 && !facingRight) Flip();
        if (moveInput < 0 && facingRight) Flip();

        // 8. Pick the animation, but let a hurt/attack animation finish first
        if (lockedAnimTimer > 0f)
            lockedAnimTimer -= Time.deltaTime;
        else
            UpdateAnimation();
    }

    void FixedUpdate()
    {
        if (!canMove) return;           // dead = no movement

        // DASH E. During a dash: straight line, no gravity, ignore normal movement
        if (isDashing)
        {
            rb.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
            return;
        }

        rb.linearVelocity = new Vector2(moveInput * moveSpeed + platformSpeed, rb.linearVelocity.y);

        if (rb.linearVelocity.y < 0f)
            rb.gravityScale = normalGravity * fallMultiplier;
        else
            rb.gravityScale = normalGravity;
    }

    // DASH F. Begin the dash
    void StartDash()
    {
        isDashing = true;
        canDash = false;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;
        dashDirection = facingRight ? 1f : -1f;
        rb.gravityScale = 0f;
    }

    // DASH G. Finish the dash, then stay immune a little longer to get away from the enemy
    void EndDash()
    {
        isDashing = false;
        dashSafeTimer = dashSafeTime;
        rb.gravityScale = normalGravity;
        rb.linearVelocity = new Vector2(dashDirection * moveSpeed, 0f); // drop back to normal speed
    }

    // Cancel a dash instantly (used by PlayerHealth when the player dies)
    public void StopDash()
    {
        isDashing = false;
        dashSafeTimer = 0f;             // no leftover immunity after dying
        platformSpeed = 0f;             // don't slide after coming back
        rb.gravityScale = normalGravity;
    }

    // Show the hurt animation for a short time (called by PlayerHealth)
    public void PlayHurt(float time)
    {
        PlayLockedAnim("hurt", time);
    }

    // Play an animation from its first frame and keep it for 'time' seconds (hurt, attack)
    public void PlayLockedAnim(string animName, float time)
    {
        lockedAnimTimer = time;
        anim.Play(animName, 0, 0f);     // restart from frame 1, even if it was already playing
        currentAnim = animName;
    }

    void Flip()
    {
        facingRight = !facingRight;
        Vector3 scale = transform.localScale;
        scale.x *= -1;
        transform.localScale = scale;
    }

    // 9. Decide which clip fits what the player is doing
    void UpdateAnimation()
    {
        if (!isGrounded)
        {
            if (rb.linearVelocity.y > 0f)
                PlayAnim("jump");   // in the air, going up
            else
                PlayAnim("fall");   // in the air, coming down
        }
        else if (moveInput != 0f)
        {
            PlayAnim("run");        // on the ground, moving
        }
        else
        {
            PlayAnim("idle");       // on the ground, standing still
        }
    }

    // 10. Switch clips, but only if it's a different one
    public void PlayAnim(string animName)
    {
        if (currentAnim == animName) return; // already playing: don't restart it every frame
        anim.Play(animName);
        currentAnim = animName;
    }
}