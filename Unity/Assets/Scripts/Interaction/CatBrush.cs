using UnityEngine;
using VirtualCat.Core;

namespace VirtualCat.Interaction
{
    /// <summary>
    /// A brush for grooming the cat. Increases affection and comfort.
    /// Cats love being brushed (most of them anyway).
    /// </summary>
    public class CatBrush : MonoBehaviour
    {
        [Header("Brush Settings")]
        public float brushingRadius = 0.1f;
        public float affectionPerSecond = 5f;
        public float comfortPerSecond = 3f;
        public float requiredSpeed = 0.1f; // Min movement speed to count as brushing
        
        [Header("Audio")]
        public AudioClip brushingSound;
        public AudioClip purrSound;
        
        [Header("Haptics")]
        public bool useHaptics = true;
        public float hapticIntensity = 0.3f;
        
        [Header("State")]
        public bool isBeingHeld = false;
        public bool isBrushing = false;
        public CatController brushingTarget;
        
        private AudioSource audioSource;
        private Vector3 lastPosition;
        private float brushingTime;
        
        void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.loop = true;
            }
        }
        
        void Start()
        {
            lastPosition = transform.position;
        }
        
        void Update()
        {
            if (!isBeingHeld)
            {
                if (isBrushing)
                    StopBrushing();
                return;
            }
            
            // Calculate movement speed
            float speed = Vector3.Distance(transform.position, lastPosition) / Time.deltaTime;
            lastPosition = transform.position;
            
            // Check for cat contact
            Collider[] nearbyColliders = Physics.OverlapSphere(transform.position, brushingRadius);
            CatController nearestCat = null;
            float nearestDist = float.MaxValue;
            
            foreach (var col in nearbyColliders)
            {
                var cat = col.GetComponent<CatController>();
                if (cat == null)
                    cat = col.GetComponentInParent<CatController>();
                    
                if (cat != null)
                {
                    float dist = Vector3.Distance(transform.position, col.transform.position);
                    if (dist < nearestDist)
                    {
                        nearestDist = dist;
                        nearestCat = cat;
                    }
                }
            }
            
            if (nearestCat != null && speed >= requiredSpeed)
            {
                if (!isBrushing || brushingTarget != nearestCat)
                {
                    StartBrushing(nearestCat);
                }
                ContinueBrushing();
            }
            else if (isBrushing)
            {
                StopBrushing();
            }
        }
        
        void StartBrushing(CatController cat)
        {
            // Check if cat will accept brushing
            if (cat.emotions != null && 
                cat.emotions.currentEmotion.emotion == CatEmotion.Scared)
            {
                return; // Scared cats don't want brushing
            }
            
            isBrushing = true;
            brushingTarget = cat;
            brushingTime = 0;
            
            // Start brushing sound
            if (audioSource != null && brushingSound != null)
            {
                audioSource.clip = brushingSound;
                audioSource.Play();
            }
            
            // Cat starts being "petted"
            if (cat.needs != null)
            {
                cat.needs.isBeingPetted = true;
            }
            
            Debug.Log($"Started brushing {cat.catName}");
        }
        
        void ContinueBrushing()
        {
            if (brushingTarget == null) return;
            
            brushingTime += Time.deltaTime;
            
            // Apply benefits
            if (brushingTarget.needs != null)
            {
                brushingTarget.needs.affection.value = Mathf.Min(100f,
                    brushingTarget.needs.affection.value + affectionPerSecond * Time.deltaTime);
                brushingTarget.needs.comfort.value = Mathf.Min(100f,
                    brushingTarget.needs.comfort.value + comfortPerSecond * Time.deltaTime);
            }
            
            // Update memory
            if (brushingTime > 5f) // After 5 seconds of brushing
            {
                var memory = brushingTarget.GetComponent<MemorySystem>();
                if (memory != null)
                {
                    memory.OnPetted("back", brushingTime);
                }
            }
            
            // Trigger haptic feedback if available
            if (useHaptics)
            {
                TriggerHaptics();
            }
        }
        
        void StopBrushing()
        {
            if (brushingTarget != null && brushingTarget.needs != null)
            {
                brushingTarget.needs.isBeingPetted = false;
            }
            
            // Stop sound
            if (audioSource != null)
            {
                audioSource.Stop();
            }
            
            isBrushing = false;
            brushingTarget = null;
        }
        
        void TriggerHaptics()
        {
            // Quest haptics would go here
            // OVRInput.SetControllerVibration(hapticIntensity, hapticIntensity, OVRInput.Controller.RTouch);
        }
        
        public void OnGrabbed()
        {
            isBeingHeld = true;
        }
        
        public void OnReleased()
        {
            isBeingHeld = false;
            StopBrushing();
        }
        
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, brushingRadius);
        }
    }
}
