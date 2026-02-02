using UnityEngine;
using VirtualCat.AI;
using VirtualCat.Core;

namespace VirtualCat.Interaction
{
    /// <summary>
    /// A cardboard box the cat can jump into and hide in.
    /// Cats find boxes irresistible and feel safe inside them.
    /// </summary>
    public class CardboardBox : MonoBehaviour
    {
        [Header("Box Settings")]
        public Vector3 boxSize = new Vector3(0.4f, 0.25f, 0.35f);
        public Transform entryPoint;
        public Transform insidePoint;
        
        [Header("Cat Behavior")]
        public float comfortBonus = 20f;     // Bonus to comfort while inside
        public float hidingEffectiveness = 0.9f; // How well it hides the cat
        public float attractionRadius = 1.5f;
        
        [Header("State")]
        public bool isCatInside = false;
        public CatController occupant;
        
        [Header("Audio")]
        public AudioClip enterSound;
        public AudioClip exitSound;
        public AudioClip scratchSound;
        
        private AudioSource audioSource;
        private BoxCollider boxCollider;
        
        void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
            }
            
            boxCollider = GetComponent<BoxCollider>();
            if (boxCollider == null)
            {
                boxCollider = gameObject.AddComponent<BoxCollider>();
                boxCollider.size = boxSize;
                boxCollider.center = new Vector3(0, boxSize.y / 2f, 0);
            }
            
            // Create entry and inside points if not assigned
            if (entryPoint == null)
            {
                var entry = new GameObject("EntryPoint");
                entry.transform.parent = transform;
                entry.transform.localPosition = new Vector3(0, 0.05f, boxSize.z / 2f + 0.1f);
                entryPoint = entry.transform;
            }
            
            if (insidePoint == null)
            {
                var inside = new GameObject("InsidePoint");
                inside.transform.parent = transform;
                inside.transform.localPosition = new Vector3(0, 0.05f, 0);
                insidePoint = inside.transform;
            }
        }
        
        void Start()
        {
            // Register as hiding spot and comfort spot
            var scanners = FindObjectsOfType<EnvironmentScanner>();
            foreach (var scanner in scanners)
            {
                scanner.hidingSpots.Add(insidePoint.position);
                scanner.comfortSpots.Add(insidePoint.position);
            }
        }
        
        void OnTriggerEnter(Collider other)
        {
            var cat = other.GetComponent<CatController>();
            if (cat != null && !isCatInside)
            {
                OnCatEntered(cat);
            }
        }
        
        void OnTriggerExit(Collider other)
        {
            var cat = other.GetComponent<CatController>();
            if (cat != null && cat == occupant)
            {
                OnCatExited();
            }
        }
        
        void OnCatEntered(CatController cat)
        {
            isCatInside = true;
            occupant = cat;
            
            // Boost comfort
            if (cat.needs != null)
            {
                cat.needs.isInComfortZone = true;
            }
            
            // Play enter sound
            if (audioSource != null && enterSound != null)
            {
                audioSource.PlayOneShot(enterSound);
            }
            
            Debug.Log($"{cat.catName} entered the box!");
        }
        
        void OnCatExited()
        {
            if (occupant != null && occupant.needs != null)
            {
                occupant.needs.isInComfortZone = false;
            }
            
            isCatInside = false;
            occupant = null;
            
            // Play exit sound
            if (audioSource != null && exitSound != null)
            {
                audioSource.PlayOneShot(exitSound);
            }
        }
        
        public Vector3 GetEntryPosition()
        {
            return entryPoint != null ? entryPoint.position : transform.position;
        }
        
        public Vector3 GetInsidePosition()
        {
            return insidePoint != null ? insidePoint.position : transform.position;
        }
        
        public bool IsOccupied()
        {
            return isCatInside;
        }
        
        // Called when cat scratches inside the box
        public void OnCatScratch()
        {
            if (audioSource != null && scratchSound != null)
            {
                audioSource.PlayOneShot(scratchSound);
            }
        }
        
        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.6f, 0.4f, 0.2f, 0.5f);
            Gizmos.DrawCube(transform.position + Vector3.up * boxSize.y / 2f, boxSize);
            
            Gizmos.color = Color.green;
            if (entryPoint != null)
                Gizmos.DrawWireSphere(entryPoint.position, 0.1f);
            
            Gizmos.color = Color.blue;
            if (insidePoint != null)
                Gizmos.DrawWireSphere(insidePoint.position, 0.1f);
        }
    }
}
