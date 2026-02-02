using UnityEngine;
using System;

namespace VirtualCat.Core
{
    [Serializable]
    public class Need
    {
        public string name;
        [Range(0f, 100f)] public float value = 50f;
        public float decayRate = 1f;        // Points lost per minute
        public float criticalThreshold = 20f;
        public float satisfiedThreshold = 80f;
        
        public bool IsCritical => value <= criticalThreshold;
        public bool IsSatisfied => value >= satisfiedThreshold;
        public float Normalized => value / 100f;
    }
    
    public class NeedsSystem : MonoBehaviour
    {
        [Header("Needs")]
        public Need hunger = new Need { name = "Hunger", value = 70f, decayRate = 2f };
        public Need energy = new Need { name = "Energy", value = 80f, decayRate = 1.5f };
        public Need boredom = new Need { name = "Boredom", value = 30f, decayRate = 3f };
        public Need affection = new Need { name = "Affection", value = 60f, decayRate = 1f };
        public Need comfort = new Need { name = "Comfort", value = 70f, decayRate = 0.5f };
        
        [Header("Activity Modifiers")]
        public float sleepEnergyGain = 5f;      // Per minute while sleeping
        public float playBoredomReduction = 10f; // Per minute while playing
        public float playEnergyDrain = 3f;       // Per minute while playing
        public float petAffectionGain = 15f;     // Per minute while being petted
        public float eatHungerGain = 50f;        // Per eating session
        
        [Header("State")]
        public bool isSleeping;
        public bool isPlaying;
        public bool isBeingPetted;
        public bool isInComfortZone;
        
        public event Action<Need> OnNeedCritical;
        public event Action<Need> OnNeedSatisfied;
        
        private Need[] allNeeds;
        
        void Awake()
        {
            allNeeds = new Need[] { hunger, energy, boredom, affection, comfort };
        }
        
        void Update()
        {
            float deltaMinutes = Time.deltaTime / 60f;
            
            // Natural decay
            foreach (var need in allNeeds)
            {
                float previousValue = need.value;
                
                // Hunger always decays (cat gets hungrier)
                if (need == hunger)
                {
                    need.value = Mathf.Max(0, need.value - need.decayRate * deltaMinutes);
                }
                // Boredom increases unless playing
                else if (need == boredom)
                {
                    if (!isPlaying)
                        need.value = Mathf.Min(100, need.value + need.decayRate * deltaMinutes);
                }
                // Energy decays faster when active
                else if (need == energy)
                {
                    if (!isSleeping)
                    {
                        float drain = isPlaying ? playEnergyDrain : need.decayRate;
                        need.value = Mathf.Max(0, need.value - drain * deltaMinutes);
                    }
                }
                // Affection decays slowly
                else if (need == affection)
                {
                    if (!isBeingPetted)
                        need.value = Mathf.Max(0, need.value - need.decayRate * deltaMinutes);
                }
                // Comfort based on environment
                else if (need == comfort)
                {
                    if (!isInComfortZone)
                        need.value = Mathf.Max(0, need.value - need.decayRate * deltaMinutes);
                }
                
                // Check thresholds
                CheckThresholds(need, previousValue);
            }
            
            // Activity effects
            ApplyActivityEffects(deltaMinutes);
        }
        
        void ApplyActivityEffects(float deltaMinutes)
        {
            if (isSleeping)
            {
                energy.value = Mathf.Min(100, energy.value + sleepEnergyGain * deltaMinutes);
            }
            
            if (isPlaying)
            {
                boredom.value = Mathf.Max(0, boredom.value - playBoredomReduction * deltaMinutes);
            }
            
            if (isBeingPetted)
            {
                affection.value = Mathf.Min(100, affection.value + petAffectionGain * deltaMinutes);
                boredom.value = Mathf.Max(0, boredom.value - 2f * deltaMinutes);
            }
            
            if (isInComfortZone)
            {
                comfort.value = Mathf.Min(100, comfort.value + 3f * deltaMinutes);
            }
        }
        
        void CheckThresholds(Need need, float previousValue)
        {
            // Crossed into critical
            if (need.IsCritical && previousValue > need.criticalThreshold)
            {
                OnNeedCritical?.Invoke(need);
            }
            // Crossed into satisfied
            if (need.IsSatisfied && previousValue < need.satisfiedThreshold)
            {
                OnNeedSatisfied?.Invoke(need);
            }
        }
        
        public void Feed()
        {
            hunger.value = Mathf.Min(100, hunger.value + eatHungerGain);
        }
        
        public Need GetMostUrgentNeed()
        {
            Need mostUrgent = null;
            float lowestValue = float.MaxValue;
            
            foreach (var need in allNeeds)
            {
                if (need.value < lowestValue)
                {
                    lowestValue = need.value;
                    mostUrgent = need;
                }
            }
            
            return mostUrgent;
        }
        
        public float GetOverallWellbeing()
        {
            float total = 0;
            foreach (var need in allNeeds)
            {
                total += need.Normalized;
            }
            return total / allNeeds.Length;
        }
    }
}
