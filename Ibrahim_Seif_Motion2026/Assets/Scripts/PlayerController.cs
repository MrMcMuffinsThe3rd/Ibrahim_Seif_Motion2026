using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

public class PlayerController : MonoBehaviour
{
  public  Rigidbody2D playerRB;

    public float maxSpeed;

    public Transform visuals;

    public float acceleration;
    private float accelerationTime = 1;

    public float RaycastDistance;
    public LayerMask groundLayer;

    public float apexHeight;
    public float apexTime;

      float gravity;
      float initialJumpVelocity;

     bool wasJumpTriggered;

    public float terminalSpeed;
    public float CoyoteTime;

    float minSpeed = 0.3f;

    //Vector3 currentVelocity;

    public enum FacingDirection
    {
        left, right
    }

    // Start is called before the first frame update
    void Start()
    {
        //playerRB = GetComponent<Rigidbody2D>();

        acceleration = maxSpeed / accelerationTime;

        gravity = -2 * apexHeight / (apexTime * apexTime);

        initialJumpVelocity = 2 * apexHeight / apexTime;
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
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            wasJumpTriggered = true;
            //playerInput.y += apexHeight; //jump up 
        }

    }

    private void MovementUpdate(Vector2 playerInput)
    {

        Vector2 newVelocity = playerRB.linearVelocity;

        //Vector2 currentVelocity = playerRB.linearVelocity;

        Debug.Log(newVelocity);
        //Debug.Log(playerRB.linearVelocity);

        if (wasJumpTriggered == true && IsGrounded() == true)
        {
            //jump
            newVelocity.y = initialJumpVelocity; //do i neeed a deltatime here? --> no, because you're not changing it over time,
                                                 //you're instantly setting the value
            wasJumpTriggered = false;
        }
        if(IsGrounded() == false)
        {
            CoyoteTime += 0.1f; //acts as a timer since character became ungrounded 
            //apply the gravity that we calculate over time
            //fall
            newVelocity.y += gravity * Time.fixedDeltaTime; //go down (//negative means down, positive means up)

            if(newVelocity.y < -terminalSpeed)
            {
                newVelocity.y = -terminalSpeed;
            }

            if(CoyoteTime < 5 && CoyoteTime != 0 && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                //jump
                newVelocity.y = initialJumpVelocity;
                CoyoteTime = 0f;
                wasJumpTriggered = false;
            }
        }

        if (playerInput.x != 0)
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
          
        }
        else
        {
            //deccelerate
            newVelocity -= playerRB.linearVelocity * acceleration * Time.deltaTime;

            if(Mathf.Abs(newVelocity.x) < minSpeed)
            {
                newVelocity.x = 0f;
            }

        }
        playerRB.linearVelocity = newVelocity;
            


    }

    public bool IsWalking()
    {

        if (playerRB.linearVelocity == Vector2.zero)
        {
            //Debug.Log("character is still");
            return false;
        }
        else 
        {
            //Debug.Log("character is walking");
            return true; 
        }
        
    }
    public bool IsGrounded() //is the character on the ground?
                             //use raycasting2D -> cast a raycast from the character's feet and if it hits the ground then it's grounded 
                             //or use boxcast 
    {
        //Using: https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/physics2d/raycast

        //Using: https://kylewbanks.com/blog/unity-2d-checking-if-a-character-or-object-is-on-the-ground-using-raycasts
        //Using: https://docs.unity.com/en-us/engine/6000.6/manual/working-with-gameobjects/layers/create

        Debug.DrawRay(transform.position, Vector2.down, Color.green);
        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, RaycastDistance, groundLayer); //returns RaycastHit2D

        //Debug.Log(hit.collider.gameObject.name);

        if (hit.collider != null)
        {
            //Debug.Log("character IS grounded");
            CoyoteTime = 0f;
            return true;
        }

        //Debug.Log("character NOT grounded");
        return false;

    }

    public FacingDirection GetFacingDirection()
    {
        //the facing direction should be updated to maintain the direction that was last faced when the character was moving.

        if (playerRB.linearVelocity != Vector2.zero) //if the character is walking
        {
            //check which way they're walking in
            if (playerRB.linearVelocity.x > 0 || Keyboard.current.rightArrowKey.isPressed) //if theyre walking right
            {
                return FacingDirection.right;
            }
            else //if they're walking left
            {
                return FacingDirection.left;
            }
        }
        else //if they're not walking
        {
            //check last direction when moving
            if (Keyboard.current.rightArrowKey.wasReleasedThisFrame) //if they were walking right
            {
                return FacingDirection.right;
            }
            if (Keyboard.current.leftArrowKey.wasReleasedThisFrame) //if they were walking left
            {
                return FacingDirection.left;
            }
            else
            {
                return FacingDirection.right;
            }

        }
    }
}
