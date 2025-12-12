using UnityEngine;

namespace BattleRoyale.Input
{
    public class MouseLook : MonoBehaviour
    {
        [Header("Mouse Settings")]
        public float mouseSensitivity = 100f;
        public bool invertY = false;
        
        [Header("Look Constraints")]
        public float minVerticalAngle = -90f;
        public float maxVerticalAngle = 90f;
        
        [Header("Recoil")]
        public float recoilRecoverySpeed = 2f;
        public float maxRecoilAngle = 30f;
        
        private Transform playerBody;
        private Camera playerCamera;
        private float xRotation = 0f;
        private Vector2 currentRecoil = Vector2.zero;
        private Vector2 targetRecoil = Vector2.zero;
        
        void Start()
        {
            playerBody = transform;
            playerCamera = GetComponentInChildren<Camera>();
            
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }
            
            // Lock cursor to center of screen
            Cursor.lockState = CursorLockMode.Locked;
        }
        
        void Update()
        {
            HandleMouseLook();
            HandleRecoil();
        }
        
        void HandleMouseLook()
        {
            // Get mouse input
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;
            
            if (invertY)
            {
                mouseY = -mouseY;
            }
            
            // Rotate player body horizontally
            playerBody.Rotate(Vector3.up * mouseX);
            
            // Rotate camera vertically
            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, minVerticalAngle, maxVerticalAngle);
            
            // Apply recoil
            float finalXRotation = xRotation + currentRecoil.y;
            float finalYRotation = currentRecoil.x;
            
            if (playerCamera != null)
            {
                playerCamera.transform.localRotation = Quaternion.Euler(finalXRotation, finalYRotation, 0f);
            }
        }
        
        void HandleRecoil()
        {
            // Smoothly recover from recoil
            currentRecoil = Vector2.Lerp(currentRecoil, targetRecoil, Time.deltaTime * recoilRecoverySpeed);
            
            // Gradually reduce target recoil
            targetRecoil = Vector2.Lerp(targetRecoil, Vector2.zero, Time.deltaTime * recoilRecoverySpeed * 0.5f);
        }
        
        public void AddRecoil(Vector2 recoilPattern)
        {
            // Add recoil to current values
            targetRecoil += recoilPattern;
            
            // Clamp recoil to maximum values
            targetRecoil.x = Mathf.Clamp(targetRecoil.x, -maxRecoilAngle, maxRecoilAngle);
            targetRecoil.y = Mathf.Clamp(targetRecoil.y, -maxRecoilAngle, maxRecoilAngle);
        }
        
        public void SetSensitivity(float sensitivity)
        {
            mouseSensitivity = sensitivity;
        }
        
        public void SetInvertY(bool invert)
        {
            invertY = invert;
        }
        
        void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus)
            {
                Cursor.lockState = CursorLockMode.Locked;
            }
        }
    }
}