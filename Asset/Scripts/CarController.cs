using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CarController : MonoBehaviour
{
      [Header("References")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private WheelCollider frontLeft;
    [SerializeField] private WheelCollider frontRight;
    [SerializeField] private WheelCollider rearLeft;
    [SerializeField] private WheelCollider rearRight;
    [SerializeField] private Transform flMesh;
    [SerializeField] private Transform frMesh;
    [SerializeField] private Transform rlMesh;
    [SerializeField] private Transform rrMesh;
    [SerializeField] private CameraController cam;
 
    [Header("Car Settings")]
    [SerializeField] private float motorTorque = 1500f;
    [SerializeField] private float brakeForce = 3000f;
    [SerializeField] private float steerAngle = 30f;
 
    [Header("Flight Settings")]
    [SerializeField] private float normalForwardSpeed = 60f;
    [SerializeField] private float maximumForwardSpeed = 80f;
    [SerializeField] private float boostAcceleration = 15f;
    [SerializeField] private float normalBackwardSpeed = 30f;
    [SerializeField] private float slowDownAcceleration = 25f;
    [SerializeField] private float liftForce = 35f;
 
    [Header("Turning Attributes")]
    [SerializeField] private float yawTurningSpeed = 50f;
    [SerializeField] private float pitchTurningSpeed = 45f;
    [SerializeField] private float rollTurningSpeed = 90f;
    [SerializeField] private float maximumRollAngle = 30f;
    [Range(0f, 100f)]
    [SerializeField] private float yawTurningSmoothingFactor = 2f;
    [Range(0f, 100f)]
    [SerializeField] private float pitchTurningSmoothingFactor = 4f;
    [Range(0f, 100f)]
    [SerializeField] private float rollTurningSmoothingFactor = 2f;
    [SerializeField] private float meshTurningRecoveryDelay = 0.3f;
 
    [Header("Landing Settings")]
    [SerializeField] private float runwayDetectionRadius = 20f;
    [SerializeField] private float landingSpeedThreshold = 8f;
    [SerializeField] private LayerMask runwayLayer;
 
    [Header("Visuals")]
    [SerializeField] private GameObject leftWing;
    [SerializeField] private GameObject rightWing;
    [SerializeField] private GameObject tailWing;
    [Header("Boost Settings")]
    [SerializeField] private float boostMultiplier = 2f;
    [SerializeField] private float boostForce = 10000f; // Extra push for that jet feel
    [SerializeField] private KeyCode boostKey = KeyCode.LeftShift;

    [Header("Drift Settings")]
    [SerializeField] private float handbrakeForce = 5000f;
    [SerializeField] private float driftStiffness = 0.3f; // Lower = more slidey
    [SerializeField] private KeyCode driftKey = KeyCode.Space;

    [Header("Visual Effects")]
    [SerializeField] private TrailRenderer[] boostTrails;
    [SerializeField] private ParticleSystem[] driftSmokes;
    [SerializeField] private float smokeEmissionRate = 50f; // How thick the smoke is
    
    private WheelFrictionCurve defaultRearFriction;
    private bool isBoosting = false;
    private bool isDrifting = false;
 
    // Flight state tracking
    private bool isPlaneMode = false;
    private bool inAir = false;
    
    // Input
    private float moveInput;
    private float steerInput;
    private float pitchInput;
    private float rollInput;
    private float yawInput;
    
    // Flight physics
    private float currentSpeed = 0f;
    private float currentFlightSpeed = 0f;
    private float targetYaw = 0f;
    private float targetPitch = 0f;
    private float targetRoll = 0f;
    
    // Turning flags
    private bool isTurning = false;
    private bool isPitching = false;
    private Coroutine turnRecoveryCoroutine;
 
    private void Start()
    {
        rb.centerOfMass = new Vector3(0f, -0.5f, 0f);
        defaultRearFriction = rearLeft.sidewaysFriction;
        SetPlaneMode(false);
    }
 
    private void Update()
    {
        HandleInput();
        
        if (isPlaneMode)
        {
            CheckRunwayProximity();
        }
        UpdateAllWheelMeshes();
        UpdateVisualEffects();
    }
 
    private void FixedUpdate()
    {
        if (isPlaneMode)
        {
            PlaneControls();
        }
        else
        {
            CarControls();
        }
    }
 
    private void HandleInput()
    {
        moveInput = Input.GetAxis("Vertical");    // W/S
        steerInput = Input.GetAxis("Horizontal"); // A/D (car) or for yaw reference
 
        // Arrow keys for plane control
        pitchInput = 0f;
        if (Input.GetKey(KeyCode.UpArrow))
            pitchInput = 1f;
        if (Input.GetKey(KeyCode.DownArrow))
            pitchInput = -1f;
 
        yawInput = 0f;
        if (Input.GetKey(KeyCode.LeftArrow))
            yawInput = -1f;
        if (Input.GetKey(KeyCode.RightArrow))
            yawInput = 1f;
 
        rollInput = 0f;
        if (Input.GetKey(KeyCode.Q))
            rollInput = -1f;
        if (Input.GetKey(KeyCode.E))
            rollInput = 1f;
 
        // Mode switch
        if (Input.GetKeyDown(KeyCode.T))
        {
            SetPlaneMode(!isPlaneMode);
        }

        isBoosting = Input.GetKey(boostKey);
 
        // Landing
        if(isPlaneMode)
        {
            isDrifting = false;
             if (isPlaneMode && Input.GetKeyDown(KeyCode.Space))
            {
                TryLand();
            }
        }
        else{
            isDrifting = Input.GetKey(driftKey); 
        }
       
    }
 
    private void CarControls()
    {
        // Steering
        frontLeft.steerAngle = steerInput * steerAngle;
        frontRight.steerAngle = steerInput * steerAngle;
 
        // Acceleration
        float currentTorque = moveInput * motorTorque;
        if(isBoosting && moveInput > 0)
        {
            currentTorque *= boostMultiplier;
            rb.AddForce(transform.forward * boostForce * Time.fixedDeltaTime,ForceMode.Acceleration);
        }
        frontLeft.motorTorque = moveInput * motorTorque;
        frontRight.motorTorque = moveInput * motorTorque;
        rearLeft.motorTorque = moveInput * motorTorque;
        rearRight.motorTorque = moveInput * motorTorque;

        if(isDrifting)
        {
            rearLeft.brakeTorque=handbrakeForce;
            rearRight.brakeTorque=handbrakeForce;

            SetRearFriction(driftStiffness);
        }
        else {
            rearLeft.brakeTorque=0;
            rearRight.brakeTorque=0;

            SetRearFriction(defaultRearFriction.stiffness);
        }
    }

    private void SetRearFriction(float stiffnessValue)
    {
        WheelFrictionCurve curve = defaultRearFriction;
        curve.stiffness = stiffnessValue;

        rearLeft.sidewaysFriction=curve;
        rearRight.sidewaysFriction=curve;
    }

 
    private void PlaneControls()
    {
        if (!inAir) return;
 
        // ===== SPEED MANAGEMENT =====
        if (moveInput > 0.01f)
        {
            currentSpeed = Mathf.Clamp(currentSpeed + boostAcceleration * Time.fixedDeltaTime, 0f, maximumForwardSpeed);
        }
        else if (moveInput < -0.01f)
        {
            currentSpeed = Mathf.Clamp(currentSpeed - boostAcceleration * Time.fixedDeltaTime, -normalBackwardSpeed, maximumForwardSpeed);
        }
        else
        {
            // Smooth deceleration
            if (currentSpeed > 0f)
                currentSpeed = Mathf.Clamp(currentSpeed - slowDownAcceleration * Time.fixedDeltaTime, 0f, normalForwardSpeed);
            else if (currentSpeed < 0f)
                currentSpeed = Mathf.Clamp(currentSpeed + slowDownAcceleration * Time.fixedDeltaTime, -normalBackwardSpeed, 0f);
        }
 
        // ===== LIFT CALCULATION =====
        float liftMultiplier = Mathf.Clamp01(Mathf.Abs(currentSpeed) / normalForwardSpeed);
        rb.AddForce(rb.transform.up * liftMultiplier * liftForce, ForceMode.Acceleration);
 
        // ===== THRUST =====
        rb.AddForce(rb.transform.forward * moveInput * (normalForwardSpeed + maximumForwardSpeed) / 2f, ForceMode.Acceleration);
 
     // ===== YAW (Turning) =====
        if (Mathf.Abs(yawInput) > 0.1f)
        {
            isTurning = true;
            if (moveInput > 0) targetYaw += yawInput * yawTurningSpeed * Time.fixedDeltaTime;
            else if (moveInput < 0) targetYaw -= yawInput * yawTurningSpeed * Time.fixedDeltaTime;
            else targetYaw += yawInput * yawTurningSpeed * Time.fixedDeltaTime;

            // Only auto-bank if we aren't manually pressing Q/E
            if (Mathf.Abs(rollInput) < 0.1f)
            {
                targetRoll = -yawInput * maximumRollAngle;
            }

            if (turnRecoveryCoroutine != null) StopCoroutine(turnRecoveryCoroutine);
        }
        else if (isTurning && Mathf.Abs(rollInput) < 0.1f)
        {
            isTurning = false;
            if (turnRecoveryCoroutine != null) StopCoroutine(turnRecoveryCoroutine);
            turnRecoveryCoroutine = StartCoroutine(RecoverRoll());
        }

        // ===== PITCH (Up/Down) =====
        if (Mathf.Abs(pitchInput) > 0.1f)
        {
            isPitching = true;
            targetPitch += pitchInput * pitchTurningSpeed * Time.fixedDeltaTime;
        }
        else
        {
            isPitching = false;
        }

        // ===== ROLL (360 Barrel Rolls) =====
        if (Mathf.Abs(rollInput) > 0.1f)
        {
            isTurning = true;
            // Continuously add to the roll angle instead of locking it!
            targetRoll -= rollInput * rollTurningSpeed * 2f * Time.fixedDeltaTime; 
            
            if (turnRecoveryCoroutine != null) StopCoroutine(turnRecoveryCoroutine);
        }

        // ===== ROTATION CONSTRAINTS =====
        // Clamp pitch so we don't flip end-over-end forwards
        targetPitch = Mathf.Clamp(targetPitch, -80f, 80f);

        // ❌ Notice we DELETED the targetRoll clamp here so it can go 360!

        // ===== APPLY ROTATION WITH SMOOTHING =====
        Quaternion targetRotation = Quaternion.Euler(targetPitch, targetYaw, targetRoll);
        rb.rotation = Quaternion.Lerp(rb.rotation, targetRotation, 0.1f);
 
        // ===== VELOCITY =====
        currentFlightSpeed = Mathf.Clamp(Mathf.Abs(currentSpeed) * liftMultiplier, 0f, maximumForwardSpeed);
        rb.velocity = rb.transform.forward * currentFlightSpeed;
 
        // ===== DEBUG =====
        Debug.Log($"Speed: {currentFlightSpeed:F1} | Pitch: {targetPitch:F1}° | Roll: {targetRoll:F1}° | Yaw: {targetYaw:F1}°");
    }
 
   private IEnumerator RecoverRoll()
    {
        yield return new WaitForSeconds(meshTurningRecoveryDelay);
        
        // Normalize the angle so it doesn't spin violently backwards to reach 0
        targetRoll = targetRoll % 360f;
        if (targetRoll > 180f) targetRoll -= 360f;
        else if (targetRoll < -180f) targetRoll += 360f;

        float recoveryTime = 0.5f;
        float elapsedTime = 0f;
        float initialRoll = targetRoll;

        while (elapsedTime < recoveryTime && !isTurning)
        {
            elapsedTime += Time.fixedDeltaTime;
            float t = elapsedTime / recoveryTime;
            targetRoll = Mathf.Lerp(initialRoll, 0f, t);
            yield return new WaitForFixedUpdate();
        }

        if (!isTurning) targetRoll = 0f;
    }
 
    private void CheckRunwayProximity()
    {
        Collider[] runwayColliders = Physics.OverlapSphere(transform.position, runwayDetectionRadius, runwayLayer);
        bool isNearRunway = runwayColliders.Length > 0;
 
        bool canLand = false;
        if (isNearRunway)
        {
            float pitchAngle = rb.rotation.eulerAngles.x;
            if (pitchAngle > 180) pitchAngle -= 360;
            
            bool speedOk = Mathf.Abs(currentSpeed) < landingSpeedThreshold;
            bool pitchOk = Mathf.Abs(pitchAngle) < 20f;
            
            canLand = speedOk && pitchOk;
        }
 
        Debug.Log($"Near Runway: {isNearRunway} | Can Land: {canLand} | Speed: {Mathf.Abs(currentSpeed):F1}");
    }
 
    private void TryLand()
    {
        Collider[] runwayColliders = Physics.OverlapSphere(transform.position, runwayDetectionRadius, runwayLayer);
        if (runwayColliders.Length > 0)
        {
            float pitchAngle = rb.rotation.eulerAngles.x;
            if (pitchAngle > 180) pitchAngle -= 360;
            
            if (Mathf.Abs(currentSpeed) < landingSpeedThreshold && Mathf.Abs(pitchAngle) < 20f)
            {
                Debug.Log("✈️ Landing...");
                SetPlaneMode(false);
            }
            else
            {
                Debug.Log("❌ Landing conditions not met - slow down and level out!");
            }
        }
        else
        {
            Debug.Log("❌ Not near runway!");
        }
    }
 
    private void SetPlaneMode(bool shouldBePlaneMode)
    {
        isPlaneMode = shouldBePlaneMode;
        inAir = shouldBePlaneMode;
 
        leftWing.SetActive(shouldBePlaneMode);
        rightWing.SetActive(shouldBePlaneMode);
        tailWing.SetActive(shouldBePlaneMode);
        cam.isPlaneMode = shouldBePlaneMode;
 
        if (shouldBePlaneMode)
        {
            // Enter flight mode
            currentSpeed = 0f;
            targetPitch = 0f;
            targetYaw = rb.rotation.eulerAngles.y;
            targetRoll = 0f;
 
            // Disable wheel motors
            frontLeft.motorTorque = 0;
            frontRight.motorTorque = 0;
            rearLeft.motorTorque = 0;
            rearRight.motorTorque = 0;
 
            // Flight physics setup
            rb.drag = 0.1f;
            rb.angularDrag = 0.5f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        }
        else
        {
            // Land - return to car mode
            currentSpeed = 0f;
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.rotation = Quaternion.Euler(0, rb.rotation.eulerAngles.y, 0);
 
            // Car physics setup
            rb.drag = 0.5f;
            rb.angularDrag = 2f;
            rb.constraints = RigidbodyConstraints.None;
        }
       
    }
    private void UpdateAllWheelMeshes()
    {
         UpdateSingleWheel(frontLeft, flMesh);
         UpdateSingleWheel(frontRight, frMesh);
         UpdateSingleWheel(rearLeft, rlMesh);
         UpdateSingleWheel(rearRight, rrMesh);
    }

    private void UpdateSingleWheel(WheelCollider wheelCollider, Transform wheelMesh)
    {
            // If a mesh isn't assigned, skip to avoid null reference errors
            if (wheelMesh == null) return;

            Vector3 pos;
            Quaternion rot;
                
            // Get the physics calculated position and rotation
            wheelCollider.GetWorldPose(out pos, out rot);

            // Apply to the visual mesh
            wheelMesh.position = pos;
            wheelMesh.rotation = rot;
    } 
    private void UpdateVisualEffects()
    {
        // --- BOOST TRAILS ---
        bool shouldShowTrails = isBoosting || (isPlaneMode && currentSpeed > 20f);
        
        foreach (TrailRenderer trail in boostTrails)
        {
            if (trail != null) trail.emitting = shouldShowTrails;
        }

        // --- DRIFT SMOKE ---
        // FIX: We now use rb.velocity.magnitude to check if the car is actually moving!
        bool shouldSmoke = isDrifting && !isPlaneMode && rb.velocity.magnitude > 2f;

        foreach (ParticleSystem smoke in driftSmokes)
        {
            if (smoke == null) continue;

            var emission = smoke.emission;
            
            if (shouldSmoke)
            {
                emission.rateOverTime = smokeEmissionRate;
                if (!smoke.isPlaying) smoke.Play();
            }
            else
            {
                emission.rateOverTime = 0f; 
            }
        }
    }
}
