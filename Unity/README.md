# Virtual Cat - Quest 3 Mixed Reality Pet

A hyper-realistic virtual cat companion for Quest 3 with sophisticated AI, persistent memory, aging, and breeding.

## Accessories Included

🎾 **Toys:**
- Paper Ball - crinkly, rollable, cats love batting it
- Toy Mouse - irresistible prey, very high interest
- String Toy - dangles and wiggles, physics-based

📦 **Furniture:**
- Cardboard Box - cat can jump in and hide, boosts comfort
- Food Dish - fillable, cat learns location, tracks hunger
- Water Dish - same as food but for hydration

🪥 **Care:**
- Cat Brush - groom your cat, increases affection

All accessories generated via **Window > Virtual Cat > Generate Accessories**

## Quick Start

### 1. Open in Unity
- Open Unity Hub
- Click "Open" and select this `Unity` folder
- Unity 2022.3 LTS or newer required

### 2. Install Required Packages
Open Package Manager (Window > Package Manager) and install:

**Via Unity Registry:**
- Animation Rigging
- AI Navigation

**Via "Add package from git URL":**
```
com.meta.xr.sdk.all
```
Or download Meta XR All-in-One SDK from Asset Store.

### 3. Get a Cat Model
You need a rigged, animated cat model. Options:

**Free:**
1. Go to [Sketchfab](https://sketchfab.com/search?q=cat+rigged+animated&type=models)
2. Find "Realistic Animated Walking Cat" or similar
3. Download as FBX
4. Import into `Assets/Models/`

**Paid (Better Quality):**
1. Open Asset Store (Window > Asset Store)
2. Search "Fully Animated Cats" or "Cu Cat"
3. Purchase and Import

### 4. Run Setup Wizard
1. Go to **Window > Virtual Cat > Setup Wizard**
2. Drag your cat model prefab into the slot
3. Set name, personality, starting age
4. Click "Create Virtual Cat"

### 5. Generate Animator
1. Go to **Window > Virtual Cat > Generate Animator**
2. Drag animation clips into the slots
3. Click "Generate Animator Controller"
4. Assign to your cat's Animator component

### 6. Configure for Quest 3
1. File > Build Settings > Android
2. Player Settings:
   - Minimum API Level: 29
   - Target API Level: 32+
   - Scripting Backend: IL2CPP
3. XR Plug-in Management: Enable Oculus
4. Add OVRCameraRig to scene
5. Enable Passthrough on OVRCameraRig

### 7. Build and Test
1. Connect Quest 3 via USB or use Air Link
2. File > Build and Run
3. Complete Room Setup on Quest if needed
4. Cat will spawn and start exploring!

## Project Structure

```
Assets/
├── Scripts/
│   ├── Core/
│   │   ├── CatController.cs      # Main controller
│   │   ├── NeedsSystem.cs        # Hunger, energy, etc.
│   │   ├── EmotionSystem.cs      # Emotional states
│   │   ├── MemorySystem.cs       # Persistent learning
│   │   └── LifeCycleSystem.cs    # Aging & breeding
│   ├── AI/
│   │   ├── BehaviorTree.cs       # Behavior state machine
│   │   └── EnvironmentScanner.cs # Quest scene understanding
│   ├── Movement/
│   │   ├── CatLocomotion.cs      # NavMesh movement
│   │   └── ProceduralAnimation.cs # Secondary motion
│   └── Interaction/
│       └── PlayerInteraction.cs  # Hand tracking, petting
├── Editor/
│   ├── VirtualCatSetupWizard.cs  # Easy setup
│   └── CatAnimatorGenerator.cs   # Animator creation
├── Models/         # Put cat model here
├── Animations/     # Animation clips
├── Audio/          # Purrs, meows, etc.
├── Prefabs/        # Cat prefab, accessories
└── Scenes/         # Main scene
```

## Features

### AI Behavior
- 18 different behaviors (idle, walking, sleeping, playing, etc.)
- Needs system (hunger, energy, boredom, affection, comfort)
- Emotional states derived from needs
- Uses Quest 3 scene understanding to navigate real furniture

### Persistent Memory
- Learns its name after being called ~5 times
- Remembers food bowl location
- Learns your routine (feeding times, when you're home)
- Tracks bond strength and trust level
- Saves to device, survives app restarts

### Life Cycle
- 6 age stages: Kitten → Junior → Prime → Mature → Senior → Geriatric
- Physical growth (kittens are 40% size)
- Behavior changes with age
- Female cats can breed and have kittens
- Genetics inheritance for kittens

### Interaction
- Hand tracking for petting (head, chin, back, belly)
- Responds with purring, leaning in
- Can get overstimulated (belly rubs!)
- Responds to being called

## Required Animations

| Animation | Description | Required? |
|-----------|-------------|-----------|
| Idle_Sit | Sitting idle | Yes |
| Idle_Stand | Standing idle | Optional |
| Idle_Lie | Lying down | Optional |
| Walk | Walking cycle | Yes |
| Trot | Fast walk | Optional |
| Run | Running cycle | Yes |
| Sleep | Sleeping pose | Yes |
| Groom | Self-cleaning | Optional |
| Eat | Eating | Optional |
| Play | Playing/pouncing | Optional |
| Jump | Jump animation | Optional |
| Meow | Vocalization | Optional |

## Troubleshooting

**Cat doesn't move:**
- Check NavMeshAgent is on a NavMesh
- Bake NavMesh (Window > AI > Navigation)
- Check EnvironmentScanner found floor planes

**Hand tracking not working:**
- Enable Hand Tracking in Quest settings
- Check OVRHand components are in scene
- Verify PlayerInteraction has hand references

**Cat falls through floor:**
- Quest Scene Understanding may not have floor
- Add fallback floor collider under OVRCameraRig

**Poor performance:**
- Reduce cat model poly count
- Disable fur shaders
- Lower animation update frequency

## Tips

- Start with a placeholder cat to test AI
- Test on Quest often - behavior differs from Editor
- Adjust time scaling for faster/slower aging
- Place food bowl in same spot to help cat learn
- Call cat's name consistently for faster recognition

## Credits

Created with OpenClaw AI assistant.
Cat AI framework by VirtualCat project.
