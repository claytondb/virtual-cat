using UnityEngine;
using VirtualCat.Core;
using VirtualCat.AI;
using VirtualCat.Movement;

namespace VirtualCat.Interaction
{
    /// <summary>
    /// Handles all player-to-cat interactions using Quest hand tracking.
    /// Detects petting, picking up, playing, and calling gestures.
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        [Header("References")]
        public NeedsSystem needs;
        public EmotionSystem emotions;
        public BehaviorTree behavior;
        public ProceduralAnimation proceduralAnim;
        public CatLocomotion locomotion;
        
        [Header("Hand Tracking")]
        public OVRHand leftHand;
        public OVRHand rightHand;
        public OVRSkeleton leftSkeleton;
        public OVRSkeleton rightSkeleton;
        
        [Header("Interaction Zones")]
        public Transform headZone;      // For head pets
        public Transform backZone;      // For back strokes
        public Transform chinZone;      // For chin scratches
        public Transform bellyZone;     // For belly rubs (if cat allows!)
        public float pettingRadius = 0.15f;
        
        [Header("Interaction Settings")]
        public float petDetectionThreshold = 0.1f;  // Hand movement speed for petting
        public float pickupGrabThreshold = 0.8f;    // Hand closure for grabbing
        public float callResponseDistance = 3f;      // Distance cat responds to calls
        public float playerNearDistance = 1.5f;      // When player is "nearby"
        
        [Header("Current State")]
        public bool isBeingPetted;
        public bool isBeingHeld;
        public PettingZone currentPettingZone;
        public float pettingDuration;
        public float timeSinceLastPet;
        
        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip[] purrSounds;
        public AudioClip[] meowSounds;
        public AudioClip[] hissSounds;
        public AudioClip[] chirpSounds;
        
        public enum PettingZone { None, Head, Back, Chin, Belly }
        
        // Internal state
        private Vector3 lastLeftHandPos;
        private Vector3 lastRightHandPos;
        private float purrVolume;
        private bool isPurring;
        
        void Start()
        {
            if (leftHand == null)
                leftHand = FindHandByType(OVRHand.Hand.HandLeft);
            if (rightHand == null)
                rightHand = FindHandByType(OVRHand.Hand.HandRight);
        }
        
        OVRHand FindHandByType(OVRHand.Hand handType)
        {
            foreach (var hand in FindObjectsOfType<OVRHand>())
            {
                if (hand.HandType == handType)
                    return hand;
            }
            return null;
        }
        
        void Update()
        {
            UpdatePlayerProximity();
            UpdatePetting();
            UpdateHolding();
            UpdatePurring();
            
            timeSinceLastPet += Time.deltaTime;
        }
        
        void UpdatePlayerProximity()
        {
            // Check if player is nearby
            Transform playerHead = Camera.main?.transform;
            if (playerHead == null) return;
            
            float distance = Vector3.Distance(transform.position, playerHead.position);
            bool wasNearby = emotions.playerNearby;
            emotions.SetPlayerNearby(distance < playerNearDistance);
            
            // Cat notices player approaching
            if (!wasNearby && emotions.playerNearby)
            {
                OnPlayerApproached();
            }
            
            // Update look target when player is nearby
            if (emotions.playerNearby && proceduralAnim != null)
            {
                proceduralAnim.SetLookTarget(playerHead);
            }
        }
        
        void UpdatePetting()
        {
            if (!leftHand?.IsTracked == true && !rightHand?.IsTracked == true)
            {
                if (isBeingPetted)
                    StopPetting();
                return;
            }
            
            // Check both hands for petting
            PettingZone leftZone = CheckHandPetting(leftHand, leftSkeleton, ref lastLeftHandPos);
            PettingZone rightZone = CheckHandPetting(rightHand, rightSkeleton, ref lastRightHandPos);
            
            PettingZone activeZone = leftZone != PettingZone.None ? leftZone : rightZone;
            
            if (activeZone != PettingZone.None)
            {
                if (!isBeingPetted)
                    StartPetting(activeZone);
                else
                    ContinuePetting(activeZone);
            }
            else if (isBeingPetted)
            {
                StopPetting();
            }
        }
        
        PettingZone CheckHandPetting(OVRHand hand, OVRSkeleton skeleton, ref Vector3 lastPos)
        {
            if (hand == null || !hand.IsTracked) return PettingZone.None;
            
            // Get palm position
            Vector3 palmPos = Vector3.zero;
            if (skeleton != null)
            {
                var palmBone = skeleton.Bones[(int)OVRSkeleton.BoneId.Hand_Middle1];
                if (palmBone != null)
                    palmPos = palmBone.Transform.position;
            }
            else
            {
                palmPos = hand.transform.position;
            }
            
            // Check if palm is near any petting zone
            PettingZone nearZone = GetNearestPettingZone(palmPos);
            
            if (nearZone != PettingZone.None)
            {
                // Check hand movement for petting motion
                float handSpeed = (palmPos - lastPos).magnitude / Time.deltaTime;
                lastPos = palmPos;
                
                if (handSpeed > petDetectionThreshold && handSpeed < 2f) // Moving but not too fast
                {
                    return nearZone;
                }
            }
            
            lastPos = palmPos;
            return PettingZone.None;
        }
        
        PettingZone GetNearestPettingZone(Vector3 handPos)
        {
            float minDist = pettingRadius;
            PettingZone nearest = PettingZone.None;
            
            if (headZone != null)
            {
                float dist = Vector3.Distance(handPos, headZone.position);
                if (dist < minDist) { minDist = dist; nearest = PettingZone.Head; }
            }
            
            if (backZone != null)
            {
                float dist = Vector3.Distance(handPos, backZone.position);
                if (dist < minDist) { minDist = dist; nearest = PettingZone.Back; }
            }
            
            if (chinZone != null)
            {
                float dist = Vector3.Distance(handPos, chinZone.position);
                if (dist < minDist) { minDist = dist; nearest = PettingZone.Chin; }
            }
            
            if (bellyZone != null)
            {
                float dist = Vector3.Distance(handPos, bellyZone.position);
                if (dist < minDist) { minDist = dist; nearest = PettingZone.Belly; }
            }
            
            return nearest;
        }
        
        void StartPetting(PettingZone zone)
        {
            // Check if cat accepts petting
            if (!WillAcceptPetting(zone))
            {
                RejectPetting();
                return;
            }
            
            isBeingPetted = true;
            currentPettingZone = zone;
            pettingDuration = 0;
            
            needs.isBeingPetted = true;
            behavior.OnPetted();
            
            // Start purring after a moment
            Invoke(nameof(StartPurring), 1f);
            
            Debug.Log($"Cat is being petted on {zone}");
        }
        
        void ContinuePetting(PettingZone zone)
        {
            pettingDuration += Time.deltaTime;
            timeSinceLastPet = 0;
            currentPettingZone = zone;
            
            // Increase purr volume over time
            purrVolume = Mathf.Lerp(purrVolume, 1f, Time.deltaTime * 0.5f);
            
            // Belly rubs have a time limit before cat gets overstimulated
            if (zone == PettingZone.Belly && pettingDuration > 5f)
            {
                if (Random.value < 0.1f * Time.deltaTime) // Chance to bite/kick
                {
                    OnBellyRubOverstimulation();
                }
            }
        }
        
        void StopPetting()
        {
            isBeingPetted = false;
            currentPettingZone = PettingZone.None;
            
            needs.isBeingPetted = false;
            behavior.OnPettingStopped();
            
            // Fade out purring
            StopPurring();
            
            Debug.Log("Petting stopped");
        }
        
        bool WillAcceptPetting(PettingZone zone)
        {
            // Scared cats don't want pets
            if (emotions.currentEmotion.emotion == CatEmotion.Scared)
                return false;
            
            // Grumpy cats might reject
            if (emotions.currentEmotion.emotion == CatEmotion.Grumpy && Random.value < 0.5f)
                return false;
            
            // Belly is risky unless cat is very trusting
            if (zone == PettingZone.Belly && needs.affection.value < 70f)
                return Random.value < 0.3f;
            
            return true;
        }
        
        void RejectPetting()
        {
            // Hiss or move away
            PlaySound(hissSounds);
            locomotion.MoveTo(locomotion.transform.position + 
                (transform.position - Camera.main.transform.position).normalized);
        }
        
        void OnBellyRubOverstimulation()
        {
            StopPetting();
            PlaySound(hissSounds);
            // Could trigger a playful kick animation
            Debug.Log("Cat got overstimulated from belly rubs!");
        }
        
        void UpdateHolding()
        {
            // Check for pickup gesture (both hands cupped around cat)
            if (!isBeingHeld)
            {
                if (CheckPickupGesture())
                {
                    StartHolding();
                }
            }
            else
            {
                if (!CheckStillHolding())
                {
                    StopHolding();
                }
                else
                {
                    UpdateHeldPosition();
                }
            }
        }
        
        bool CheckPickupGesture()
        {
            if (leftHand == null || rightHand == null) return false;
            if (!leftHand.IsTracked || !rightHand.IsTracked) return false;
            
            // Both hands need to be near the cat and in a holding pose
            float leftDist = Vector3.Distance(leftHand.transform.position, transform.position);
            float rightDist = Vector3.Distance(rightHand.transform.position, transform.position);
            
            if (leftDist > 0.4f || rightDist > 0.4f) return false;
            
            // Check hand closure (pinch strength as proxy)
            // In production, use proper gesture recognition
            
            return false; // Disabled for now - needs proper implementation
        }
        
        bool CheckStillHolding()
        {
            // Check if holding gesture is maintained
            return false;
        }
        
        void StartHolding()
        {
            if (emotions.currentEmotion.emotion == CatEmotion.Scared)
            {
                RejectPetting();
                return;
            }
            
            isBeingHeld = true;
            locomotion.Stop();
            // Disable physics/nav, parent to hands
        }
        
        void StopHolding()
        {
            isBeingHeld = false;
            // Re-enable physics/nav
        }
        
        void UpdateHeldPosition()
        {
            // Position cat between hands
        }
        
        void UpdatePurring()
        {
            if (isPurring && audioSource != null)
            {
                audioSource.volume = purrVolume * 0.5f;
            }
        }
        
        void StartPurring()
        {
            if (!isBeingPetted) return;
            
            isPurring = true;
            if (audioSource != null && purrSounds.Length > 0)
            {
                audioSource.clip = purrSounds[Random.Range(0, purrSounds.Length)];
                audioSource.loop = true;
                audioSource.volume = 0;
                audioSource.Play();
            }
        }
        
        void StopPurring()
        {
            isPurring = false;
            purrVolume = 0;
            
            if (audioSource != null)
            {
                audioSource.loop = false;
                // Let current purr fade out
            }
        }
        
        void OnPlayerApproached()
        {
            // Cat reacts to player coming near
            if (emotions.currentEmotion.emotion == CatEmotion.Affectionate ||
                needs.affection.value < 50f)
            {
                // Happy chirp
                PlaySound(chirpSounds);
            }
        }
        
        // Public methods for external triggers
        
        public void OnCalledByName()
        {
            // Player called the cat
            if (Vector3.Distance(transform.position, Camera.main.transform.position) < callResponseDistance)
            {
                PlaySound(meowSounds);
                behavior.TransitionTo(CatBehavior.SeekingPlayer);
            }
        }
        
        public void OnToyWaved(Vector3 toyPosition)
        {
            behavior.OnToyDetected(toyPosition);
        }
        
        public void OnLoudNoise(Vector3 direction, float volume)
        {
            emotions.OnLoudNoise(direction, volume);
        }
        
        void PlaySound(AudioClip[] clips)
        {
            if (audioSource == null || clips == null || clips.Length == 0) return;
            
            audioSource.PlayOneShot(clips[Random.Range(0, clips.Length)]);
        }
        
        // Debug
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            if (headZone != null) Gizmos.DrawWireSphere(headZone.position, pettingRadius);
            if (backZone != null) Gizmos.DrawWireSphere(backZone.position, pettingRadius);
            
            Gizmos.color = Color.yellow;
            if (chinZone != null) Gizmos.DrawWireSphere(chinZone.position, pettingRadius);
            
            Gizmos.color = Color.red;
            if (bellyZone != null) Gizmos.DrawWireSphere(bellyZone.position, pettingRadius);
        }
    }
}
