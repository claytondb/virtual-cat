using UnityEngine;
using VirtualCat.Core;
using VirtualCat.AI;

namespace VirtualCat.Interaction
{
    /// <summary>
    /// Food or water dish that can be placed and filled.
    /// Cats will come to eat/drink when hungry/thirsty.
    /// </summary>
    public class FoodDish : MonoBehaviour
    {
        [Header("Dish Type")]
        public DishType dishType = DishType.Food;
        
        [Header("Contents")]
        [Range(0f, 100f)]
        public float fillLevel = 100f;
        public float maxFillLevel = 100f;
        public float consumptionRate = 10f; // Per eating session
        
        [Header("Visuals")]
        public Transform foodContents;
        public Renderer dishRenderer;
        public Color emptyColor = new Color(0.8f, 0.8f, 0.8f);
        public Color fullColorFood = new Color(0.6f, 0.4f, 0.2f);
        public Color fullColorWater = new Color(0.3f, 0.5f, 0.8f);
        
        [Header("Audio")]
        public AudioClip eatingSound;
        public AudioClip drinkingSound;
        public AudioClip fillSound;
        
        [Header("State")]
        public bool isBeingUsed = false;
        public CatController currentUser;
        
        public enum DishType
        {
            Food,
            Water
        }
        
        private AudioSource audioSource;
        private float initialFoodScale;
        
        void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.spatialBlend = 1f;
            }
            
            if (foodContents != null)
            {
                initialFoodScale = foodContents.localScale.y;
            }
        }
        
        void Start()
        {
            // Register location with environment scanners
            RegisterWithEnvironment();
            UpdateVisuals();
        }
        
        void RegisterWithEnvironment()
        {
            var scanners = FindObjectsOfType<EnvironmentScanner>();
            foreach (var scanner in scanners)
            {
                if (dishType == DishType.Food)
                {
                    scanner.PlaceFoodBowl(transform.position);
                }
                else
                {
                    scanner.PlaceWaterBowl(transform.position);
                }
            }
        }
        
        void Update()
        {
            if (isBeingUsed && currentUser != null)
            {
                // Consume contents
                float consumed = consumptionRate * Time.deltaTime;
                fillLevel = Mathf.Max(0, fillLevel - consumed);
                UpdateVisuals();
                
                if (fillLevel <= 0)
                {
                    OnDishEmpty();
                }
            }
        }
        
        public void StartUsing(CatController cat)
        {
            if (fillLevel <= 0) return;
            
            isBeingUsed = true;
            currentUser = cat;
            
            // Play appropriate sound
            AudioClip clip = dishType == DishType.Food ? eatingSound : drinkingSound;
            if (audioSource != null && clip != null)
            {
                audioSource.clip = clip;
                audioSource.loop = true;
                audioSource.Play();
            }
            
            // Update cat's needs tracking
            if (cat.needs != null)
            {
                if (dishType == DishType.Food)
                {
                    // Hunger will be satisfied when done eating
                }
            }
            
            // Notify memory system
            var memory = cat.GetComponent<MemorySystem>();
            if (memory != null)
            {
                memory.LearnLocation(dishType == DishType.Food ? "food" : "water", transform.position);
            }
        }
        
        public void StopUsing()
        {
            if (currentUser != null)
            {
                // Apply the food/water benefit
                if (currentUser.needs != null)
                {
                    if (dishType == DishType.Food)
                    {
                        currentUser.needs.Feed();
                    }
                    // Water would similarly reduce thirst if we add that need
                }
                
                // Notify memory system
                var memory = currentUser.GetComponent<MemorySystem>();
                if (memory != null)
                {
                    memory.OnFed();
                }
            }
            
            isBeingUsed = false;
            currentUser = null;
            
            if (audioSource != null)
            {
                audioSource.Stop();
            }
        }
        
        void OnDishEmpty()
        {
            StopUsing();
            Debug.Log($"{dishType} dish is empty!");
        }
        
        public void Refill()
        {
            fillLevel = maxFillLevel;
            UpdateVisuals();
            
            if (audioSource != null && fillSound != null)
            {
                audioSource.PlayOneShot(fillSound);
            }
            
            Debug.Log($"{dishType} dish refilled!");
        }
        
        void UpdateVisuals()
        {
            float normalizedFill = fillLevel / maxFillLevel;
            
            // Scale food contents
            if (foodContents != null)
            {
                Vector3 scale = foodContents.localScale;
                scale.y = initialFoodScale * normalizedFill;
                foodContents.localScale = scale;
                
                // Hide if empty
                foodContents.gameObject.SetActive(fillLevel > 0);
            }
            
            // Update dish color
            if (dishRenderer != null)
            {
                Color targetColor = dishType == DishType.Food ? fullColorFood : fullColorWater;
                dishRenderer.material.color = Color.Lerp(emptyColor, targetColor, normalizedFill);
            }
        }
        
        public bool HasContents()
        {
            return fillLevel > 0;
        }
        
        public float GetFillPercentage()
        {
            return fillLevel / maxFillLevel;
        }
        
        // Called when player interacts (pinch gesture on dish)
        public void OnPlayerInteract()
        {
            if (fillLevel < maxFillLevel * 0.5f)
            {
                Refill();
            }
        }
        
        void OnDrawGizmosSelected()
        {
            Gizmos.color = dishType == DishType.Food ? 
                new Color(0.6f, 0.4f, 0.2f, 0.5f) : 
                new Color(0.3f, 0.5f, 0.8f, 0.5f);
            Gizmos.DrawCylinder(transform.position, Quaternion.identity, 0.1f, 0.03f);
        }
    }
}
