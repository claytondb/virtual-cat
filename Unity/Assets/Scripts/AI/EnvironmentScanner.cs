using UnityEngine;
using System.Collections.Generic;
using Unity.XR.Oculus; // Meta XR SDK

namespace VirtualCat.AI
{
    /// <summary>
    /// Scans the real environment using Quest 3's Scene Understanding API
    /// to find walkable areas, furniture, and points of interest for the cat.
    /// </summary>
    public class EnvironmentScanner : MonoBehaviour
    {
        [Header("Scene References")]
        public OVRSceneManager sceneManager;
        public Transform playerTransform;
        
        [Header("Detected Surfaces")]
        public List<OVRSceneAnchor> floors = new List<OVRSceneAnchor>();
        public List<OVRSceneAnchor> furniture = new List<OVRSceneAnchor>();
        public List<OVRSceneAnchor> walls = new List<OVRSceneAnchor>();
        
        [Header("Key Locations")]
        public Vector3 foodBowlLocation;
        public Vector3 waterBowlLocation;
        public Vector3 catBedLocation;
        public Vector3 lastInterestPoint;
        
        [Header("Comfort Spots")]
        public List<Vector3> comfortSpots = new List<Vector3>();
        public List<Vector3> hidingSpots = new List<Vector3>();
        public List<Vector3> sunnySpots = new List<Vector3>();
        public List<Vector3> elevatedSpots = new List<Vector3>();
        
        [Header("Settings")]
        public float scanInterval = 5f;
        public float floorHeight = 0.1f;
        public float maxJumpHeight = 1.2f;
        public LayerMask obstacleLayer;
        
        private float scanTimer;
        private List<Vector3> walkablePoints = new List<Vector3>();
        
        void Start()
        {
            if (sceneManager != null)
            {
                sceneManager.SceneModelLoadedSuccessfully += OnSceneLoaded;
            }
            
            // Find player (Quest headset)
            if (playerTransform == null)
            {
                var centerEye = FindObjectOfType<OVRCameraRig>()?.centerEyeAnchor;
                if (centerEye != null)
                    playerTransform = centerEye;
            }
        }
        
        void Update()
        {
            scanTimer += Time.deltaTime;
            if (scanTimer >= scanInterval)
            {
                scanTimer = 0;
                UpdateDynamicElements();
            }
        }
        
        void OnSceneLoaded()
        {
            Debug.Log("Scene loaded - scanning environment for cat navigation");
            ScanEnvironment();
        }
        
        public void ScanEnvironment()
        {
            floors.Clear();
            furniture.Clear();
            walls.Clear();
            comfortSpots.Clear();
            hidingSpots.Clear();
            elevatedSpots.Clear();
            walkablePoints.Clear();
            
            // Get all scene anchors
            var anchors = FindObjectsOfType<OVRSceneAnchor>();
            
            foreach (var anchor in anchors)
            {
                var classification = anchor.GetComponent<OVRSemanticClassification>();
                if (classification == null) continue;
                
                // Categorize by semantic label
                if (classification.Contains(OVRSceneManager.Classification.Floor))
                {
                    floors.Add(anchor);
                    GenerateWalkablePoints(anchor);
                }
                else if (classification.Contains(OVRSceneManager.Classification.Couch) ||
                         classification.Contains(OVRSceneManager.Classification.Bed) ||
                         classification.Contains(OVRSceneManager.Classification.Table))
                {
                    furniture.Add(anchor);
                    AnalyzeFurniture(anchor, classification);
                }
                else if (classification.Contains(OVRSceneManager.Classification.WallFace))
                {
                    walls.Add(anchor);
                }
            }
            
            // Find sunny spots (areas with good lighting)
            FindSunnySpots();
            
            // Generate hiding spots (corners, under furniture)
            FindHidingSpots();
            
            Debug.Log($"Environment scan complete: {walkablePoints.Count} walkable points, " +
                      $"{comfortSpots.Count} comfort spots, {hidingSpots.Count} hiding spots");
        }
        
        void GenerateWalkablePoints(OVRSceneAnchor floorAnchor)
        {
            var volume = floorAnchor.GetComponent<OVRScenePlane>();
            if (volume == null) return;
            
            Vector3 center = floorAnchor.transform.position;
            Vector2 dimensions = volume.Dimensions;
            
            // Generate grid of walkable points
            float spacing = 0.3f;
            int xSteps = Mathf.FloorToInt(dimensions.x / spacing);
            int zSteps = Mathf.FloorToInt(dimensions.y / spacing);
            
            for (int x = 0; x < xSteps; x++)
            {
                for (int z = 0; z < zSteps; z++)
                {
                    Vector3 point = center + new Vector3(
                        (x - xSteps / 2f) * spacing,
                        floorHeight,
                        (z - zSteps / 2f) * spacing
                    );
                    
                    // Check if point is actually walkable (not obstructed)
                    if (!Physics.CheckSphere(point, 0.15f, obstacleLayer))
                    {
                        walkablePoints.Add(point);
                    }
                }
            }
        }
        
        void AnalyzeFurniture(OVRSceneAnchor anchor, OVRSemanticClassification classification)
        {
            Vector3 position = anchor.transform.position;
            var volume = anchor.GetComponent<OVRSceneVolume>();
            
            if (volume != null)
            {
                Vector3 size = volume.Dimensions;
                float topHeight = position.y + size.y / 2f;
                
                // Couches and beds are comfort spots
                if (classification.Contains(OVRSceneManager.Classification.Couch) ||
                    classification.Contains(OVRSceneManager.Classification.Bed))
                {
                    // Top of furniture is a comfort spot
                    Vector3 comfortSpot = new Vector3(position.x, topHeight + 0.1f, position.z);
                    comfortSpots.Add(comfortSpot);
                    
                    // Also an elevated spot cat can jump to
                    if (topHeight < maxJumpHeight)
                    {
                        elevatedSpots.Add(comfortSpot);
                    }
                }
                
                // Tables - elevated spots (cats love being high up)
                if (classification.Contains(OVRSceneManager.Classification.Table))
                {
                    if (topHeight < maxJumpHeight)
                    {
                        Vector3 tableTop = new Vector3(position.x, topHeight + 0.05f, position.z);
                        elevatedSpots.Add(tableTop);
                    }
                }
                
                // Under furniture = hiding spots
                if (size.y > 0.3f) // Has space underneath
                {
                    Vector3 underSpot = new Vector3(position.x, floorHeight, position.z);
                    hidingSpots.Add(underSpot);
                }
            }
        }
        
        void FindSunnySpots()
        {
            // In MR, we could analyze passthrough brightness
            // For now, use areas near windows or with good lighting
            // This could be enhanced with actual light detection
            
            foreach (var point in walkablePoints)
            {
                // Sample a few points that could be "sunny"
                // In a real implementation, check passthrough brightness
                if (Random.value < 0.1f) // 10% of points
                {
                    sunnySpots.Add(point);
                }
            }
            
            // Elevated spots are often sunny
            foreach (var spot in elevatedSpots)
            {
                sunnySpots.Add(spot);
            }
        }
        
        void FindHidingSpots()
        {
            // Corners where walls meet
            for (int i = 0; i < walls.Count; i++)
            {
                for (int j = i + 1; j < walls.Count; j++)
                {
                    Vector3 corner = FindWallCorner(walls[i], walls[j]);
                    if (corner != Vector3.zero)
                    {
                        hidingSpots.Add(corner);
                    }
                }
            }
        }
        
        Vector3 FindWallCorner(OVRSceneAnchor wall1, OVRSceneAnchor wall2)
        {
            // Simplified corner detection
            float dist = Vector3.Distance(wall1.transform.position, wall2.transform.position);
            if (dist < 2f) // Walls are close enough to form a corner
            {
                Vector3 corner = (wall1.transform.position + wall2.transform.position) / 2f;
                corner.y = floorHeight;
                return corner;
            }
            return Vector3.zero;
        }
        
        void UpdateDynamicElements()
        {
            // Update player position
            // Update any moving furniture/objects
        }
        
        // Public queries for the behavior system
        
        public Vector3 GetRandomWalkablePoint()
        {
            if (walkablePoints.Count == 0)
                return transform.position;
            
            return walkablePoints[Random.Range(0, walkablePoints.Count)];
        }
        
        public Vector3 GetComfortSpot()
        {
            // Prefer sunny spots if cat is cold/sleepy
            if (sunnySpots.Count > 0 && Random.value < 0.5f)
                return sunnySpots[Random.Range(0, sunnySpots.Count)];
            
            if (comfortSpots.Count > 0)
                return comfortSpots[Random.Range(0, comfortSpots.Count)];
            
            // Fallback to cat bed if set
            if (catBedLocation != Vector3.zero)
                return catBedLocation;
            
            return GetRandomWalkablePoint();
        }
        
        public Vector3 GetHidingSpot()
        {
            if (hidingSpots.Count > 0)
                return hidingSpots[Random.Range(0, hidingSpots.Count)];
            
            // Fallback: get farthest point from player
            return GetFarthestPointFromPlayer();
        }
        
        public Vector3 GetElevatedSpot()
        {
            if (elevatedSpots.Count > 0)
                return elevatedSpots[Random.Range(0, elevatedSpots.Count)];
            
            return Vector3.zero;
        }
        
        public Vector3 GetFarthestPointFromPlayer()
        {
            if (playerTransform == null || walkablePoints.Count == 0)
                return GetRandomWalkablePoint();
            
            Vector3 farthest = walkablePoints[0];
            float maxDist = 0;
            
            foreach (var point in walkablePoints)
            {
                float dist = Vector3.Distance(point, playerTransform.position);
                if (dist > maxDist)
                {
                    maxDist = dist;
                    farthest = point;
                }
            }
            
            return farthest;
        }
        
        public Vector3 GetNearestWalkablePoint(Vector3 target)
        {
            if (walkablePoints.Count == 0)
                return target;
            
            Vector3 nearest = walkablePoints[0];
            float minDist = float.MaxValue;
            
            foreach (var point in walkablePoints)
            {
                float dist = Vector3.Distance(point, target);
                if (dist < minDist)
                {
                    minDist = dist;
                    nearest = point;
                }
            }
            
            return nearest;
        }
        
        public bool IsPointWalkable(Vector3 point)
        {
            foreach (var walkable in walkablePoints)
            {
                if (Vector3.Distance(point, walkable) < 0.5f)
                    return true;
            }
            return false;
        }
        
        public bool CanJumpTo(Vector3 from, Vector3 to)
        {
            float heightDiff = to.y - from.y;
            float horizontalDist = Vector3.Distance(
                new Vector3(from.x, 0, from.z),
                new Vector3(to.x, 0, to.z)
            );
            
            // Cat can jump up to maxJumpHeight, and about 1.5m horizontally
            return heightDiff <= maxJumpHeight && horizontalDist <= 1.5f;
        }
        
        // Place virtual objects in the scene
        
        public void PlaceFoodBowl(Vector3 position)
        {
            foodBowlLocation = position;
        }
        
        public void PlaceWaterBowl(Vector3 position)
        {
            waterBowlLocation = position;
        }
        
        public void PlaceCatBed(Vector3 position)
        {
            catBedLocation = position;
            comfortSpots.Add(position);
        }
        
        // Debug visualization
        void OnDrawGizmos()
        {
            // Walkable points
            Gizmos.color = Color.green;
            foreach (var point in walkablePoints)
            {
                Gizmos.DrawWireSphere(point, 0.1f);
            }
            
            // Comfort spots
            Gizmos.color = Color.yellow;
            foreach (var spot in comfortSpots)
            {
                Gizmos.DrawWireSphere(spot, 0.2f);
            }
            
            // Hiding spots
            Gizmos.color = Color.blue;
            foreach (var spot in hidingSpots)
            {
                Gizmos.DrawWireCube(spot, Vector3.one * 0.3f);
            }
            
            // Food/water
            if (foodBowlLocation != Vector3.zero)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(foodBowlLocation, 0.15f);
            }
        }
    }
}
