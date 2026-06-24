using System;
using System.Collections;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform target;

    [Header("Car Mode Settings")]
    [SerializeField] private Vector3 carOffset = new Vector3(0, 3, -6);
    [SerializeField] private float carMouseSensitivity = 80f;
    [SerializeField] private float carSmoothSpeed = 5f;

    [Header("Plane Mode Settings")]
    [SerializeField] private Vector3 planeOffset = new Vector3(0, 6, -10);
    [SerializeField] private float planeSmoothSpeed = 3f;
    [SerializeField] private float planeMouseSensitivity = 60f;
    [SerializeField] private float planeFollowStrength = 0.3f; // How much camera looks ahead of plane

    [Header("Transition Settings")]
    [SerializeField] private float transitionDuration = 0.5f;

    public bool isPlaneMode { get; set; }

    private float xRotation = 0f;
    private float yaw = 0f;
    private Vector3 currentOffset;
    private float currentSmoothSpeed;
    private float currentMouseSensitivity;
    private bool isTransitioning = false;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        currentOffset = carOffset;
        currentSmoothSpeed = carSmoothSpeed;
        currentMouseSensitivity = carMouseSensitivity;
        xRotation = 0f;
        yaw = 0f;
    }

    private void Update()
    {
        HandleModeTransition();
    }

    private void LateUpdate()
    {
        // Plane mode: Static follow camera (no mouse orbit)
        // Car mode: Keep mouse orbit if needed
        
        Vector3 desiredOffset = isPlaneMode ? planeOffset : carOffset;
        
        // Smooth offset interpolation
        currentOffset = Vector3.Lerp(currentOffset, desiredOffset, Time.deltaTime * 3f);

        if (!isPlaneMode)
        {
            // CAR MODE: Keep mouse orbit
            yaw += Input.GetAxis("Mouse X") * currentMouseSensitivity * Time.deltaTime;
            xRotation -= Input.GetAxis("Mouse Y") * currentMouseSensitivity * Time.deltaTime;
            xRotation = Mathf.Clamp(xRotation, -30f, 60f);
        }
        else
        {
            // PLANE MODE: No mouse control, static follow
            // Camera just follows behind the plane
            xRotation = Mathf.Lerp(xRotation, 0f, Time.deltaTime * 2f);
            yaw = target.eulerAngles.y; // Camera faces same direction as plane
        }

        UpdateCameraPosition();
    }

    private void UpdateCameraPosition()
    {
        // Build rotation from mouse input (car mode) or plane direction (plane mode)
        Quaternion cameraRotation = Quaternion.Euler(xRotation, yaw, 0);

        // Calculate desired camera position
        Vector3 desiredPos = target.position + cameraRotation * currentOffset;

        // Smooth position follow
        float smoothSpeed = currentSmoothSpeed;
        transform.position = Vector3.Lerp(
            transform.position,
            desiredPos,
            smoothSpeed * Time.deltaTime);

        // Camera look-at point
        Vector3 lookAtPoint = target.position + Vector3.up * 1.5f;

        // Smooth look-at
        Vector3 directionToTarget = (lookAtPoint - transform.position).normalized;
        if (directionToTarget != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(directionToTarget);
            transform.rotation = Quaternion.Lerp(
                transform.rotation,
                lookRotation,
                smoothSpeed * Time.deltaTime * 2f);
        }
    }

    private void HandleModeTransition()
    {
        if (isTransitioning)
            return;

        // Check for T key press (mode switch)
        // This will be called by CarController via SetPlaneMode()
        // We handle the visual transition here
    }

    public void OnModeChanged(bool newPlaneMode)
    {
        if (isPlaneMode == newPlaneMode)
            return;

        StartCoroutine(TransitionMode(newPlaneMode));
    }

    private IEnumerator TransitionMode(bool toPlaneMode)
    {
        isTransitioning = true;

        float elapsedTime = 0f;
        float originalSmoothSpeed = currentSmoothSpeed;

        while (elapsedTime < transitionDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / transitionDuration;

            // Slow down camera movement during transition
            currentSmoothSpeed = Mathf.Lerp(originalSmoothSpeed, 2f, t);
            currentMouseSensitivity = toPlaneMode ? 
                Mathf.Lerp(carMouseSensitivity, planeMouseSensitivity, t) :
                Mathf.Lerp(planeMouseSensitivity, carMouseSensitivity, t);

            yield return null;
        }

        isPlaneMode = toPlaneMode;
        currentSmoothSpeed = toPlaneMode ? planeSmoothSpeed : carSmoothSpeed;
        currentMouseSensitivity = toPlaneMode ? planeMouseSensitivity : carMouseSensitivity;
        isTransitioning = false;
    }
}