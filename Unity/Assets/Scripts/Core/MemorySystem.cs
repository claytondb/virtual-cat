using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;

namespace VirtualCat.Core
{
    /// <summary>
    /// Persistent memory system that allows the cat to learn and remember:
    /// - Its name and owner's voice/appearance
    /// - Locations (food, bed, favorite spots)
    /// - Owner's routines and patterns
    /// - Positive/negative experiences
    /// </summary>
    [Serializable]
    public class CatMemory
    {
        // Identity
        public string catId;
        public string catName;
        public string[] recognizedNames; // Names it responds to
        public float nameRecognitionConfidence = 0f;
        
        // Owner data
        public string ownerId;
        public float bondStrength = 0f; // 0-100, grows over time
        public float trustLevel = 50f;  // Affects how cat behaves
        public int totalInteractions = 0;
        public int totalPettingSessions = 0;
        public float totalPlayTime = 0f;
        
        // Spatial memory
        public SerializableVector3 foodBowlLocation;
        public SerializableVector3 waterBowlLocation;
        public SerializableVector3 litterBoxLocation;
        public SerializableVector3 bedLocation;
        public List<SerializableVector3> favoriteSpots = new List<SerializableVector3>();
        public List<SerializableVector3> avoidedSpots = new List<SerializableVector3>();
        
        // Routine learning
        public Dictionary<int, float> feedingTimes = new Dictionary<int, float>(); // Hour -> confidence
        public Dictionary<int, float> playTimes = new Dictionary<int, float>();
        public Dictionary<int, float> ownerHomeTimes = new Dictionary<int, float>();
        public Dictionary<int, float> ownerAwayTimes = new Dictionary<int, float>();
        
        // Experience memory
        public List<MemoryEvent> recentEvents = new List<MemoryEvent>();
        public int maxRecentEvents = 50;
        
        // Learned preferences
        public float prefersHeadPets = 0.5f;   // -1 to 1
        public float prefersChinScratches = 0.5f;
        public float prefersBackStrokes = 0.5f;
        public float toleratesBellyRubs = 0f;  // Usually low for cats!
        public List<string> favoriteToys = new List<string>();
        
        // Statistics
        public DateTime createdAt;
        public DateTime lastSavedAt;
        public float totalLifeTimeHours = 0f;
    }
    
    [Serializable]
    public class MemoryEvent
    {
        public string eventType;
        public float emotionalImpact; // -1 (negative) to 1 (positive)
        public long timestamp;
        public SerializableVector3 location;
        public string details;
    }
    
    [Serializable]
    public struct SerializableVector3
    {
        public float x, y, z;
        
        public SerializableVector3(Vector3 v) { x = v.x; y = v.y; z = v.z; }
        public Vector3 ToVector3() => new Vector3(x, y, z);
        
        public static implicit operator SerializableVector3(Vector3 v) => new SerializableVector3(v);
        public static implicit operator Vector3(SerializableVector3 v) => v.ToVector3();
    }
    
    public class MemorySystem : MonoBehaviour
    {
        [Header("References")]
        public CatController catController;
        public NeedsSystem needs;
        
        [Header("Memory Data")]
        public CatMemory memory;
        
        [Header("Settings")]
        public float saveInterval = 60f; // Save every minute
        public float learningRate = 0.1f;
        public float memoryDecayRate = 0.001f; // Slight decay for old memories
        
        [Header("Name Recognition")]
        public string[] possibleNames;
        public int nameCallCount = 0;
        public float nameConfidenceThreshold = 0.7f;
        
        private string savePath;
        private float saveTimer;
        private float sessionStartTime;
        
        void Awake()
        {
            savePath = Path.Combine(Application.persistentDataPath, "CatMemory");
            if (!Directory.Exists(savePath))
                Directory.CreateDirectory(savePath);
        }
        
        void Start()
        {
            sessionStartTime = Time.time;
            LoadMemory();
        }
        
        void Update()
        {
            saveTimer += Time.deltaTime;
            if (saveTimer >= saveInterval)
            {
                saveTimer = 0;
                SaveMemory();
            }
            
            // Update lifetime
            memory.totalLifeTimeHours += Time.deltaTime / 3600f;
            
            // Learn routines based on current time
            LearnRoutines();
        }
        
        void OnApplicationPause(bool paused)
        {
            if (paused) SaveMemory();
        }
        
        void OnApplicationQuit()
        {
            SaveMemory();
        }
        
        // === Persistence ===
        
        public void LoadMemory()
        {
            string file = GetSaveFilePath();
            
            if (File.Exists(file))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    memory = JsonUtility.FromJson<CatMemory>(json);
                    Debug.Log($"Loaded memory for {memory.catName}, bond strength: {memory.bondStrength:F1}");
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to load cat memory: {e.Message}");
                    CreateNewMemory();
                }
            }
            else
            {
                CreateNewMemory();
            }
        }
        
        public void SaveMemory()
        {
            memory.lastSavedAt = DateTime.Now;
            
            try
            {
                string json = JsonUtility.ToJson(memory, true);
                File.WriteAllText(GetSaveFilePath(), json);
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to save cat memory: {e.Message}");
            }
        }
        
        string GetSaveFilePath()
        {
            string id = string.IsNullOrEmpty(memory?.catId) ? "default" : memory.catId;
            return Path.Combine(savePath, $"cat_{id}.json");
        }
        
        void CreateNewMemory()
        {
            memory = new CatMemory
            {
                catId = Guid.NewGuid().ToString(),
                catName = catController?.catName ?? "Cat",
                createdAt = DateTime.Now,
                lastSavedAt = DateTime.Now
            };
            Debug.Log($"Created new memory for cat: {memory.catId}");
        }
        
        // === Learning ===
        
        public void LearnName(string spokenName)
        {
            // Called when player says a name
            if (memory.recognizedNames == null)
                memory.recognizedNames = new string[0];
            
            // Check if this matches a name we've heard before
            bool found = false;
            foreach (var name in memory.recognizedNames)
            {
                if (name.Equals(spokenName, StringComparison.OrdinalIgnoreCase))
                {
                    found = true;
                    break;
                }
            }
            
            if (!found)
            {
                // New potential name
                var names = new List<string>(memory.recognizedNames);
                names.Add(spokenName);
                memory.recognizedNames = names.ToArray();
            }
            
            nameCallCount++;
            
            // After being called by the same name multiple times, learn it
            if (nameCallCount >= 5)
            {
                memory.nameRecognitionConfidence = Mathf.Min(1f, 
                    memory.nameRecognitionConfidence + learningRate);
                
                if (memory.nameRecognitionConfidence >= nameConfidenceThreshold)
                {
                    memory.catName = spokenName;
                    Debug.Log($"Cat learned its name: {spokenName}");
                }
            }
        }
        
        public bool RecognizesName(string name)
        {
            if (memory.recognizedNames == null) return false;
            
            foreach (var knownName in memory.recognizedNames)
            {
                if (knownName.Equals(name, StringComparison.OrdinalIgnoreCase) &&
                    memory.nameRecognitionConfidence >= nameConfidenceThreshold)
                {
                    return true;
                }
            }
            return false;
        }
        
        public void LearnLocation(string locationType, Vector3 position)
        {
            switch (locationType.ToLower())
            {
                case "food":
                    memory.foodBowlLocation = position;
                    break;
                case "water":
                    memory.waterBowlLocation = position;
                    break;
                case "bed":
                    memory.bedLocation = position;
                    break;
                case "litter":
                    memory.litterBoxLocation = position;
                    break;
                case "favorite":
                    if (!memory.favoriteSpots.Exists(s => 
                        Vector3.Distance(s.ToVector3(), position) < 0.5f))
                    {
                        memory.favoriteSpots.Add(position);
                        if (memory.favoriteSpots.Count > 10)
                            memory.favoriteSpots.RemoveAt(0);
                    }
                    break;
                case "avoid":
                    if (!memory.avoidedSpots.Exists(s => 
                        Vector3.Distance(s.ToVector3(), position) < 0.5f))
                    {
                        memory.avoidedSpots.Add(position);
                        if (memory.avoidedSpots.Count > 10)
                            memory.avoidedSpots.RemoveAt(0);
                    }
                    break;
            }
        }
        
        void LearnRoutines()
        {
            int currentHour = DateTime.Now.Hour;
            
            // Learn when owner is present
            // This would be called by PlayerInteraction when owner is detected
        }
        
        public void OnOwnerPresent()
        {
            int hour = DateTime.Now.Hour;
            if (!memory.ownerHomeTimes.ContainsKey(hour))
                memory.ownerHomeTimes[hour] = 0;
            memory.ownerHomeTimes[hour] = Mathf.Min(1f, 
                memory.ownerHomeTimes[hour] + learningRate * 0.1f);
        }
        
        public void OnFed()
        {
            int hour = DateTime.Now.Hour;
            if (!memory.feedingTimes.ContainsKey(hour))
                memory.feedingTimes[hour] = 0;
            memory.feedingTimes[hour] = Mathf.Min(1f, 
                memory.feedingTimes[hour] + learningRate);
            
            // Cat learns where food is
            if (catController.environment?.foodBowlLocation != Vector3.zero)
            {
                LearnLocation("food", catController.environment.foodBowlLocation);
            }
        }
        
        public void OnPetted(string zone, float duration)
        {
            memory.totalPettingSessions++;
            memory.totalInteractions++;
            
            // Learn petting preferences
            float impact = duration > 5f ? 0.1f : 0.05f;
            
            switch (zone.ToLower())
            {
                case "head":
                    memory.prefersHeadPets = Mathf.Clamp(
                        memory.prefersHeadPets + impact, -1f, 1f);
                    break;
                case "chin":
                    memory.prefersChinScratches = Mathf.Clamp(
                        memory.prefersChinScratches + impact, -1f, 1f);
                    break;
                case "back":
                    memory.prefersBackStrokes = Mathf.Clamp(
                        memory.prefersBackStrokes + impact, -1f, 1f);
                    break;
                case "belly":
                    // Belly tolerance increases very slowly
                    memory.toleratesBellyRubs = Mathf.Clamp(
                        memory.toleratesBellyRubs + impact * 0.2f, -1f, 1f);
                    break;
            }
            
            // Strengthen bond
            memory.bondStrength = Mathf.Min(100f, memory.bondStrength + 0.5f);
            memory.trustLevel = Mathf.Min(100f, memory.trustLevel + 0.1f);
        }
        
        public void OnNegativeExperience(string type, Vector3 location)
        {
            memory.trustLevel = Mathf.Max(0f, memory.trustLevel - 5f);
            
            // Remember to avoid this spot
            LearnLocation("avoid", location);
            
            RecordEvent(type, -0.5f, location, "Negative experience");
        }
        
        public void OnPlaySession(float duration, string toyName = null)
        {
            memory.totalPlayTime += duration;
            memory.totalInteractions++;
            
            int hour = DateTime.Now.Hour;
            if (!memory.playTimes.ContainsKey(hour))
                memory.playTimes[hour] = 0;
            memory.playTimes[hour] = Mathf.Min(1f, 
                memory.playTimes[hour] + learningRate * 0.5f);
            
            if (!string.IsNullOrEmpty(toyName) && !memory.favoriteToys.Contains(toyName))
            {
                memory.favoriteToys.Add(toyName);
                if (memory.favoriteToys.Count > 5)
                    memory.favoriteToys.RemoveAt(0);
            }
            
            memory.bondStrength = Mathf.Min(100f, memory.bondStrength + 1f);
        }
        
        void RecordEvent(string type, float impact, Vector3 location, string details)
        {
            memory.recentEvents.Add(new MemoryEvent
            {
                eventType = type,
                emotionalImpact = impact,
                timestamp = DateTimeOffset.Now.ToUnixTimeSeconds(),
                location = location,
                details = details
            });
            
            if (memory.recentEvents.Count > memory.maxRecentEvents)
                memory.recentEvents.RemoveAt(0);
        }
        
        // === Queries ===
        
        public bool ExpectsFoodAt(int hour)
        {
            return memory.feedingTimes.ContainsKey(hour) && 
                   memory.feedingTimes[hour] > 0.5f;
        }
        
        public bool ExpectsOwnerAt(int hour)
        {
            return memory.ownerHomeTimes.ContainsKey(hour) && 
                   memory.ownerHomeTimes[hour] > 0.5f;
        }
        
        public Vector3 GetRememberedFoodLocation()
        {
            return memory.foodBowlLocation.ToVector3();
        }
        
        public Vector3 GetFavoriteSpot()
        {
            if (memory.favoriteSpots.Count == 0)
                return Vector3.zero;
            return memory.favoriteSpots[UnityEngine.Random.Range(0, memory.favoriteSpots.Count)];
        }
        
        public bool ShouldAvoid(Vector3 position)
        {
            foreach (var spot in memory.avoidedSpots)
            {
                if (Vector3.Distance(spot.ToVector3(), position) < 1f)
                    return true;
            }
            return false;
        }
        
        public float GetPettingPreference(string zone)
        {
            switch (zone.ToLower())
            {
                case "head": return memory.prefersHeadPets;
                case "chin": return memory.prefersChinScratches;
                case "back": return memory.prefersBackStrokes;
                case "belly": return memory.toleratesBellyRubs;
                default: return 0f;
            }
        }
    }
}
