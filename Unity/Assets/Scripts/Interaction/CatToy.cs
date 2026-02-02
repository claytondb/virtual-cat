using UnityEngine;
using VirtualCat.AI;

namespace VirtualCat.Interaction
{
    /// <summary>
    /// Base class for all cat toys. Handles attraction, physics, and cat interaction.
    /// </summary>
    public class CatToy : MonoBehaviour
    {
        [Header("Toy Settings")]
        public ToyType toyType = ToyType.Ball;
        public string toyName = "Toy";
        public float attractionRadius = 2f;
        public float interestLevel = 0.7f; // How interesting to the cat (0-1)
        
        [Header("Physics")]
        public bool isGrabbable = true;
        public bool usePhysics = true;
        public float throwForceMultiplier = 5f;
        
        [Header("Sound")]
        public AudioClip[] interactionSounds;
        public AudioClip[] catchSounds;
        
        [Header("State")]
        public bool isBeingHeld = false;
        public bool isBeingPlayedWith = false;
        
        public enum ToyType
        {
            Ball,
            Mouse,
            String,
            Feather,
            LaserPointer
        }
        
        protected Rigidbody rb;
        protected AudioSource audioSource;
        protected Vector3 lastPosition;
        protected bool wasMoving;
        
        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb == null && usePhysics)
            {
                rb = gameObject.AddComponent<Rigidbody>();
                rb.mass = 0.1f;
                rb.drag = 2f;
                rb.angularDrag = 2f;
            }
            
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
                audioSource.playOnAwake = false;
            }
            
            // Add collider if missing
            if (GetComponent<Collider>() == null)
            {
                var col = gameObject.AddComponent<SphereCollider>();
                col.radius = 0.05f;
            }
        }
        
        protected virtual void Start()
        {
            lastPosition = transform.position;
        }
        
        protected virtual void Update()
        {
            // Check if moving (for cat attraction)
            bool isMoving = Vector3.Distance(transform.position, lastPosition) > 0.01f;
            
            if (isMoving && !wasMoving)
            {
                OnStartedMoving();
            }
            else if (!isMoving && wasMoving)
            {
                OnStoppedMoving();
            }
            
            wasMoving = isMoving;
            lastPosition = transform.position;
        }
        
        protected virtual void OnStartedMoving()
        {
            // Notify nearby cats
            NotifyNearbyCats();
        }
        
        protected virtual void OnStoppedMoving()
        {
            // Cat might lose interest
        }
        
        protected void NotifyNearbyCats()
        {
            var cats = FindObjectsOfType<BehaviorTree>();
            foreach (var cat in cats)
            {
                float distance = Vector3.Distance(transform.position, cat.transform.position);
                if (distance <= attractionRadius)
                {
                    cat.OnToyDetected(transform.position);
                }
            }
        }
        
        public virtual void OnGrabbed(Transform hand)
        {
            isBeingHeld = true;
            if (rb != null)
            {
                rb.isKinematic = true;
            }
            transform.SetParent(hand);
            transform.localPosition = Vector3.zero;
        }
        
        public virtual void OnReleased(Vector3 velocity)
        {
            isBeingHeld = false;
            transform.SetParent(null);
            
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.linearVelocity = velocity * throwForceMultiplier;
            }
            
            PlaySound(interactionSounds);
            NotifyNearbyCats();
        }
        
        public virtual void OnCatInteract()
        {
            isBeingPlayedWith = true;
            PlaySound(catchSounds);
            
            // Add some random motion when cat bats at it
            if (rb != null && !isBeingHeld)
            {
                Vector3 randomDir = new Vector3(
                    Random.Range(-1f, 1f),
                    Random.Range(0.2f, 0.5f),
                    Random.Range(-1f, 1f)
                ).normalized;
                rb.AddForce(randomDir * 2f, ForceMode.Impulse);
            }
        }
        
        public virtual void OnCatLostInterest()
        {
            isBeingPlayedWith = false;
        }
        
        protected void PlaySound(AudioClip[] clips)
        {
            if (audioSource != null && clips != null && clips.Length > 0)
            {
                audioSource.PlayOneShot(clips[Random.Range(0, clips.Length)]);
            }
        }
        
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, attractionRadius);
        }
    }
}
