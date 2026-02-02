using UnityEngine;
using System;
using System.Collections.Generic;

namespace VirtualCat.Core
{
    /// <summary>
    /// Manages the cat's life cycle from kitten to senior, including:
    /// - Age progression with visual/behavioral changes
    /// - Growth from kitten to adult
    /// - Breeding and pregnancy (for females)
    /// - Kitten birth and raising
    /// </summary>
    public class LifeCycleSystem : MonoBehaviour
    {
        [Header("References")]
        public CatController catController;
        public NeedsSystem needs;
        public MemorySystem memory;
        public Transform catModel;
        
        [Header("Identity")]
        public CatSex sex = CatSex.Female;
        public string geneticId; // For breeding genetics
        
        [Header("Age Settings")]
        public AgeStage currentStage = AgeStage.Kitten;
        public float ageInDays = 0f;
        public float realTimeToGameDayRatio = 0.5f; // 1 real hour = 0.5 game days (so ~2 real days = 1 cat year)
        
        [Header("Life Stage Thresholds (in days)")]
        public float kittenEndAge = 180f;      // 6 months
        public float juniorEndAge = 730f;      // 2 years  
        public float primeEndAge = 2190f;      // 6 years
        public float matureEndAge = 3650f;     // 10 years
        public float seniorEndAge = 5475f;     // 15 years
        public float maxAge = 7300f;           // 20 years (geriatric)
        
        [Header("Physical Growth")]
        public float kittenScale = 0.4f;
        public float adultScale = 1f;
        public AnimationCurve growthCurve; // Maps age to scale
        
        [Header("Breeding")]
        public bool canBreed = true;
        public bool isPregnant = false;
        public float pregnancyProgress = 0f;  // 0-1
        public float pregnancyDurationDays = 63f; // ~63 days for cats
        public int litterSize = 0;
        public List<KittenData> kittens = new List<KittenData>();
        
        [Header("Breeding Cooldowns")]
        public float daysSinceLastBreeding = 0f;
        public float breedingCooldownDays = 90f; // 3 months between litters
        public float matingWindowDays = 7f;
        public bool isInHeat = false;
        
        [Header("Genetics")]
        public CatGenetics genetics;
        
        [Header("Events")]
        public Action<AgeStage, AgeStage> OnAgeStageChanged;
        public Action<int> OnKittensBorn;
        public Action OnPregnancyStart;
        
        public enum CatSex { Male, Female }
        
        public enum AgeStage
        {
            Kitten,     // 0-6 months: Small, playful, learning
            Junior,     // 6mo-2yr: Adolescent, very active
            Prime,      // 2-6 years: Peak physical condition
            Mature,     // 6-10 years: Calmer, established
            Senior,     // 10-15 years: Slowing down
            Geriatric   // 15+ years: Very old, needs extra care
        }
        
        void Start()
        {
            if (growthCurve == null || growthCurve.length == 0)
            {
                CreateDefaultGrowthCurve();
            }
            
            if (genetics == null)
            {
                genetics = GenerateRandomGenetics();
            }
            
            geneticId = Guid.NewGuid().ToString().Substring(0, 8);
            
            UpdatePhysicalAppearance();
        }
        
        void Update()
        {
            // Age progression
            float realHours = Time.deltaTime / 3600f;
            float gameDays = realHours * realTimeToGameDayRatio * 24f; // Convert to game days
            ageInDays += gameDays;
            
            // Check for stage transitions
            UpdateAgeStage();
            
            // Update physical appearance based on age
            UpdatePhysicalAppearance();
            
            // Breeding cycle (females only)
            if (sex == CatSex.Female && canBreed)
            {
                UpdateBreedingCycle(gameDays);
            }
            
            // Pregnancy progression
            if (isPregnant)
            {
                UpdatePregnancy(gameDays);
            }
            
            daysSinceLastBreeding += gameDays;
        }
        
        void CreateDefaultGrowthCurve()
        {
            growthCurve = new AnimationCurve();
            growthCurve.AddKey(0, kittenScale);
            growthCurve.AddKey(kittenEndAge, 0.7f);
            growthCurve.AddKey(juniorEndAge, 0.95f);
            growthCurve.AddKey(primeEndAge, adultScale);
            growthCurve.AddKey(maxAge, adultScale * 0.95f); // Slight shrinkage in old age
        }
        
        void UpdateAgeStage()
        {
            AgeStage newStage = CalculateAgeStage();
            
            if (newStage != currentStage)
            {
                AgeStage oldStage = currentStage;
                currentStage = newStage;
                
                OnAgeStageChanged?.Invoke(oldStage, newStage);
                ApplyAgeStageEffects(newStage);
                
                Debug.Log($"Cat aged to {newStage} ({GetAgeString()})");
            }
        }
        
        AgeStage CalculateAgeStage()
        {
            if (ageInDays < kittenEndAge) return AgeStage.Kitten;
            if (ageInDays < juniorEndAge) return AgeStage.Junior;
            if (ageInDays < primeEndAge) return AgeStage.Prime;
            if (ageInDays < matureEndAge) return AgeStage.Mature;
            if (ageInDays < seniorEndAge) return AgeStage.Senior;
            return AgeStage.Geriatric;
        }
        
        void ApplyAgeStageEffects(AgeStage stage)
        {
            if (needs == null) return;
            
            switch (stage)
            {
                case AgeStage.Kitten:
                    // High energy, needs lots of food, very playful
                    needs.energy.decayRate = 3f;
                    needs.hunger.decayRate = 4f;
                    needs.boredom.decayRate = 5f;
                    catController.personality = CatController.CatPersonality.Playful;
                    break;
                    
                case AgeStage.Junior:
                    // Peak activity, still very playful
                    needs.energy.decayRate = 2f;
                    needs.hunger.decayRate = 3f;
                    needs.boredom.decayRate = 4f;
                    break;
                    
                case AgeStage.Prime:
                    // Balanced, peak condition
                    needs.energy.decayRate = 1.5f;
                    needs.hunger.decayRate = 2f;
                    needs.boredom.decayRate = 3f;
                    catController.personality = CatController.CatPersonality.Balanced;
                    break;
                    
                case AgeStage.Mature:
                    // Calmer, more independent
                    needs.energy.decayRate = 1.5f;
                    needs.hunger.decayRate = 1.5f;
                    needs.boredom.decayRate = 2f;
                    break;
                    
                case AgeStage.Senior:
                    // Less active, sleeps more
                    needs.energy.decayRate = 2f;
                    needs.hunger.decayRate = 1.5f;
                    needs.boredom.decayRate = 1f;
                    catController.personality = CatController.CatPersonality.Lazy;
                    break;
                    
                case AgeStage.Geriatric:
                    // Very low activity, health concerns
                    needs.energy.decayRate = 2.5f;
                    needs.hunger.decayRate = 1f;
                    needs.boredom.decayRate = 0.5f;
                    catController.personality = CatController.CatPersonality.Lazy;
                    canBreed = false;
                    break;
            }
        }
        
        void UpdatePhysicalAppearance()
        {
            if (catModel == null) return;
            
            // Scale based on age
            float scale = growthCurve.Evaluate(ageInDays);
            catModel.localScale = Vector3.one * scale;
            
            // Could also adjust:
            // - Fur texture (kitten fluff vs adult coat)
            // - Eye color (kittens often have blue eyes)
            // - Body proportions (kittens have bigger heads relative to body)
        }
        
        // === Breeding System ===
        
        void UpdateBreedingCycle(float daysDelta)
        {
            if (currentStage == AgeStage.Kitten || currentStage == AgeStage.Geriatric)
            {
                isInHeat = false;
                return;
            }
            
            if (isPregnant) return;
            
            // Cats go into heat every ~2-3 weeks, lasting about a week
            float cycleLength = 21f; // days
            float dayInCycle = (ageInDays % cycleLength);
            
            isInHeat = dayInCycle < matingWindowDays && 
                       daysSinceLastBreeding > breedingCooldownDays;
            
            // Behavioral changes when in heat
            if (isInHeat && needs != null)
            {
                needs.affection.decayRate = 3f; // More attention-seeking
            }
        }
        
        void UpdatePregnancy(float daysDelta)
        {
            pregnancyProgress += daysDelta / pregnancyDurationDays;
            
            // Pregnancy effects on needs
            if (needs != null)
            {
                needs.hunger.decayRate = 3f; // Eating for multiple!
                needs.energy.decayRate = 2f; // More tired
            }
            
            if (pregnancyProgress >= 1f)
            {
                GiveBirth();
            }
        }
        
        public bool TryMate(LifeCycleSystem maleCat)
        {
            if (sex != CatSex.Female) return false;
            if (maleCat.sex != CatSex.Male) return false;
            if (!isInHeat) return false;
            if (isPregnant) return false;
            if (currentStage == AgeStage.Kitten || currentStage == AgeStage.Geriatric) return false;
            
            // Breeding successful!
            StartPregnancy(maleCat.genetics);
            return true;
        }
        
        void StartPregnancy(CatGenetics fatherGenetics)
        {
            isPregnant = true;
            isInHeat = false;
            pregnancyProgress = 0f;
            daysSinceLastBreeding = 0f;
            
            // Determine litter size (typically 1-8, average 4)
            litterSize = Mathf.Clamp(
                Mathf.RoundToInt(UnityEngine.Random.Range(2f, 6f) + 
                    (UnityEngine.Random.value < 0.2f ? 2 : 0)), 
                1, 8);
            
            // Generate kitten genetics
            kittens.Clear();
            for (int i = 0; i < litterSize; i++)
            {
                kittens.Add(GenerateKittenData(genetics, fatherGenetics));
            }
            
            OnPregnancyStart?.Invoke();
            Debug.Log($"Cat is pregnant with {litterSize} kittens!");
        }
        
        void GiveBirth()
        {
            isPregnant = false;
            pregnancyProgress = 0f;
            
            OnKittensBorn?.Invoke(litterSize);
            Debug.Log($"Cat gave birth to {litterSize} kittens!");
            
            // Kittens would be spawned as separate cat entities
            // They inherit genetics from both parents
            
            // Reset needs after birth
            if (needs != null)
            {
                needs.energy.value = 30f; // Exhausted
                needs.hunger.value = 20f; // Very hungry
            }
        }
        
        // === Genetics ===
        
        CatGenetics GenerateRandomGenetics()
        {
            return new CatGenetics
            {
                coatColor = (CoatColor)UnityEngine.Random.Range(0, 8),
                coatPattern = (CoatPattern)UnityEngine.Random.Range(0, 5),
                eyeColor = (EyeColor)UnityEngine.Random.Range(0, 6),
                furLength = UnityEngine.Random.value > 0.7f ? FurLength.Long : FurLength.Short,
                bodyType = (BodyType)UnityEngine.Random.Range(0, 3),
                
                // Hidden traits
                healthGene = UnityEngine.Random.Range(0.5f, 1f),
                energyGene = UnityEngine.Random.Range(0.5f, 1f),
                friendlinessGene = UnityEngine.Random.Range(0.3f, 1f)
            };
        }
        
        KittenData GenerateKittenData(CatGenetics mother, CatGenetics father)
        {
            // Simple Mendelian-ish inheritance
            return new KittenData
            {
                kittenId = Guid.NewGuid().ToString().Substring(0, 8),
                sex = UnityEngine.Random.value > 0.5f ? CatSex.Male : CatSex.Female,
                genetics = new CatGenetics
                {
                    // Randomly inherit from either parent
                    coatColor = UnityEngine.Random.value > 0.5f ? mother.coatColor : father.coatColor,
                    coatPattern = UnityEngine.Random.value > 0.5f ? mother.coatPattern : father.coatPattern,
                    eyeColor = UnityEngine.Random.value > 0.5f ? mother.eyeColor : father.eyeColor,
                    furLength = UnityEngine.Random.value > 0.5f ? mother.furLength : father.furLength,
                    bodyType = UnityEngine.Random.value > 0.5f ? mother.bodyType : father.bodyType,
                    
                    // Blend hidden traits
                    healthGene = (mother.healthGene + father.healthGene) / 2f + UnityEngine.Random.Range(-0.1f, 0.1f),
                    energyGene = (mother.energyGene + father.energyGene) / 2f + UnityEngine.Random.Range(-0.1f, 0.1f),
                    friendlinessGene = (mother.friendlinessGene + father.friendlinessGene) / 2f + UnityEngine.Random.Range(-0.1f, 0.1f)
                },
                motherId = geneticId,
                fatherId = father.ToString() // Should be father's geneticId
            };
        }
        
        // === Utility ===
        
        public string GetAgeString()
        {
            float years = ageInDays / 365f;
            float months = (ageInDays % 365f) / 30f;
            
            if (years >= 1)
                return $"{Mathf.FloorToInt(years)} years, {Mathf.FloorToInt(months)} months";
            else
                return $"{Mathf.FloorToInt(ageInDays / 30f)} months, {Mathf.FloorToInt(ageInDays % 30f)} days";
        }
        
        public float GetAgeInYears() => ageInDays / 365f;
        
        public void SetAge(float days)
        {
            ageInDays = days;
            UpdateAgeStage();
            UpdatePhysicalAppearance();
        }
        
        public void SetAgeStage(AgeStage stage)
        {
            switch (stage)
            {
                case AgeStage.Kitten: SetAge(30); break;
                case AgeStage.Junior: SetAge(365); break;
                case AgeStage.Prime: SetAge(1095); break;
                case AgeStage.Mature: SetAge(2555); break;
                case AgeStage.Senior: SetAge(4015); break;
                case AgeStage.Geriatric: SetAge(5840); break;
            }
        }
    }
    
    [Serializable]
    public class CatGenetics
    {
        public CoatColor coatColor;
        public CoatPattern coatPattern;
        public EyeColor eyeColor;
        public FurLength furLength;
        public BodyType bodyType;
        
        // Hidden genes that affect stats
        public float healthGene;
        public float energyGene;
        public float friendlinessGene;
    }
    
    [Serializable]
    public class KittenData
    {
        public string kittenId;
        public LifeCycleSystem.CatSex sex;
        public CatGenetics genetics;
        public string motherId;
        public string fatherId;
    }
    
    public enum CoatColor { Black, White, Orange, Gray, Brown, Cream, Calico, Tuxedo }
    public enum CoatPattern { Solid, Tabby, Spotted, Bicolor, Pointed }
    public enum EyeColor { Green, Yellow, Gold, Copper, Blue, Heterochromia }
    public enum FurLength { Short, Long }
    public enum BodyType { Slender, Normal, Stocky }
}
