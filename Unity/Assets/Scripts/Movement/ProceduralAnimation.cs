using UnityEngine;
using VirtualCat.Core;

namespace VirtualCat.Movement
{
    /// <summary>
    /// Procedural animation layer that adds life-like secondary motion
    /// on top of the base animations: breathing, blinking, tail physics,
    /// ear rotation, eye tracking, and ground IK.
    /// </summary>
    public class ProceduralAnimation : MonoBehaviour
    {
        [Header("References")]
        public EmotionSystem emotions;
        public Transform headBone;
        public Transform[] earBones = new Transform[2]; // Left, Right
        public Transform[] eyeBones = new Transform[2]; // Left, Right
        public Transform tailBase;
        public Transform[] tailBones;
        public Transform[] pawBones = new Transform[4]; // FL, FR, BL, BR
        public Transform spineBone;
        
        [Header("Look Target")]
        public Transform lookTarget;
        public float lookSpeed = 3f;
        public float maxHeadTurn = 70f;
        public float maxHeadTilt = 30f;
        
        [Header("Eye Settings")]
        public float eyeTrackingSpeed = 5f;
        public float maxEyeRotation = 25f;
        public float blinkInterval = 4f;
        public float blinkDuration = 0.15f;
        public SkinnedMeshRenderer faceRenderer;
        public int blinkBlendshapeIndex = 0;
        
        [Header("Ear Settings")]
        public float earRotationSpeed = 5f;
        public float maxEarRotation = 40f;
        public Vector3 earForwardRotation = new Vector3(0, 0, 0);
        public Vector3 earBackRotation = new Vector3(-30, 0, 20);
        
        [Header("Tail Physics")]
        public float tailStiffness = 10f;
        public float tailDamping = 5f;
        public float tailGravity = 2f;
        public float emotionTailMultiplier = 1f;
        
        [Header("Breathing")]
        public float breathingRate = 0.3f; // Breaths per second
        public float breathingIntensity = 0.02f;
        
        [Header("Ground IK")]
        public LayerMask groundLayer;
        public float pawRayLength = 0.5f;
        public float pawLiftHeight = 0.1f;
        public float ikSpeed = 10f;
        
        // Internal state
        private float blinkTimer;
        private bool isBlinking;
        private float blinkProgress;
        private Vector3[] tailVelocities;
        private Vector3[] tailTargetPositions;
        private Quaternion baseHeadRotation;
        private Quaternion[] baseEarRotations;
        private float breathingPhase;
        private Vector3[] pawTargetPositions;
        private Vector3[] pawCurrentPositions;
        
        void Start()
        {
            InitializeTail();
            InitializePaws();
            
            if (headBone != null)
                baseHeadRotation = headBone.localRotation;
            
            baseEarRotations = new Quaternion[2];
            for (int i = 0; i < 2; i++)
            {
                if (earBones[i] != null)
                    baseEarRotations[i] = earBones[i].localRotation;
            }
            
            blinkTimer = Random.Range(1f, blinkInterval);
        }
        
        void LateUpdate()
        {
            UpdateBreathing();
            UpdateHeadTracking();
            UpdateEyeTracking();
            UpdateEarRotation();
            UpdateBlinking();
            UpdateTailPhysics();
            UpdatePawIK();
        }
        
        void InitializeTail()
        {
            if (tailBones == null || tailBones.Length == 0) return;
            
            tailVelocities = new Vector3[tailBones.Length];
            tailTargetPositions = new Vector3[tailBones.Length];
            
            for (int i = 0; i < tailBones.Length; i++)
            {
                if (tailBones[i] != null)
                    tailTargetPositions[i] = tailBones[i].position;
            }
        }
        
        void InitializePaws()
        {
            pawTargetPositions = new Vector3[4];
            pawCurrentPositions = new Vector3[4];
            
            for (int i = 0; i < 4; i++)
            {
                if (pawBones[i] != null)
                {
                    pawTargetPositions[i] = pawBones[i].position;
                    pawCurrentPositions[i] = pawBones[i].position;
                }
            }
        }
        
        void UpdateBreathing()
        {
            if (spineBone == null) return;
            
            breathingPhase += Time.deltaTime * breathingRate * Mathf.PI * 2f;
            
            float breathAmount = Mathf.Sin(breathingPhase) * breathingIntensity;
            
            // Scale spine slightly for breathing effect
            spineBone.localScale = Vector3.one + Vector3.one * breathAmount;
        }
        
        void UpdateHeadTracking()
        {
            if (headBone == null) return;
            
            if (lookTarget != null)
            {
                Vector3 directionToTarget = lookTarget.position - headBone.position;
                Vector3 localDirection = transform.InverseTransformDirection(directionToTarget);
                
                // Calculate desired rotation
                float yaw = Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(localDirection.y, 
                    new Vector2(localDirection.x, localDirection.z).magnitude) * Mathf.Rad2Deg;
                
                // Clamp rotation
                yaw = Mathf.Clamp(yaw, -maxHeadTurn, maxHeadTurn);
                pitch = Mathf.Clamp(pitch, -maxHeadTilt, maxHeadTilt);
                
                Quaternion targetRotation = baseHeadRotation * Quaternion.Euler(pitch, yaw, 0);
                headBone.localRotation = Quaternion.Slerp(
                    headBone.localRotation, 
                    targetRotation, 
                    lookSpeed * Time.deltaTime
                );
            }
            else
            {
                // Return to neutral
                headBone.localRotation = Quaternion.Slerp(
                    headBone.localRotation,
                    baseHeadRotation,
                    lookSpeed * Time.deltaTime
                );
            }
        }
        
        void UpdateEyeTracking()
        {
            if (eyeBones[0] == null || lookTarget == null) return;
            
            foreach (var eye in eyeBones)
            {
                if (eye == null) continue;
                
                Vector3 directionToTarget = lookTarget.position - eye.position;
                Vector3 localDirection = eye.parent.InverseTransformDirection(directionToTarget);
                
                float yaw = Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(localDirection.y, localDirection.z) * Mathf.Rad2Deg;
                
                yaw = Mathf.Clamp(yaw, -maxEyeRotation, maxEyeRotation);
                pitch = Mathf.Clamp(pitch, -maxEyeRotation * 0.5f, maxEyeRotation * 0.5f);
                
                Quaternion targetRotation = Quaternion.Euler(pitch, yaw, 0);
                eye.localRotation = Quaternion.Slerp(
                    eye.localRotation,
                    targetRotation,
                    eyeTrackingSpeed * Time.deltaTime
                );
            }
        }
        
        void UpdateBlinking()
        {
            if (faceRenderer == null) return;
            
            blinkTimer -= Time.deltaTime;
            
            if (blinkTimer <= 0 && !isBlinking)
            {
                isBlinking = true;
                blinkProgress = 0;
            }
            
            if (isBlinking)
            {
                blinkProgress += Time.deltaTime / blinkDuration;
                
                // Blink curve: quick close, slower open
                float blinkValue;
                if (blinkProgress < 0.3f)
                {
                    blinkValue = blinkProgress / 0.3f; // Close
                }
                else
                {
                    blinkValue = 1f - ((blinkProgress - 0.3f) / 0.7f); // Open
                }
                
                faceRenderer.SetBlendShapeWeight(blinkBlendshapeIndex, blinkValue * 100f);
                
                if (blinkProgress >= 1f)
                {
                    isBlinking = false;
                    blinkTimer = blinkInterval + Random.Range(-1f, 2f);
                    faceRenderer.SetBlendShapeWeight(blinkBlendshapeIndex, 0);
                }
            }
        }
        
        void UpdateEarRotation()
        {
            if (earBones[0] == null || emotions == null) return;
            
            float earAmount = emotions.GetEarRotation(); // -1 to 1
            
            for (int i = 0; i < 2; i++)
            {
                if (earBones[i] == null) continue;
                
                Vector3 targetEuler = Vector3.Lerp(earForwardRotation, earBackRotation, 
                    (1f - earAmount) * 0.5f);
                
                // Mirror for opposite ear
                if (i == 1)
                    targetEuler.z = -targetEuler.z;
                
                Quaternion targetRotation = baseEarRotations[i] * Quaternion.Euler(targetEuler);
                
                earBones[i].localRotation = Quaternion.Slerp(
                    earBones[i].localRotation,
                    targetRotation,
                    earRotationSpeed * Time.deltaTime
                );
            }
        }
        
        void UpdateTailPhysics()
        {
            if (tailBones == null || tailBones.Length == 0) return;
            
            float tailActivity = emotions != null ? emotions.GetTailActivity() : 0.3f;
            
            for (int i = 0; i < tailBones.Length; i++)
            {
                if (tailBones[i] == null) continue;
                
                Vector3 currentPos = tailBones[i].position;
                Vector3 targetPos = tailTargetPositions[i];
                
                // Get parent position (previous bone or tail base)
                Vector3 parentPos = i == 0 ? tailBase.position : tailBones[i - 1].position;
                
                // Spring physics toward parent
                Vector3 toParent = parentPos - currentPos;
                float segmentLength = 0.05f; // Adjust based on model
                Vector3 restPosition = parentPos - tailBones[i].forward * segmentLength;
                
                // Apply spring force
                Vector3 springForce = (restPosition - currentPos) * tailStiffness;
                
                // Apply gravity
                Vector3 gravityForce = Vector3.down * tailGravity;
                
                // Apply emotion-based swaying
                float swayAmount = tailActivity * emotionTailMultiplier;
                float swayFrequency = 2f + tailActivity * 3f;
                Vector3 swayForce = transform.right * Mathf.Sin(Time.time * swayFrequency + i) * swayAmount;
                
                // Update velocity
                tailVelocities[i] += (springForce + gravityForce + swayForce) * Time.deltaTime;
                tailVelocities[i] *= (1f - tailDamping * Time.deltaTime);
                
                // Update position
                tailTargetPositions[i] = currentPos + tailVelocities[i] * Time.deltaTime;
                
                // Apply to bone (as rotation toward target)
                Vector3 direction = (tailTargetPositions[i] - parentPos).normalized;
                if (direction.magnitude > 0.01f)
                {
                    tailBones[i].rotation = Quaternion.Slerp(
                        tailBones[i].rotation,
                        Quaternion.LookRotation(direction, Vector3.up),
                        10f * Time.deltaTime
                    );
                }
            }
        }
        
        void UpdatePawIK()
        {
            for (int i = 0; i < 4; i++)
            {
                if (pawBones[i] == null) continue;
                
                // Raycast to find ground
                Vector3 rayOrigin = pawBones[i].position + Vector3.up * pawRayLength;
                
                if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 
                    pawRayLength * 2f, groundLayer))
                {
                    pawTargetPositions[i] = hit.point + Vector3.up * 0.02f; // Slight offset
                }
                
                // Smoothly move paw to target
                pawCurrentPositions[i] = Vector3.Lerp(
                    pawCurrentPositions[i],
                    pawTargetPositions[i],
                    ikSpeed * Time.deltaTime
                );
                
                // Apply IK (simplified - in production use Animation Rigging package)
                // This just adjusts the final paw position
                pawBones[i].position = pawCurrentPositions[i];
            }
        }
        
        // Public methods
        
        public void SetLookTarget(Transform target)
        {
            lookTarget = target;
        }
        
        public void ClearLookTarget()
        {
            lookTarget = null;
        }
        
        public void TriggerBlink()
        {
            if (!isBlinking)
            {
                isBlinking = true;
                blinkProgress = 0;
            }
        }
        
        public void SetPupilDilation(float dilation)
        {
            // Would control pupil blendshapes if available
            // dilation: 0 = slits, 1 = fully dilated
        }
    }
}
