using UnityEngine;
using System;

namespace VirtualCat.Core
{
    public enum CatEmotion
    {
        Content,
        Happy,
        Playful,
        Curious,
        Sleepy,
        Hungry,
        Anxious,
        Scared,
        Affectionate,
        Grumpy,
        Excited
    }
    
    [Serializable]
    public class EmotionState
    {
        public CatEmotion emotion;
        public float intensity; // 0-1
        public float duration;  // How long in this state
    }
    
    public class EmotionSystem : MonoBehaviour
    {
        [Header("References")]
        public NeedsSystem needs;
        
        [Header("Current State")]
        public EmotionState currentEmotion;
        public EmotionState secondaryEmotion; // Cats can feel multiple things
        
        [Header("Thresholds")]
        public float playfulEnergyThreshold = 60f;
        public float sleepyEnergyThreshold = 30f;
        public float hungryThreshold = 30f;
        public float affectionateThreshold = 40f;
        
        [Header("External Factors")]
        public bool playerNearby;
        public bool strangerNearby;
        public bool loudNoise;
        public bool newObject;
        public float environmentBrightness = 0.5f;
        
        public event Action<CatEmotion, CatEmotion> OnEmotionChanged;
        
        private float emotionTimer;
        private float evaluationInterval = 0.5f;
        
        void Start()
        {
            if (needs == null)
                needs = GetComponent<NeedsSystem>();
                
            currentEmotion = new EmotionState { emotion = CatEmotion.Content, intensity = 0.5f };
        }
        
        void Update()
        {
            emotionTimer += Time.deltaTime;
            currentEmotion.duration += Time.deltaTime;
            
            if (emotionTimer >= evaluationInterval)
            {
                emotionTimer = 0;
                EvaluateEmotion();
            }
        }
        
        void EvaluateEmotion()
        {
            CatEmotion previousEmotion = currentEmotion.emotion;
            CatEmotion newEmotion = CalculateEmotion(out float intensity);
            
            // Emotions have inertia - don't switch too rapidly
            if (newEmotion != currentEmotion.emotion)
            {
                // Strong emotions override quickly, subtle ones take time
                bool shouldSwitch = intensity > 0.7f || currentEmotion.duration > 5f;
                
                if (shouldSwitch)
                {
                    currentEmotion.emotion = newEmotion;
                    currentEmotion.intensity = intensity;
                    currentEmotion.duration = 0;
                    
                    OnEmotionChanged?.Invoke(previousEmotion, newEmotion);
                }
            }
            else
            {
                // Same emotion, update intensity
                currentEmotion.intensity = Mathf.Lerp(currentEmotion.intensity, intensity, 0.1f);
            }
        }
        
        CatEmotion CalculateEmotion(out float intensity)
        {
            intensity = 0.5f;
            
            // Fear overrides everything
            if (loudNoise || strangerNearby)
            {
                intensity = loudNoise ? 0.9f : 0.6f;
                return CatEmotion.Scared;
            }
            
            // Curiosity for new things
            if (newObject && needs.energy.value > 40)
            {
                intensity = 0.7f;
                return CatEmotion.Curious;
            }
            
            // Critical needs take priority
            if (needs.hunger.IsCritical)
            {
                intensity = 1f - (needs.hunger.value / needs.hunger.criticalThreshold);
                return CatEmotion.Hungry;
            }
            
            if (needs.energy.value < sleepyEnergyThreshold)
            {
                intensity = 1f - (needs.energy.value / sleepyEnergyThreshold);
                return CatEmotion.Sleepy;
            }
            
            // Social emotions
            if (playerNearby && needs.affection.value < affectionateThreshold)
            {
                intensity = 0.8f;
                return CatEmotion.Affectionate;
            }
            
            // Playfulness when energetic and bored
            if (needs.energy.value > playfulEnergyThreshold && needs.boredom.value > 50)
            {
                intensity = (needs.boredom.value / 100f) * (needs.energy.value / 100f);
                return CatEmotion.Playful;
            }
            
            // Grumpy if multiple needs unmet
            int unmetNeeds = 0;
            if (needs.hunger.value < 40) unmetNeeds++;
            if (needs.comfort.value < 40) unmetNeeds++;
            if (needs.affection.value < 30) unmetNeeds++;
            
            if (unmetNeeds >= 2)
            {
                intensity = 0.6f;
                return CatEmotion.Grumpy;
            }
            
            // Happy if needs are well met
            float wellbeing = needs.GetOverallWellbeing();
            if (wellbeing > 0.7f)
            {
                intensity = wellbeing;
                return playerNearby ? CatEmotion.Happy : CatEmotion.Content;
            }
            
            // Default content
            intensity = wellbeing;
            return CatEmotion.Content;
        }
        
        // External triggers
        public void OnLoudNoise(Vector3 direction, float volume)
        {
            loudNoise = true;
            Invoke(nameof(ClearLoudNoise), 3f);
        }
        
        void ClearLoudNoise() => loudNoise = false;
        
        public void OnNewObjectDetected()
        {
            newObject = true;
            Invoke(nameof(ClearNewObject), 30f);
        }
        
        void ClearNewObject() => newObject = false;
        
        public void SetPlayerNearby(bool nearby)
        {
            playerNearby = nearby;
        }
        
        // Animation helpers
        public float GetPupilDilation()
        {
            // Dilated when excited, curious, scared, or in low light
            switch (currentEmotion.emotion)
            {
                case CatEmotion.Scared: return 0.9f;
                case CatEmotion.Excited: return 0.8f;
                case CatEmotion.Playful: return 0.7f;
                case CatEmotion.Curious: return 0.7f;
                case CatEmotion.Sleepy: return 0.2f;
                default: return 0.5f - (environmentBrightness * 0.3f);
            }
        }
        
        public float GetEarRotation()
        {
            // Forward = alert/curious, Back = scared/grumpy, Relaxed = content
            switch (currentEmotion.emotion)
            {
                case CatEmotion.Scared: return -0.8f;
                case CatEmotion.Grumpy: return -0.5f;
                case CatEmotion.Curious: return 0.8f;
                case CatEmotion.Playful: return 0.6f;
                case CatEmotion.Sleepy: return 0f;
                default: return 0.2f;
            }
        }
        
        public float GetTailActivity()
        {
            // High = active/agitated, Low = calm/sleepy
            switch (currentEmotion.emotion)
            {
                case CatEmotion.Scared: return 1f;  // Puffed/thrashing
                case CatEmotion.Playful: return 0.8f;
                case CatEmotion.Excited: return 0.9f;
                case CatEmotion.Grumpy: return 0.6f; // Twitching
                case CatEmotion.Sleepy: return 0.1f;
                case CatEmotion.Content: return 0.2f;
                default: return 0.3f;
            }
        }
    }
}
