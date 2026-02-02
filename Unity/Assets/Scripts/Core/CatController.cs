using UnityEngine;
using VirtualCat.AI;
using VirtualCat.Movement;
using VirtualCat.Interaction;

namespace VirtualCat.Core
{
    /// <summary>
    /// Main controller that initializes and coordinates all cat subsystems.
    /// Attach this to the root cat GameObject.
    /// </summary>
    [RequireComponent(typeof(NeedsSystem))]
    [RequireComponent(typeof(EmotionSystem))]
    public class CatController : MonoBehaviour
    {
        [Header("Cat Identity")]
        public string catName = "Whiskers";
        public CatPersonality personality = CatPersonality.Balanced;
        
        [Header("Subsystems")]
        public NeedsSystem needs;
        public EmotionSystem emotions;
        public BehaviorTree behavior;
        public EnvironmentScanner environment;
        public CatLocomotion locomotion;
        public ProceduralAnimation proceduralAnim;
        public PlayerInteraction interaction;
        
        [Header("Visual")]
        public Animator animator;
        public SkinnedMeshRenderer bodyRenderer;
        public Material[] furMaterials; // Different coat colors
        
        [Header("Debug")]
        public bool showDebugUI = true;
        
        public enum CatPersonality
        {
            Shy,        // More easily scared, slower to warm up
            Balanced,   // Normal cat behavior
            Playful,    // More energetic, loves play
            Lazy,       // Sleeps more, less active
            Affectionate // Very social, seeks pets often
        }
        
        void Awake()
        {
            // Get or add required components
            needs = GetComponent<NeedsSystem>() ?? gameObject.AddComponent<NeedsSystem>();
            emotions = GetComponent<EmotionSystem>() ?? gameObject.AddComponent<EmotionSystem>();
            
            // Get optional components
            if (behavior == null) behavior = GetComponent<BehaviorTree>();
            if (environment == null) environment = GetComponent<EnvironmentScanner>();
            if (locomotion == null) locomotion = GetComponent<CatLocomotion>();
            if (proceduralAnim == null) proceduralAnim = GetComponent<ProceduralAnimation>();
            if (interaction == null) interaction = GetComponent<PlayerInteraction>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }
        
        void Start()
        {
            ApplyPersonality();
            
            // Wire up cross-references
            if (emotions != null) emotions.needs = needs;
            if (behavior != null)
            {
                behavior.needs = needs;
                behavior.emotions = emotions;
                behavior.environment = environment;
                behavior.locomotion = locomotion;
            }
            if (proceduralAnim != null) proceduralAnim.emotions = emotions;
            if (interaction != null)
            {
                interaction.needs = needs;
                interaction.emotions = emotions;
                interaction.behavior = behavior;
                interaction.proceduralAnim = proceduralAnim;
                interaction.locomotion = locomotion;
            }
            
            Debug.Log($"Virtual Cat '{catName}' initialized with {personality} personality");
        }
        
        void ApplyPersonality()
        {
            switch (personality)
            {
                case CatPersonality.Shy:
                    needs.affection.decayRate = 0.5f; // Less social need
                    emotions.playfulEnergyThreshold = 80f; // Needs more energy to play
                    break;
                    
                case CatPersonality.Playful:
                    needs.boredom.decayRate = 5f; // Gets bored faster
                    needs.energy.decayRate = 1f; // More stamina
                    emotions.playfulEnergyThreshold = 40f; // Plays with less energy
                    break;
                    
                case CatPersonality.Lazy:
                    needs.energy.decayRate = 2.5f; // Tires faster
                    needs.boredom.decayRate = 1f; // Doesn't mind being idle
                    emotions.sleepyEnergyThreshold = 50f; // Gets sleepy sooner
                    break;
                    
                case CatPersonality.Affectionate:
                    needs.affection.decayRate = 2f; // Needs more social time
                    needs.affection.criticalThreshold = 30f; // Gets lonely easier
                    break;
                    
                case CatPersonality.Balanced:
                default:
                    // Use default values
                    break;
            }
        }
        
        // Public API for external control
        
        public void SetCoatColor(int materialIndex)
        {
            if (bodyRenderer != null && furMaterials != null && 
                materialIndex >= 0 && materialIndex < furMaterials.Length)
            {
                bodyRenderer.material = furMaterials[materialIndex];
            }
        }
        
        public void PlaceFoodBowl(Vector3 position)
        {
            if (environment != null)
                environment.PlaceFoodBowl(position);
        }
        
        public void PlaceWaterBowl(Vector3 position)
        {
            if (environment != null)
                environment.PlaceWaterBowl(position);
        }
        
        public void PlaceCatBed(Vector3 position)
        {
            if (environment != null)
                environment.PlaceCatBed(position);
        }
        
        public void CallCat()
        {
            if (interaction != null)
                interaction.OnCalledByName();
        }
        
        public void TeleportTo(Vector3 position)
        {
            if (locomotion != null && locomotion.agent != null)
            {
                locomotion.agent.Warp(position);
            }
            else
            {
                transform.position = position;
            }
        }
        
        public string GetStatusString()
        {
            string status = $"=== {catName} ===\n";
            status += $"Emotion: {emotions?.currentEmotion.emotion}\n";
            status += $"Behavior: {behavior?.currentBehavior.behavior}\n";
            status += $"---\n";
            status += $"Hunger: {needs?.hunger.value:F0}%\n";
            status += $"Energy: {needs?.energy.value:F0}%\n";
            status += $"Boredom: {needs?.boredom.value:F0}%\n";
            status += $"Affection: {needs?.affection.value:F0}%\n";
            status += $"Comfort: {needs?.comfort.value:F0}%\n";
            return status;
        }
        
        void OnGUI()
        {
            if (!showDebugUI) return;
            
            GUILayout.BeginArea(new Rect(10, 10, 200, 300));
            GUILayout.Box(GetStatusString());
            GUILayout.EndArea();
        }
    }
}
