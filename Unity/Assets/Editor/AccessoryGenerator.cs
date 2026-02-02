using UnityEngine;
using UnityEditor;

namespace VirtualCat.Editor
{
    /// <summary>
    /// Generates all cat accessories with placeholder geometry.
    /// Use Window > Virtual Cat > Generate Accessories
    /// </summary>
    public class AccessoryGenerator : EditorWindow
    {
        [MenuItem("Window/Virtual Cat/Generate Accessories")]
        public static void ShowWindow()
        {
            GenerateAllAccessories();
        }
        
        static void GenerateAllAccessories()
        {
            string prefabPath = "Assets/Prefabs/Accessories";
            
            // Create folder if needed
            if (!AssetDatabase.IsValidFolder(prefabPath))
            {
                AssetDatabase.CreateFolder("Assets/Prefabs", "Accessories");
            }
            
            // Generate each accessory
            CreatePaperBall(prefabPath);
            CreateToyMouse(prefabPath);
            CreateStringToy(prefabPath);
            CreateCardboardBox(prefabPath);
            CreateFoodDish(prefabPath);
            CreateWaterDish(prefabPath);
            CreateBrush(prefabPath);
            
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            EditorUtility.DisplayDialog("Accessories Generated",
                "All cat accessories have been created in:\n" + prefabPath +
                "\n\nAccessories created:\n" +
                "• Paper Ball\n" +
                "• Toy Mouse\n" +
                "• String Toy\n" +
                "• Cardboard Box\n" +
                "• Food Dish\n" +
                "• Water Dish\n" +
                "• Cat Brush",
                "OK");
        }
        
        static void CreatePaperBall(string path)
        {
            GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "PaperBall";
            ball.transform.localScale = Vector3.one * 0.05f;
            
            // Crinkled paper color
            var renderer = ball.GetComponent<Renderer>();
            renderer.material = new Material(Shader.Find("Standard"));
            renderer.material.color = new Color(0.95f, 0.93f, 0.88f);
            
            // Add toy component
            var toy = ball.AddComponent<Interaction.CatToy>();
            toy.toyType = Interaction.CatToy.ToyType.Ball;
            toy.toyName = "Paper Ball";
            toy.interestLevel = 0.8f;
            
            // Add rigidbody
            var rb = ball.GetComponent<Rigidbody>();
            if (rb == null) rb = ball.AddComponent<Rigidbody>();
            rb.mass = 0.01f;
            rb.drag = 1f;
            
            SavePrefab(ball, path + "/PaperBall.prefab");
        }
        
        static void CreateToyMouse(string path)
        {
            // Body
            GameObject mouse = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            mouse.name = "ToyMouse";
            mouse.transform.localScale = new Vector3(0.03f, 0.02f, 0.05f);
            mouse.transform.rotation = Quaternion.Euler(0, 0, 90);
            
            var renderer = mouse.GetComponent<Renderer>();
            renderer.material = new Material(Shader.Find("Standard"));
            renderer.material.color = new Color(0.5f, 0.5f, 0.5f); // Gray
            
            // Ears
            GameObject ear1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ear1.name = "Ear_L";
            ear1.transform.parent = mouse.transform;
            ear1.transform.localPosition = new Vector3(-0.3f, 0.5f, 0);
            ear1.transform.localScale = Vector3.one * 0.3f;
            ear1.GetComponent<Renderer>().material = renderer.material;
            DestroyImmediate(ear1.GetComponent<Collider>());
            
            GameObject ear2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ear2.name = "Ear_R";
            ear2.transform.parent = mouse.transform;
            ear2.transform.localPosition = new Vector3(0.3f, 0.5f, 0);
            ear2.transform.localScale = Vector3.one * 0.3f;
            ear2.GetComponent<Renderer>().material = renderer.material;
            DestroyImmediate(ear2.GetComponent<Collider>());
            
            // Tail
            GameObject tail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tail.name = "Tail";
            tail.transform.parent = mouse.transform;
            tail.transform.localPosition = new Vector3(0, -0.8f, 0);
            tail.transform.localScale = new Vector3(0.1f, 0.5f, 0.1f);
            tail.GetComponent<Renderer>().material.color = new Color(0.8f, 0.7f, 0.7f);
            DestroyImmediate(tail.GetComponent<Collider>());
            
            // Add toy component
            var toy = mouse.AddComponent<Interaction.CatToy>();
            toy.toyType = Interaction.CatToy.ToyType.Mouse;
            toy.toyName = "Toy Mouse";
            toy.interestLevel = 0.95f; // Mice are very interesting!
            
            // Add rigidbody
            var rb = mouse.AddComponent<Rigidbody>();
            rb.mass = 0.02f;
            rb.drag = 1f;
            
            SavePrefab(mouse, path + "/ToyMouse.prefab");
        }
        
        static void CreateStringToy(string path)
        {
            GameObject stringToy = new GameObject("StringToy");
            
            // Handle
            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Handle";
            handle.transform.parent = stringToy.transform;
            handle.transform.localScale = new Vector3(0.02f, 0.08f, 0.02f);
            handle.GetComponent<Renderer>().material.color = new Color(0.4f, 0.2f, 0.1f);
            
            // String component handles the actual string rendering
            var toy = stringToy.AddComponent<Interaction.StringToy>();
            toy.toyName = "String";
            toy.stringColor = Color.red;
            
            SavePrefab(stringToy, path + "/StringToy.prefab");
        }
        
        static void CreateCardboardBox(string path)
        {
            GameObject box = new GameObject("CardboardBox");
            
            // Create box shape (open top)
            float thickness = 0.01f;
            Vector3 size = new Vector3(0.4f, 0.25f, 0.35f);
            Material cardboard = new Material(Shader.Find("Standard"));
            cardboard.color = new Color(0.76f, 0.6f, 0.42f);
            
            // Bottom
            CreateBoxPanel(box.transform, "Bottom", 
                new Vector3(0, thickness/2, 0), 
                new Vector3(size.x, thickness, size.z), cardboard);
            
            // Front
            CreateBoxPanel(box.transform, "Front",
                new Vector3(0, size.y/2, size.z/2),
                new Vector3(size.x, size.y, thickness), cardboard);
            
            // Back
            CreateBoxPanel(box.transform, "Back",
                new Vector3(0, size.y/2, -size.z/2),
                new Vector3(size.x, size.y, thickness), cardboard);
            
            // Left
            CreateBoxPanel(box.transform, "Left",
                new Vector3(-size.x/2, size.y/2, 0),
                new Vector3(thickness, size.y, size.z), cardboard);
            
            // Right
            CreateBoxPanel(box.transform, "Right",
                new Vector3(size.x/2, size.y/2, 0),
                new Vector3(thickness, size.y, size.z), cardboard);
            
            // Add box component
            var boxComp = box.AddComponent<Interaction.CardboardBox>();
            boxComp.boxSize = size;
            
            SavePrefab(box, path + "/CardboardBox.prefab");
        }
        
        static void CreateBoxPanel(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = name;
            panel.transform.parent = parent;
            panel.transform.localPosition = pos;
            panel.transform.localScale = scale;
            panel.GetComponent<Renderer>().material = mat;
        }
        
        static void CreateFoodDish(string path)
        {
            GameObject dish = new GameObject("FoodDish");
            
            // Bowl
            GameObject bowl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bowl.name = "Bowl";
            bowl.transform.parent = dish.transform;
            bowl.transform.localScale = new Vector3(0.15f, 0.03f, 0.15f);
            bowl.GetComponent<Renderer>().material.color = new Color(0.9f, 0.85f, 0.8f);
            
            // Food contents
            GameObject food = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            food.name = "FoodContents";
            food.transform.parent = dish.transform;
            food.transform.localPosition = new Vector3(0, 0.02f, 0);
            food.transform.localScale = new Vector3(0.12f, 0.015f, 0.12f);
            food.GetComponent<Renderer>().material.color = new Color(0.6f, 0.4f, 0.2f);
            DestroyImmediate(food.GetComponent<Collider>());
            
            // Add dish component
            var dishComp = dish.AddComponent<Interaction.FoodDish>();
            dishComp.dishType = Interaction.FoodDish.DishType.Food;
            dishComp.foodContents = food.transform;
            dishComp.dishRenderer = bowl.GetComponent<Renderer>();
            
            SavePrefab(dish, path + "/FoodDish.prefab");
        }
        
        static void CreateWaterDish(string path)
        {
            GameObject dish = new GameObject("WaterDish");
            
            // Bowl
            GameObject bowl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bowl.name = "Bowl";
            bowl.transform.parent = dish.transform;
            bowl.transform.localScale = new Vector3(0.12f, 0.025f, 0.12f);
            bowl.GetComponent<Renderer>().material.color = new Color(0.8f, 0.85f, 0.9f);
            
            // Water
            GameObject water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            water.name = "WaterContents";
            water.transform.parent = dish.transform;
            water.transform.localPosition = new Vector3(0, 0.015f, 0);
            water.transform.localScale = new Vector3(0.1f, 0.01f, 0.1f);
            
            var waterMat = new Material(Shader.Find("Standard"));
            waterMat.color = new Color(0.3f, 0.5f, 0.8f, 0.8f);
            waterMat.SetFloat("_Mode", 3); // Transparent
            water.GetComponent<Renderer>().material = waterMat;
            DestroyImmediate(water.GetComponent<Collider>());
            
            // Add dish component
            var dishComp = dish.AddComponent<Interaction.FoodDish>();
            dishComp.dishType = Interaction.FoodDish.DishType.Water;
            dishComp.foodContents = water.transform;
            dishComp.dishRenderer = bowl.GetComponent<Renderer>();
            
            SavePrefab(dish, path + "/WaterDish.prefab");
        }
        
        static void CreateBrush(string path)
        {
            GameObject brush = new GameObject("CatBrush");
            
            // Handle
            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            handle.name = "Handle";
            handle.transform.parent = brush.transform;
            handle.transform.localScale = new Vector3(0.025f, 0.06f, 0.025f);
            handle.GetComponent<Renderer>().material.color = new Color(0.3f, 0.2f, 0.1f);
            
            // Brush head
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "BrushHead";
            head.transform.parent = brush.transform;
            head.transform.localPosition = new Vector3(0, 0.08f, 0);
            head.transform.localScale = new Vector3(0.06f, 0.02f, 0.04f);
            head.GetComponent<Renderer>().material.color = new Color(0.2f, 0.15f, 0.1f);
            DestroyImmediate(head.GetComponent<Collider>());
            
            // Bristles (just visual)
            GameObject bristles = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bristles.name = "Bristles";
            bristles.transform.parent = brush.transform;
            bristles.transform.localPosition = new Vector3(0, 0.1f, 0);
            bristles.transform.localScale = new Vector3(0.055f, 0.015f, 0.035f);
            bristles.GetComponent<Renderer>().material.color = new Color(0.7f, 0.7f, 0.7f);
            DestroyImmediate(bristles.GetComponent<Collider>());
            
            // Add brush component
            brush.AddComponent<Interaction.CatBrush>();
            
            SavePrefab(brush, path + "/CatBrush.prefab");
        }
        
        static void SavePrefab(GameObject obj, string path)
        {
            // Create the prefab
            PrefabUtility.SaveAsPrefabAsset(obj, path);
            
            // Destroy the scene instance
            DestroyImmediate(obj);
        }
    }
}
