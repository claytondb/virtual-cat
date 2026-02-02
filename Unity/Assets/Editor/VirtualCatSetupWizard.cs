using UnityEngine;
using UnityEditor;
using System.IO;

namespace VirtualCat.Editor
{
    /// <summary>
    /// Setup wizard that helps configure a Virtual Cat in the scene.
    /// Opens automatically or via Window > Virtual Cat > Setup Wizard
    /// </summary>
    public class VirtualCatSetupWizard : EditorWindow
    {
        private GameObject catModel;
        private string catName = "Whiskers";
        private int selectedSex = 0;
        private int selectedPersonality = 1;
        private int selectedAge = 0;
        private bool createFoodBowl = true;
        private bool createCatBed = true;
        
        private Vector2 scrollPos;
        
        private string[] sexOptions = { "Female", "Male" };
        private string[] personalityOptions = { "Shy", "Balanced", "Playful", "Lazy", "Affectionate" };
        private string[] ageOptions = { "Kitten (2 months)", "Junior (1 year)", "Adult (3 years)", "Mature (7 years)", "Senior (12 years)" };
        
        [MenuItem("Window/Virtual Cat/Setup Wizard")]
        public static void ShowWindow()
        {
            var window = GetWindow<VirtualCatSetupWizard>("Virtual Cat Setup");
            window.minSize = new Vector2(400, 500);
        }
        
        void OnGUI()
        {
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
            
            GUILayout.Label("Virtual Cat Setup Wizard", EditorStyles.boldLabel);
            GUILayout.Space(10);
            
            // Step 1: Cat Model
            EditorGUILayout.HelpBox("Step 1: Assign your cat 3D model", MessageType.Info);
            catModel = (GameObject)EditorGUILayout.ObjectField("Cat Model Prefab", catModel, typeof(GameObject), false);
            
            if (catModel == null)
            {
                EditorGUILayout.HelpBox(
                    "Need a cat model? Recommended sources:\n\n" +
                    "• Unity Asset Store: 'Fully Animated Cats' or 'Cu Cat'\n" +
                    "• Sketchfab: Search 'cat rigged animated'\n" +
                    "• Free3D: 'Lowpoly Cat Rigged'\n\n" +
                    "Import the model, then drag the prefab here.",
                    MessageType.Warning);
            }
            
            GUILayout.Space(20);
            
            // Step 2: Cat Identity
            EditorGUILayout.HelpBox("Step 2: Configure your cat", MessageType.Info);
            
            catName = EditorGUILayout.TextField("Cat Name", catName);
            selectedSex = EditorGUILayout.Popup("Sex", selectedSex, sexOptions);
            selectedPersonality = EditorGUILayout.Popup("Personality", selectedPersonality, personalityOptions);
            selectedAge = EditorGUILayout.Popup("Starting Age", selectedAge, ageOptions);
            
            GUILayout.Space(20);
            
            // Step 3: Accessories
            EditorGUILayout.HelpBox("Step 3: Virtual accessories", MessageType.Info);
            createFoodBowl = EditorGUILayout.Toggle("Create Food Bowl", createFoodBowl);
            createCatBed = EditorGUILayout.Toggle("Create Cat Bed", createCatBed);
            
            GUILayout.Space(20);
            
            // Create Button
            GUI.enabled = catModel != null;
            if (GUILayout.Button("Create Virtual Cat", GUILayout.Height(40)))
            {
                CreateVirtualCat();
            }
            GUI.enabled = true;
            
            GUILayout.Space(20);
            
            // Quick Setup (no model)
            EditorGUILayout.HelpBox("Or create a placeholder cat (cube) for testing:", MessageType.None);
            if (GUILayout.Button("Create Placeholder Cat"))
            {
                CreatePlaceholderCat();
            }
            
            EditorGUILayout.EndScrollView();
        }
        
        void CreateVirtualCat()
        {
            // Instantiate the cat model
            GameObject cat = PrefabUtility.InstantiatePrefab(catModel) as GameObject;
            if (cat == null)
                cat = Instantiate(catModel);
            
            cat.name = "VirtualCat_" + catName;
            
            // Add all required components
            SetupCatComponents(cat);
            
            // Create accessories
            if (createFoodBowl)
                CreateAccessory("FoodBowl", new Vector3(1, 0, 0));
            if (createCatBed)
                CreateAccessory("CatBed", new Vector3(-1, 0, 1));
            
            // Select the cat
            Selection.activeGameObject = cat;
            
            EditorUtility.DisplayDialog("Virtual Cat Created", 
                $"'{catName}' has been added to the scene!\n\n" +
                "Next steps:\n" +
                "1. Assign bone references in ProceduralAnimation\n" +
                "2. Set up the Animator Controller\n" +
                "3. Configure Meta XR SDK for Quest 3\n" +
                "4. Build and test!", "OK");
        }
        
        void CreatePlaceholderCat()
        {
            GameObject cat = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            cat.name = "VirtualCat_" + catName + "_Placeholder";
            cat.transform.localScale = new Vector3(0.3f, 0.2f, 0.5f);
            cat.transform.position = new Vector3(0, 0.2f, 0);
            
            // Add a "head"
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.parent = cat.transform;
            head.transform.localPosition = new Vector3(0, 0.3f, 0.4f);
            head.transform.localScale = new Vector3(0.6f, 0.5f, 0.5f);
            
            // Add a "tail"
            GameObject tail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tail.name = "Tail";
            tail.transform.parent = cat.transform;
            tail.transform.localPosition = new Vector3(0, 0.2f, -0.5f);
            tail.transform.localScale = new Vector3(0.1f, 0.4f, 0.1f);
            tail.transform.localRotation = Quaternion.Euler(45, 0, 0);
            
            SetupCatComponents(cat);
            
            if (createFoodBowl)
                CreateAccessory("FoodBowl", new Vector3(1, 0, 0));
            if (createCatBed)
                CreateAccessory("CatBed", new Vector3(-1, 0, 1));
            
            Selection.activeGameObject = cat;
        }
        
        void SetupCatComponents(GameObject cat)
        {
            // Add NavMeshAgent
            var agent = cat.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent == null)
                agent = cat.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.2f;
            agent.height = 0.4f;
            agent.speed = 1f;
            
            // Add audio source
            var audio = cat.GetComponent<AudioSource>();
            if (audio == null)
                audio = cat.AddComponent<AudioSource>();
            audio.spatialBlend = 1f;
            audio.playOnAwake = false;
            
            // Add core scripts
            var controller = cat.AddComponent<Core.CatController>();
            controller.catName = catName;
            controller.personality = (Core.CatController.CatPersonality)selectedPersonality;
            
            // Add AI scripts
            cat.AddComponent<AI.BehaviorTree>();
            cat.AddComponent<AI.EnvironmentScanner>();
            
            // Add movement scripts
            cat.AddComponent<Movement.CatLocomotion>();
            cat.AddComponent<Movement.ProceduralAnimation>();
            
            // Add interaction
            cat.AddComponent<Interaction.PlayerInteraction>();
            
            // Add memory and lifecycle
            cat.AddComponent<Core.MemorySystem>();
            var lifecycle = cat.AddComponent<Core.LifeCycleSystem>();
            lifecycle.sex = selectedSex == 0 ? 
                Core.LifeCycleSystem.CatSex.Female : 
                Core.LifeCycleSystem.CatSex.Male;
            
            // Set starting age
            float[] ageDays = { 60, 365, 1095, 2555, 4380 };
            lifecycle.SetAge(ageDays[selectedAge]);
            
            // Create interaction zones
            CreateInteractionZones(cat);
        }
        
        void CreateInteractionZones(GameObject cat)
        {
            string[] zones = { "HeadZone", "BackZone", "ChinZone", "BellyZone" };
            Vector3[] positions = {
                new Vector3(0, 0.3f, 0.3f),
                new Vector3(0, 0.25f, 0),
                new Vector3(0, 0.15f, 0.35f),
                new Vector3(0, 0.1f, 0)
            };
            
            GameObject zonesParent = new GameObject("InteractionZones");
            zonesParent.transform.parent = cat.transform;
            zonesParent.transform.localPosition = Vector3.zero;
            
            var interaction = cat.GetComponent<Interaction.PlayerInteraction>();
            
            for (int i = 0; i < zones.Length; i++)
            {
                GameObject zone = new GameObject(zones[i]);
                zone.transform.parent = zonesParent.transform;
                zone.transform.localPosition = positions[i];
                
                // Assign to interaction component
                switch (i)
                {
                    case 0: interaction.headZone = zone.transform; break;
                    case 1: interaction.backZone = zone.transform; break;
                    case 2: interaction.chinZone = zone.transform; break;
                    case 3: interaction.bellyZone = zone.transform; break;
                }
            }
        }
        
        void CreateAccessory(string type, Vector3 position)
        {
            GameObject accessory;
            
            if (type == "FoodBowl")
            {
                accessory = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                accessory.name = "FoodBowl";
                accessory.transform.localScale = new Vector3(0.2f, 0.05f, 0.2f);
                
                var renderer = accessory.GetComponent<Renderer>();
                renderer.material.color = new Color(0.6f, 0.4f, 0.2f);
            }
            else // CatBed
            {
                accessory = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                accessory.name = "CatBed";
                accessory.transform.localScale = new Vector3(0.5f, 0.1f, 0.5f);
                
                var renderer = accessory.GetComponent<Renderer>();
                renderer.material.color = new Color(0.4f, 0.3f, 0.5f);
            }
            
            accessory.transform.position = position;
        }
    }
}
