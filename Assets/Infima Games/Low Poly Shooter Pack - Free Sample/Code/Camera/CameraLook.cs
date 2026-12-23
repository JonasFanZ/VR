// Copyright 2021, Infima Games. All Rights Reserved.

using UnityEngine;

namespace InfimaGames.LowPolyShooterPack
{
    /// <summary>
    /// Camera Look. Handles the rotation of the camera.
    /// </summary>
    public class CameraLook : MonoBehaviour
    {
        public const string SensitivityPreferenceKey = "CameraLook.Sensitivity";

        #region FIELDS SERIALIZED
        
        [Header("Settings")]
        
        [Tooltip("Sensitivity when looking around.")]
        [SerializeField]
        private Vector2 sensitivity = new Vector2(1, 1);

        [Tooltip("Minimum and maximum up/down rotation angle the camera can have.")]
        [SerializeField]
        private Vector2 yClamp = new Vector2(-60, 60);

        [Tooltip("Should the look rotation be interpolated?")]
        [SerializeField]
        private bool smooth;

        [Tooltip("The speed at which the look rotation is interpolated.")]
        [SerializeField]
        private float interpolationSpeed = 25.0f;

        [Header("Sensitivity Bounds")]

        [Tooltip("Minimum allowed in-game sensitivity multiplier.")]
        [SerializeField]
        private float minSensitivity = 0.1f;

        [Tooltip("Maximum allowed in-game sensitivity multiplier.")]
        [SerializeField]
        private float maxSensitivity = 5.0f;

        [Header("Horizontal Clamp")]

        [Tooltip("Limit horizontal rotation (yaw) relative to the starting facing direction.")]
        [SerializeField]
        private bool clampHorizontalRotation = true;

        [Tooltip("Minimum and maximum left/right rotation angle in degrees (default -90 to 90 = 180°).")]
        [SerializeField]
        private Vector2 xClamp = new Vector2(-90f, 90f);
        
        #endregion
        
        #region FIELDS
        
        /// <summary>
        /// Player Character.
        /// </summary>
        private CharacterBehaviour playerCharacter;
        /// <summary>
        /// The player character's rigidbody component.
        /// </summary>
        private Rigidbody playerCharacterRigidbody;

        /// <summary>
        /// The player character's rotation.
        /// </summary>
        private Quaternion rotationCharacter;
        /// <summary>
        /// The camera's rotation.
        /// </summary>
        private Quaternion rotationCamera;
        /// <summary>
        /// Initial character rotation used as the center for horizontal clamping.
        /// </summary>
        private Quaternion initialCharacterRotation;
        /// <summary>
        /// Accumulated horizontal yaw offset in degrees from the initial facing direction.
        /// </summary>
        private float currentYawOffset;
        /// <summary>
        /// Default sensitivity captured from the serialized field before applying saved preferences.
        /// </summary>
        private float defaultSensitivity = 1.0f;

        #endregion

        #region PROPERTIES & PUBLIC METHODS

        public float Sensitivity => sensitivity.x;
        public float DefaultSensitivity => defaultSensitivity;
        public float MinSensitivity => minSensitivity;
        public float MaxSensitivity => maxSensitivity;

        /// <summary>
        /// Updates horizontal and vertical sensitivity within configured bounds.
        /// </summary>
        public void SetSensitivity(float value)
        {
            float clamped = Mathf.Clamp(value, minSensitivity, maxSensitivity);
            sensitivity = new Vector2(clamped, clamped);
        }

        /// <summary>
        /// Restores sensitivity to its initial serialized default.
        /// </summary>
        public void ResetSensitivity()
        {
            SetSensitivity(defaultSensitivity);
        }

        #endregion
        
        #region UNITY

        private void Awake()
        {
            //Get Player Character.
            playerCharacter = ServiceLocator.Current.Get<IGameModeService>().GetPlayerCharacter();
            //Cache the rigidbody.
            playerCharacterRigidbody = playerCharacter.GetComponent<Rigidbody>();
            //Capture default sensitivity before PlayerPrefs overrides it.
            defaultSensitivity = Mathf.Clamp(sensitivity.x, minSensitivity, maxSensitivity);
        }
        private void Start()
        {
            float initialSens = PlayerPrefs.HasKey(SensitivityPreferenceKey)
                ? PlayerPrefs.GetFloat(SensitivityPreferenceKey, defaultSensitivity)
                : defaultSensitivity;
            SetSensitivity(initialSens);

            //Cache the character's initial rotation.
            initialCharacterRotation = playerCharacterRigidbody != null
                ? playerCharacterRigidbody.rotation
                : playerCharacter.transform.rotation;
            currentYawOffset = 0.0f;
            rotationCharacter = initialCharacterRotation;
            //Cache the camera's initial rotation.
            rotationCamera = Clamp(transform.localRotation);

            SensitivitySettingsMenu.EnsureAttached(this, playerCharacter);
        }
        private void LateUpdate()
        {
            //Frame Input. The Input to add this frame!
            Vector2 frameInput = playerCharacter.IsCursorLocked() ? playerCharacter.GetInputLook() : default;
            //Sensitivity.
            frameInput *= sensitivity;

            //Yaw.
            if (clampHorizontalRotation)
            {
                float minYaw = Mathf.Min(xClamp.x, xClamp.y);
                float maxYaw = Mathf.Max(xClamp.x, xClamp.y);
                currentYawOffset = Mathf.Clamp(currentYawOffset + frameInput.x, minYaw, maxYaw);
                rotationCharacter = initialCharacterRotation * Quaternion.Euler(0.0f, currentYawOffset, 0.0f);
            }
            else
            {
                rotationCharacter *= Quaternion.Euler(0.0f, frameInput.x, 0.0f);
            }

            //Pitch.
            Quaternion rotationPitch = Quaternion.Euler(-frameInput.y, 0.0f, 0.0f);
            rotationCamera = Clamp(rotationCamera * rotationPitch);

            //Smooth.
            if (smooth)
            {
                //Interpolate local rotation.
                transform.localRotation = Quaternion.Slerp(transform.localRotation, rotationCamera, Time.deltaTime * interpolationSpeed);
                //Interpolate character rotation.
                if (playerCharacterRigidbody != null)
                    playerCharacterRigidbody.MoveRotation(Quaternion.Slerp(playerCharacterRigidbody.rotation, rotationCharacter, Time.deltaTime * interpolationSpeed));
                else
                    playerCharacter.transform.rotation = Quaternion.Slerp(playerCharacter.transform.rotation, rotationCharacter, Time.deltaTime * interpolationSpeed);
            }
            else
            {
                transform.localRotation = rotationCamera;
                if (playerCharacterRigidbody != null)
                    playerCharacterRigidbody.MoveRotation(rotationCharacter);
                else
                    playerCharacter.transform.rotation = rotationCharacter;
            }
        }

        #endregion

        #region FUNCTIONS

        /// <summary>
        /// Clamps the pitch of a quaternion according to our clamps.
        /// </summary>
        private Quaternion Clamp(Quaternion rotation)
        {
            rotation.x /= rotation.w;
            rotation.y /= rotation.w;
            rotation.z /= rotation.w;
            rotation.w = 1.0f;

            //Pitch.
            float pitch = 2.0f * Mathf.Rad2Deg * Mathf.Atan(rotation.x);

            //Clamp.
            pitch = Mathf.Clamp(pitch, yClamp.x, yClamp.y);
            rotation.x = Mathf.Tan(0.5f * Mathf.Deg2Rad * pitch);
            rotation.Normalize();

            //Return.
            return rotation;
        }

        #endregion
    }
}