# Virtual Cat - Setup Guide

## Requirements

### Unity Setup
1. **Unity 2022.3 LTS** or newer
2. **Meta XR SDK** (com.meta.xr.sdk.all) - for Quest 3 support
3. **Animation Rigging** package - for procedural IK
4. **NavMesh** components - for pathfinding

### Quest 3 Setup
1. Enable **Passthrough** in project settings
2. Enable **Scene Understanding** (Spatial Data permission)
3. Enable **Hand Tracking**
4. Set up **Scene Model** in your play space using Quest's room setup

## Project Setup

### 1. Import the Scripts
Copy the `Scripts/` folder into your Unity project's Assets folder.

### 2. Configure Build Settings
- Platform: Android
- Texture Compression: ASTC
- Min API Level: 29 (Android 10)

### 3. Scene Setup
1. Create a new scene
2. Add `OVRCameraRig` prefab
3. Enable Passthrough on the OVRCameraRig
4. Add `OVRSceneManager` for room scanning

### 4. Cat Model Requirements
You need a cat 3D model with:

**Skeleton Bones:**
- Spine chain (3-4 bones)
- Head bone
- Ear bones (L/R)
- Eye bones (L/R) 
- Tail chain (5-8 bones)
- Leg IK targets (4 paws)

**Blend Shapes (optional but recommended):**
- Blink (both eyes)
- Pupil dilation
- Ears forward/back
- Mouth open

**Animations needed:**
| Animation | Description |
|-----------|-------------|
| Idle_Sit | Sitting, looking around |
| Idle_Stand | Standing still |
| Idle_Lie | Lying down relaxed |
| Walk | Walking cycle |
| Trot | Faster walk |
| Run | Running cycle |
| Sleep_Curled | Curled up sleeping |
| Sleep_Stretched | Stretched out sleeping |
| Groom_Face | Cleaning face with paw |
| Groom_Body | Licking body |
| Eat | Eating from bowl |
| Drink | Drinking water |
| Play_Pounce | Pouncing at target |
| Play_Bat | Batting at object |
| Affection_Rub | Rubbing against something |
| Affection_Roll | Happy roll |
| Jump_Up | Jumping onto surface |
| Jump_Down | Jumping off surface |
| Stretch | Waking up stretch |
| Scratch | Scratching post/surface |
| Startled | Surprise reaction |
| Hiss | Defensive hiss |
| Meow | Vocalization |

### 5. Cat GameObject Setup

Create the cat hierarchy:
```
Cat (root)
├── Model
│   ├── Body (SkinnedMeshRenderer)
│   └── Armature
│       ├── Root
│       ├── Spine1/Spine2/Spine3
│       ├── Head
│       │   ├── Ear_L / Ear_R
│       │   └── Eye_L / Eye_R
│       ├── Tail1/Tail2/Tail3...
│       └── Legs...
├── Interaction Zones
│   ├── HeadZone (empty transform)
│   ├── BackZone
│   ├── ChinZone
│   └── BellyZone
└── Audio
    └── AudioSource
```

### 6. Component Setup

**On the Cat root object, add:**
1. `CatController` - Main controller
2. `NeedsSystem` - Automatic
3. `EmotionSystem` - Automatic
4. `BehaviorTree` - AI behavior
5. `EnvironmentScanner` - Scene understanding
6. `CatLocomotion` - Movement
7. `NavMeshAgent` - Pathfinding
8. `PlayerInteraction` - Hand tracking
9. `ProceduralAnimation` - Secondary motion
10. `Animator` - Animation state machine

### 7. NavMesh Baking
The environment scanner creates walkable points from Quest's scene model, but you also need a NavMesh for pathfinding:
- Use NavMesh Surface with dynamic baking, OR
- Generate NavMesh at runtime from scene anchors

### 8. Animator Controller
Create an Animator Controller with:
- Blend Tree for locomotion (Idle → Walk → Trot → Run)
- States for each behavior animation
- Triggers: Jump, Startle, Meow, Hiss
- Booleans: IsGrounded, IsSleeping, IsEating

## Audio Setup

Recommended sounds:
- 2-3 purring loops (different intensities)
- 3-5 meow variations
- 2-3 chirps/trills
- 1-2 hisses
- Eating/drinking sounds
- Soft thuds for jumping/landing

## Testing

1. Build and deploy to Quest 3
2. Complete room setup if not done
3. Launch app - cat should appear on floor
4. Cat will scan the room and start behaving
5. Approach and try petting with tracked hands
6. Place food bowl by pinching and releasing

## Customization

### Personality
Set `CatController.personality` to adjust behavior:
- **Shy**: Cautious, slow to trust
- **Balanced**: Normal cat
- **Playful**: High energy, loves play
- **Lazy**: Sleeps a lot
- **Affectionate**: Very social

### Appearance
- Swap materials in `CatController.furMaterials`
- Adjust model scale for different cat sizes

### Behavior Tuning
- `NeedsSystem`: Adjust decay rates and thresholds
- `BehaviorTree`: Modify behavior selection weights
- `EmotionSystem`: Tune emotion thresholds

## Troubleshooting

**Cat doesn't move:**
- Check NavMeshAgent is on NavMesh
- Verify EnvironmentScanner found walkable points
- Check console for errors

**Cat doesn't respond to petting:**
- Verify hand tracking is working
- Check interaction zone transforms are positioned correctly
- Ensure OVRHand references are assigned

**Cat falls through floor:**
- Scene understanding may not have floor plane
- Add a fallback floor collider

**Poor performance:**
- Reduce fur shader complexity
- Lower animation update rate
- Reduce number of tail physics bones

## Recommended Cat Models

Free/Paid options:
- Unity Asset Store: Search "realistic cat"
- Sketchfab: Filter for rigged, animated cats
- TurboSquid: Professional quality models
- Custom: Commission from 3D artist

Look for models specifically rigged for games with blend shapes for expressions.
