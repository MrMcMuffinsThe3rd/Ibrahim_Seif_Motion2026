using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using UnityEngine.Events;

public class PlayerController : MonoBehaviour
{
  public  Rigidbody2D playerRB;

    public float maxSpeed;

    public Transform visuals;

    public float acceleration;

    public float decceleration;
    private float accelerationTime = 1;
    private float deccelerationTime = 1;

    public float RaycastGroundDistance;
    public float RaycastWallDistance;

    public LayerMask groundLayer;

    public float apexHeight;
    public float apexTime;

      public float gravity;
      float initialJumpVelocity;

     bool wasJumpTriggered;

    public float terminalSpeed;
    public float CoyoteTime;

    //this is storing the last facing direction that the character was facing
    private FacingDirection lastFacingDirection = FacingDirection.right;

    float minSpeed = 0.5f;

    private VisualState currentMoveState = VisualState.idle;


    public bool isDashing = false;
    public float dashSpeed;
    public float dashDuration;

    public float timeDashing;
    public float wallJumpGravity;
    bool isWallJumping = false;

    float inspectorTerminalSpeed;

    public UnityEvent<VisualState> onVisualStateChange; //we're passing our visualState which is the thing we want our animation to change to

    private VisualState currentVisualState = VisualState.idle;


    //Vector3 currentVelocity;

    public enum FacingDirection
    {
        left, right
    }

    //describes what the character is currently doing in terms of its motion
    public enum VisualState
    {
        idle, walk, jump
    }

    // Start is called before the first frame update
    void Start()
    {
        //playerRB = GetComponent<Rigidbody2D>();

        acceleration = maxSpeed / accelerationTime;

        decceleration = maxSpeed / deccelerationTime;

        gravity = -2 * apexHeight / (apexTime * apexTime);

        initialJumpVelocity = 2 * apexHeight / apexTime;

        //saves the player input in the inspector for terminalSpeed in a variable
        inspectorTerminalSpeed = terminalSpeed;
    }

    void FixedUpdate()
    {
        ////The input from the player needs to be determined and then passed in to the MovementUpdate which should
        ////manage the actual movement of the character.
        Vector2 playerInput = new Vector2();

        if (Keyboard.current.rightArrowKey.isPressed)
        {
            playerInput.x += 1f;
        }
        if (Keyboard.current.leftArrowKey.isPressed)
        {
            playerInput.x -= 1f;
        }

        MovementUpdate(playerInput);
    }

    // Update is called once per frame
    void Update()
    {
     
        //If the player provides input for a jump, give them the initial jump velocity
        //this one is not in FixedUpdate because wasPressedThisFrame will not be in synch with FixedUpdate because 
        //FixedUpdate runs consistent frames
        if (Keyboard.current.spaceKey.wasPressedThisFrame && CoyoteTime < 3)
        {
            wasJumpTriggered = true;
            //playerInput.y += apexHeight; //jump up 
        }
        if(Keyboard.current.zKey.wasPressedThisFrame)
        {
            isDashing = true;
            //dashTriggered = true; ////prof solution
        }

        StateUpdate();

        Debug.Log(inspectorTerminalSpeed);
    }

    private void StateUpdate()
    {
        bool isWalking = IsWalking();
        bool isGrounded = IsGrounded();

        switch (currentVisualState)
        {
            case VisualState.idle:
                //Do stuff because the character is idle

                if (isWalking) //
                {
                    currentVisualState = VisualState.walk;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                if (!isGrounded)
                {
                    currentVisualState = VisualState.jump;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                break;
            case VisualState.walk:
                if (!isWalking) //
                {
                    currentVisualState = VisualState.idle;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                if (!isGrounded)
                {
                    currentVisualState = VisualState.jump;
                    onVisualStateChange.Invoke(currentVisualState);
                }
                break;
            case VisualState.jump:

                if (isGrounded)
                {
                    if (isWalking) //
                    {
                        currentVisualState = VisualState.walk;
                        onVisualStateChange.Invoke(currentVisualState);
                    }
                    else
                    {
                        currentVisualState = VisualState.idle;
                        onVisualStateChange.Invoke(currentVisualState);
                    }
                }

                break;
        }
    }

    private void MovementUpdate(Vector2 playerInput)
    {
        Vector2 newVelocity = playerRB.linearVelocity;
        terminalSpeed = inspectorTerminalSpeed;

        //JUMPING

        if (wasJumpTriggered == true && CoyoteTime < 3)
        {
     
            //jump
            newVelocity.y = initialJumpVelocity; //do i neeed a deltatime here? --> no, because you're not changing it over time,
                                                     //you're instantly setting the value

            wasJumpTriggered = false;

        }
        if (IsGrounded() == false)
        {
            CoyoteTime += 0.1f; //acts as a timer since character became ungrounded 
            //apply the gravity that we calculate over time
            //fall
            newVelocity.y += gravity * Time.fixedDeltaTime; //go down (//negative means down, positive means up)

            if (newVelocity.y < -terminalSpeed)
            {
                newVelocity.y = -terminalSpeed;
            }

        }

        //for dashing, you want to turn off your motion movement while the dash is happening 

        if (isDashing == false) //if we're not currently dashing
        {
            newVelocity = WalkUpdate(playerInput, newVelocity);

        }
        else if (isDashing == true) //if dash is triggered and if previous dash is done executing 
        {
            //run the dash logic for this otherwise

            //a dash is like a jump in terms of the "force" being added instantly (so no Time.deltatime)
            if (lastFacingDirection == FacingDirection.right)
            {
                newVelocity.x = dashSpeed;
                newVelocity.y = 0f;
                StartCoroutine(DashTime());
            }
            if (lastFacingDirection == FacingDirection.left)
            {
                newVelocity.x = -dashSpeed;
                newVelocity.y = 0f;
                StartCoroutine(DashTime());
            }


            //prof solution:
            //if (dashTriggered == true)
            //{
            //    if (lastFacingDirection == FacingDirection.left)
            //    {
            //        newVelocity.x = -dashSpeed;
            //    }
            //    else
            //    {
            //        newVelocity.x = dashSpeed;
            //    }
            //    dashTriggered = false;
            //}

        }

        //prof solution continued
        //timeDashing += Time.deltaTime; //bec no coroutine
        //    if (timeDashing > dashDuration)
        //    {
        //        timeDashing = 0f;
        //    }
  

        playerRB.linearVelocity = newVelocity;
            

    }
    //using: https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/coroutine
    IEnumerator DashTime()
    {
        yield return new WaitForSeconds(dashDuration);
        isDashing = false;
    }

    private Vector2 WalkUpdate(Vector2 playerInput, Vector2 newVelocity)
    {
        //Vector2 currentVelocity = playerRB.linearVelocity;

        //Debug.Log(newVelocity);
        //Debug.Log(playerRB.linearVelocity);


        //MOVEMENT

        if (playerInput.x != 0 && isDashing == false)
        {
            //accelerate
            newVelocity += playerInput * acceleration * Time.deltaTime;

            if (newVelocity.x > maxSpeed)
            {
                newVelocity.x = maxSpeed; //only works in the right direction
            }
            if (newVelocity.x < -maxSpeed)
            {
                newVelocity.x = -maxSpeed; //only works in the left direction
            }

            if (isDashing == true)
            {
                if (newVelocity.x > maxSpeed)
                {
                    newVelocity.x = dashSpeed; //only works in the right direction
                }
                if (newVelocity.x < -maxSpeed)
                {
                    newVelocity.x = -dashSpeed; //only works in the left direction
                }
            }

            //QUICK TURN IMPLEMENTATION
            //checks if velocity is greater than zero (aka character is walking is true)
            //then checks if the player has pressed the input for either direction then flips the walking directions accordingly
            if (newVelocity.x > 0 && Keyboard.current.leftArrowKey.isPressed) //was going right and player presses input to walk left
            {
                //switch the velocity direction
                newVelocity.x = newVelocity.x * -1;
            }
            if (newVelocity.x < 0 && Keyboard.current.rightArrowKey.isPressed) //was walking left and player presses input to walk right
            {
                //switch the velocity direction
                newVelocity.x = newVelocity.x * -1;
            }


            //check the absolute value of newVelocity then do: newVelocity.x = maxSpeed * Mathf.Sign(currentVelocity.x);
            //if(Mathf.Abs(newVelocity.x) > maxSpeed)
            //{
            //  newVelocity.x = maxSpeed * Mathf.Sign(currentVelocity.x);
            //}
            //Mathf.clamp(-maxSpeed, maxSpeed);

        }
        else
        {
            //deccelerate
            newVelocity.x -= playerRB.linearVelocity.x * acceleration * Time.deltaTime;

            if (Mathf.Abs(newVelocity.x) < minSpeed)
            {
                newVelocity.x = 0f;
            }

            //this by itself is not enough to work with facingDirection (character will turn to face directions in quick succession)
            //newVelocity -= Mathf.Sign(newVelocity.x) * decceleration * Time.deltaTime;

            //this will fix the issue from the line before
            //float changeInXVelocity = Mathf.Sign(newVelocity.x) * decceleration * Time.deltaTime;

            //if the change would make the velocity switch directions, then stop

            //if(changeInXVelocity > newVelocity.x)
            //{
            //    newVelocity.x = 0f;
            //}
            //deccelerate as normal
            //else
            //{
            //    newVelocity.x -= changeInXVelocity;
            //}

        }

        return newVelocity;

    }

    public bool IsWalking()
    {

        if (playerRB.linearVelocity.x == 0)
        {
            //Debug.Log("character is still");
            return false;
        }
        else 
        {
            //Debug.Log("character is walking");
            return true; 
        }

        //or we can do:
        //return playerRB.linearVelocity.x != 0;

    }
    public bool IsGrounded() //is the character on the ground?
                             //use raycasting2D -> cast a raycast from the character's feet and if it hits the ground then it's grounded 
                             //or use boxcast 
    {

        //Using: https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/physics2d/raycast

        //Using: https://kylewbanks.com/blog/unity-2d-checking-if-a-character-or-object-is-on-the-ground-using-raycasts
        //Using: https://docs.unity.com/en-us/engine/6000.6/manual/working-with-gameobjects/layers/create

        Debug.DrawRay(transform.position, Vector2.down, Color.green);
        RaycastHit2D groundHit = Physics2D.Raycast(transform.position, Vector2.down, RaycastGroundDistance, groundLayer); //returns RaycastHit2D

        //Debug.Log(hit.collider.gameObject.name);

        if (groundHit.collider != null)
        {
            //Debug.Log("character IS grounded");
            CoyoteTime = 0f;
            //resetting the fall speed after the character lands
            return true;
        }

        //WALL JUMPING IMPLEMENTATION
        RaycastHit2D RightWallHit = Physics2D.Raycast(transform.position, Vector2.right, RaycastWallDistance, groundLayer); //detects walls on the right
        RaycastHit2D LeftWallHit = Physics2D.Raycast(transform.position, Vector2.left, RaycastWallDistance, groundLayer); //detects walls on the left

        //For raycast debugging
        Debug.DrawRay(transform.position, Vector2.right, Color.red);
        Debug.DrawRay(transform.position, Vector2.left, Color.blue);

        //if raycast detects a wall (left/right) and the character is ungrounded
        if ((RightWallHit.collider != null || LeftWallHit.collider != null)) 
        {
            isWallJumping = true;
            WallJump();

            return false;
        }

        //Debug.Log("character NOT grounded");
        return false;

        //or we can do:
        //bool isGrounded = Physics2D.Raycast(transform.position, Vector2.down, groundCheckDistance);
        //Debug.DrawLine(transform.position, transform.position + Vector3.down * groundCheckDistance, Color.red);

        //Debug.Log(isGrounded);
        //return true;

    }

    //IEnumerator isGroundedTime()
    //{
    //    yield return WaitForSeconds(fallTimer);
    //}

    public void WallJump()
    {
        //gravity = wallJumpGravity;

        Debug.Log(isWallJumping);

        terminalSpeed = wallJumpGravity;

        CoyoteTime = 0;

        //we have to alter the jump code bec rn the chaarcter can only "trigger" jump when grounded
        //and can trigger it again within cayote time 
        //we need a wallJump bool to detect if we're wall jumping


        //if (wasJumpTriggered == true && (Keyboard.current.leftArrowKey.isPressed || Keyboard.current.rightArrowKey.isPressed))
        //{
        //    wasJumpTriggered = false;
        //}
    }

    public FacingDirection GetFacingDirection()
    {

        if (playerRB.linearVelocityX > 0)
        {
            lastFacingDirection = FacingDirection.right;
        }
        else if (playerRB.linearVelocityX < 0)
        {
            lastFacingDirection = FacingDirection.left;
        }

        //we want to return the last direction we were facing
        return lastFacingDirection;

        //the facing direction should be updated to maintain the direction that was last faced when the character was moving.

        //if (playerRB.linearVelocity != Vector2.zero) //if the character is walking
        //{
        //    //check which way they're walking in
        //    if (playerRB.linearVelocity.x > 0 || Keyboard.current.rightArrowKey.isPressed) //if theyre walking right
        //    {
        //        return FacingDirection.right;
        //    }
        //    else //if they're walking left
        //    {
        //        return FacingDirection.left;
        //    }
        //}
        //else //if they're not walking
        //{
        //    //check last direction when moving
        //    if (Keyboard.current.rightArrowKey.wasReleasedThisFrame) //if they were walking right
        //    {
        //        return FacingDirection.right;
        //    }
        //    if (Keyboard.current.leftArrowKey.wasReleasedThisFrame) //if they were walking left
        //    {
        //        return FacingDirection.left;
        //    }
        //    else
        //    {
        //        return FacingDirection.right;
        //    }

        //}

    }
}
