using UnityEngine;
using System;
using System.Collections.Generic;
using VirtualCat.Core;

namespace VirtualCat.AI
{
    public enum CatBehavior
    {
        Idle,
        Walking,
        Running,
        Sleeping,
        Grooming,
        Playing,
        Eating,
        Drinking,
        SeekingFood,
        SeekingComfort,
        SeekingPlayer,
        Exploring,
        Investigating,
        Affectionate,
        Startled,
        Hiding,
        Stretching,
        Scratching,
        Jumping
    }
    
    [Serializable]
    public class BehaviorState
    {
        public CatBehavior behavior;
        public float duration;
        public float priority;
        public bool canBeInterrupted = true;
    }
    
    public class BehaviorTree : MonoBehaviour
    {
        [Header("References")]
        public NeedsSystem needs;
        public EmotionSystem emotions;
        public EnvironmentScanner environment;
        public CatLocomotion locomotion;
        
        [Header("Current State")]
        public BehaviorState currentBehavior;
        public Vector3 targetPosition;
        public Transform targetObject;
        
        [Header("Timing")]
        public float minBehaviorDuration = 3f;
        public float maxBehaviorDuration = 60f;
        private float behaviorTimer;
        private float decisionInterval = 1f;
        private float decisionTimer;
        
        [Header("Debug")]
        public bool showDebugInfo = true;
        
        public event Action<CatBehavior, CatBehavior> OnBehaviorChanged;
        
        void Start()
        {
            currentBehavior = new BehaviorState { behavior = CatBehavior.Idle };
            
            // Subscribe to events
            if (needs != null)
            {
                needs.OnNeedCritical += OnCriticalNeed;
            }
            if (emotions != null)
            {
                emotions.OnEmotionChanged += OnEmotionChanged;
            }
        }
        
        void Update()
        {
            behaviorTimer += Time.deltaTime;
            decisionTimer += Time.deltaTime;
            currentBehavior.duration += Time.deltaTime;
            
            // Periodic decision making
            if (decisionTimer >= decisionInterval)
            {
                decisionTimer = 0;
                EvaluateBehavior();
            }
            
            // Execute current behavior
            ExecuteBehavior();
        }
        
        void EvaluateBehavior()
        {
            // Don't switch too quickly unless interrupted
            if (currentBehavior.duration < minBehaviorDuration && currentBehavior.canBeInterrupted == false)
                return;
            
            CatBehavior newBehavior = SelectBestBehavior();
            
            if (newBehavior != currentBehavior.behavior)
            {
                TransitionTo(newBehavior);
            }
        }
        
        CatBehavior SelectBestBehavior()
        {
            // Priority 1: React to fear/danger
            if (emotions.currentEmotion.emotion == CatEmotion.Scared)
            {
                return CatBehavior.Hiding;
            }
            
            // Priority 2: Critical needs
            if (needs.hunger.IsCritical)
            {
                if (environment.foodBowlLocation != Vector3.zero)
                    return CatBehavior.SeekingFood;
            }
            
            if (needs.energy.IsCritical)
            {
                return CatBehavior.Sleeping;
            }
            
            // Priority 3: Emotional drives
            switch (emotions.currentEmotion.emotion)
            {
                case CatEmotion.Sleepy:
                    if (currentBehavior.behavior != CatBehavior.Sleeping)
                        return CatBehavior.SeekingComfort;
                    break;
                    
                case CatEmotion.Playful:
                    if (environment.playerTransform != null)
                        return CatBehavior.Playing;
                    return CatBehavior.Exploring;
                    
                case CatEmotion.Affectionate:
                    if (environment.playerTransform != null)
                        return CatBehavior.SeekingPlayer;
                    break;
                    
                case CatEmotion.Curious:
                    return CatBehavior.Investigating;
                    
                case CatEmotion.Hungry:
                    return CatBehavior.SeekingFood;
            }
            
            // Priority 4: Routine behaviors based on time in current behavior
            if (currentBehavior.duration > maxBehaviorDuration)
            {
                return SelectRoutineBehavior();
            }
            
            // Stay in current behavior
            return currentBehavior.behavior;
        }
        
        CatBehavior SelectRoutineBehavior()
        {
            // Weighted random selection based on needs
            List<(CatBehavior, float)> options = new List<(CatBehavior, float)>();
            
            // Always options
            options.Add((CatBehavior.Idle, 10f));
            options.Add((CatBehavior.Walking, 15f));
            options.Add((CatBehavior.Grooming, 10f));
            
            // Conditional options
            if (needs.energy.value < 50)
                options.Add((CatBehavior.Sleeping, 20f));
            if (needs.boredom.value > 40)
                options.Add((CatBehavior.Exploring, 25f));
            if (needs.hunger.value < 60)
                options.Add((CatBehavior.SeekingFood, 15f));
            if (environment.playerTransform != null && needs.affection.value < 50)
                options.Add((CatBehavior.SeekingPlayer, 20f));
            
            // Random activities
            options.Add((CatBehavior.Stretching, 5f));
            options.Add((CatBehavior.Scratching, 5f));
            
            return WeightedRandom(options);
        }
        
        CatBehavior WeightedRandom(List<(CatBehavior, float)> options)
        {
            float total = 0;
            foreach (var opt in options)
                total += opt.Item2;
            
            float roll = UnityEngine.Random.Range(0, total);
            float cumulative = 0;
            
            foreach (var opt in options)
            {
                cumulative += opt.Item2;
                if (roll <= cumulative)
                    return opt.Item1;
            }
            
            return CatBehavior.Idle;
        }
        
        void TransitionTo(CatBehavior newBehavior)
        {
            CatBehavior oldBehavior = currentBehavior.behavior;
            
            // Exit current behavior
            ExitBehavior(oldBehavior);
            
            // Setup new behavior
            currentBehavior.behavior = newBehavior;
            currentBehavior.duration = 0;
            currentBehavior.canBeInterrupted = true;
            
            // Enter new behavior
            EnterBehavior(newBehavior);
            
            OnBehaviorChanged?.Invoke(oldBehavior, newBehavior);
            
            if (showDebugInfo)
                Debug.Log($"Cat: {oldBehavior} -> {newBehavior}");
        }
        
        void EnterBehavior(CatBehavior behavior)
        {
            switch (behavior)
            {
                case CatBehavior.Sleeping:
                    needs.isSleeping = true;
                    targetPosition = environment.GetComfortSpot();
                    locomotion.MoveTo(targetPosition);
                    break;
                    
                case CatBehavior.SeekingFood:
                    targetPosition = environment.foodBowlLocation;
                    locomotion.MoveTo(targetPosition);
                    break;
                    
                case CatBehavior.SeekingPlayer:
                    if (environment.playerTransform != null)
                    {
                        targetObject = environment.playerTransform;
                        locomotion.MoveToTarget(targetObject, 0.5f);
                    }
                    break;
                    
                case CatBehavior.Exploring:
                    targetPosition = environment.GetRandomWalkablePoint();
                    locomotion.MoveTo(targetPosition);
                    break;
                    
                case CatBehavior.Playing:
                    needs.isPlaying = true;
                    break;
                    
                case CatBehavior.Investigating:
                    if (environment.lastInterestPoint != Vector3.zero)
                    {
                        targetPosition = environment.lastInterestPoint;
                        locomotion.MoveTo(targetPosition);
                    }
                    break;
                    
                case CatBehavior.SeekingComfort:
                    targetPosition = environment.GetComfortSpot();
                    locomotion.MoveTo(targetPosition);
                    break;
                    
                case CatBehavior.Hiding:
                    targetPosition = environment.GetHidingSpot();
                    locomotion.RunTo(targetPosition);
                    currentBehavior.canBeInterrupted = false;
                    break;
            }
        }
        
        void ExitBehavior(CatBehavior behavior)
        {
            switch (behavior)
            {
                case CatBehavior.Sleeping:
                    needs.isSleeping = false;
                    break;
                    
                case CatBehavior.Playing:
                    needs.isPlaying = false;
                    break;
                    
                case CatBehavior.Eating:
                    needs.Feed();
                    break;
            }
        }
        
        void ExecuteBehavior()
        {
            switch (currentBehavior.behavior)
            {
                case CatBehavior.Idle:
                    ExecuteIdle();
                    break;
                    
                case CatBehavior.SeekingFood:
                    if (locomotion.HasArrived)
                        TransitionTo(CatBehavior.Eating);
                    break;
                    
                case CatBehavior.SeekingPlayer:
                    if (locomotion.HasArrived)
                        TransitionTo(CatBehavior.Affectionate);
                    break;
                    
                case CatBehavior.SeekingComfort:
                    if (locomotion.HasArrived)
                        TransitionTo(CatBehavior.Sleeping);
                    break;
                    
                case CatBehavior.Eating:
                    if (currentBehavior.duration > 15f || needs.hunger.IsSatisfied)
                        TransitionTo(CatBehavior.Idle);
                    break;
                    
                case CatBehavior.Sleeping:
                    if (needs.energy.IsSatisfied || currentBehavior.duration > 300f)
                        TransitionTo(CatBehavior.Stretching);
                    break;
                    
                case CatBehavior.Exploring:
                    if (locomotion.HasArrived)
                    {
                        // Pick new destination or switch to idle
                        if (UnityEngine.Random.value > 0.3f)
                        {
                            targetPosition = environment.GetRandomWalkablePoint();
                            locomotion.MoveTo(targetPosition);
                        }
                        else
                        {
                            TransitionTo(CatBehavior.Idle);
                        }
                    }
                    break;
                    
                case CatBehavior.Hiding:
                    if (locomotion.HasArrived && emotions.currentEmotion.emotion != CatEmotion.Scared)
                        TransitionTo(CatBehavior.Idle);
                    break;
                    
                case CatBehavior.Stretching:
                case CatBehavior.Grooming:
                case CatBehavior.Scratching:
                    if (currentBehavior.duration > 8f)
                        TransitionTo(CatBehavior.Idle);
                    break;
            }
        }
        
        void ExecuteIdle()
        {
            // Occasional look around, small movements
            // Handled by animation system
        }
        
        // External triggers
        void OnCriticalNeed(Need need)
        {
            // Interrupt current behavior for critical needs
            if (need == needs.hunger)
                TransitionTo(CatBehavior.SeekingFood);
            else if (need == needs.energy)
                TransitionTo(CatBehavior.SeekingComfort);
        }
        
        void OnEmotionChanged(CatEmotion from, CatEmotion to)
        {
            // React to emotional changes
            if (to == CatEmotion.Scared && currentBehavior.canBeInterrupted)
            {
                TransitionTo(CatBehavior.Startled);
            }
        }
        
        public void OnPetted()
        {
            if (currentBehavior.behavior != CatBehavior.Hiding)
            {
                TransitionTo(CatBehavior.Affectionate);
                needs.isBeingPetted = true;
            }
        }
        
        public void OnPettingStopped()
        {
            needs.isBeingPetted = false;
        }
        
        public void OnToyDetected(Vector3 toyPosition)
        {
            if (emotions.currentEmotion.emotion == CatEmotion.Playful ||
                needs.boredom.value > 50)
            {
                environment.lastInterestPoint = toyPosition;
                TransitionTo(CatBehavior.Playing);
            }
        }
    }
}
