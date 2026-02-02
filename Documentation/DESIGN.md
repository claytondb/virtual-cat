# Virtual Cat - Mixed Reality Pet for Quest 3

## Overview
A hyper-realistic virtual cat companion that lives in your real space using Quest 3's mixed reality capabilities. The cat has sophisticated AI that drives natural, believable behavior.

## Core Systems

### 1. Needs System
The cat has internal drives that influence behavior:
- **Hunger** (0-100): Increases over time, satisfied by eating
- **Energy** (0-100): Decreases with activity, restored by sleeping
- **Boredom** (0-100): Increases when idle, decreased by play/exploration
- **Affection** (0-100): Social need, satisfied by player interaction
- **Comfort** (0-100): Environmental comfort (warm spots, soft surfaces)

### 2. Emotional States
Derived from needs and environmental factors:
- Content, Happy, Playful, Curious, Sleepy, Hungry, Anxious, Scared, Affectionate

### 3. Behavior State Machine
- **Idle**: Sitting, standing, looking around
- **Walking**: Casual movement, exploring
- **Running**: Quick movement, playing, startled
- **Sleeping**: Curled up, stretched out, napping
- **Grooming**: Cleaning self
- **Playing**: With toys, chasing, pouncing
- **Eating**: At food bowl
- **Seeking**: Looking for player, food, comfort
- **Curious**: Investigating objects, sounds
- **Affectionate**: Rubbing against player, purring, seeking pets

### 4. Environmental Awareness (Quest 3 Scene Understanding)
- Detects real furniture (tables, couches, beds)
- Finds walkable floor areas
- Identifies elevated surfaces to jump on
- Recognizes "sunny spots" (bright areas)
- Avoids obstacles and walls

### 5. Player Interaction
- **Petting**: Responds to hand proximity/touch with purring, leaning in
- **Calling**: Comes when called (voice recognition or gesture)
- **Playing**: Chases hand movements, laser pointer, toys
- **Feeding**: Eating animation at virtual food bowl
- **Picking up**: Can be held (with physics response)

### 6. Movement & Animation
- Procedural IK for paw placement on uneven surfaces
- Physics-based tail with emotional expression
- Ear rotation based on attention/sound direction
- Eye tracking (follows player, interesting objects)
- Blinking, breathing, subtle idle animations
- Smooth transitions between animation states

## Technical Requirements

### Unity Packages
- Meta XR SDK (passthrough, scene understanding, hand tracking)
- Animation Rigging (procedural IK)
- ProBuilder (for debug visualization)

### Cat Model Requirements
- High-poly realistic cat mesh
- Full skeleton with face bones
- Blend shapes for facial expressions
- Multiple fur color variants
- Animation set:
  - Idle (sit, stand, lie down variants)
  - Walk, trot, run
  - Jump up, jump down
  - Sleep (curled, stretched)
  - Groom (various)
  - Play (pounce, chase, bat)
  - Eat, drink
  - Affection (rub, headbutt, roll)
  - Reactions (startle, hiss, meow)

## Behavior Examples

### Morning Routine
1. Cat wakes up, stretches
2. Grooms briefly
3. Walks to food bowl, eats
4. Explores the room
5. Finds a sunny spot, lies down

### Player Comes Home
1. Cat perks up at sound/movement
2. Runs to greet player
3. Rubs against legs
4. Meows for attention
5. If petted, purrs and leans in
6. Follows player around for a bit

### Play Session
1. Player waves hand/toy
2. Cat's pupils dilate, ears forward
3. Crouches, wiggles butt
4. Pounces at target
5. Bats at it, chases if it moves
6. Eventually tires, lies down panting

### Nighttime
1. Energy drops, cat gets sleepy
2. Finds a cozy spot (couch, bed, cat bed)
3. Circles, kneads
4. Curls up, tucks nose
5. Occasional sleep twitches
6. Deep sleep, slow breathing

## Persistent Memory System

The cat learns and remembers:

### Name Recognition
- Cat starts not knowing its name
- When called repeatedly with same name, confidence builds
- After ~5 consistent calls, cat learns to respond to that name
- Can learn multiple names/nicknames

### Spatial Memory
- Learns where food/water bowls are placed
- Remembers favorite sleeping/comfort spots
- Avoids locations where negative experiences occurred
- Remembers owner's usual locations

### Routine Learning
- Learns typical feeding times
- Anticipates when owner usually comes home
- Expects play sessions at learned times
- Gets excited/anxious before expected events

### Relationship Memory
- Bond strength grows with positive interactions
- Trust level affects willingness to be petted/held
- Remembers petting preferences (likes chin, tolerates belly)
- Tracks total interactions, play time, etc.

### Data Persistence
- All memory saved to device storage
- Survives app restarts
- Can be backed up/restored

## Life Cycle System

### Age Stages
| Stage | Age | Characteristics |
|-------|-----|-----------------|
| Kitten | 0-6 mo | Small (40% size), very playful, learning |
| Junior | 6mo-2yr | Adolescent, high energy, growing |
| Prime | 2-6 yr | Peak condition, balanced behavior |
| Mature | 6-10 yr | Calmer, established personality |
| Senior | 10-15 yr | Slowing down, sleeps more |
| Geriatric | 15+ yr | Very old, gentle, can't breed |

### Time Scaling
- Default: 1 real hour = 12 game days
- So 1 real day = ~2 weeks cat time
- Full lifespan playable in ~2-3 months real time
- Adjustable for faster/slower aging

### Physical Changes
- Kittens are 40% adult size
- Gradual growth curve to full size by 2 years
- Slight size reduction in old age
- Fur/eye changes possible (kitten blue eyes → adult color)

### Breeding System (Females)
- Heat cycles every ~3 weeks (game time)
- Can mate with male cats when in heat
- Pregnancy lasts ~63 days (game time)
- Litter size: 1-8 kittens (average 4)
- Kittens inherit genetics from both parents

### Genetics
Inherited traits:
- Coat color (black, white, orange, gray, calico, etc.)
- Coat pattern (solid, tabby, spotted, bicolor)
- Eye color (green, yellow, blue, heterochromia)
- Fur length (short, long)
- Body type (slender, normal, stocky)
- Hidden genes: health, energy, friendliness

## File Structure
```
Scripts/
  Core/
    CatController.cs      - Main controller, ties systems together
    NeedsSystem.cs        - Hunger, energy, etc.
    EmotionSystem.cs      - Emotional state derivation
    MemorySystem.cs       - Persistent learning and memory
    LifeCycleSystem.cs    - Aging, growth, breeding
  AI/
    BehaviorTree.cs       - Behavior selection logic
    BehaviorStates/       - Individual state implementations
    EnvironmentScanner.cs - Scene understanding integration
  Movement/
    CatLocomotion.cs      - Movement, pathfinding
    ProceduralAnimation.cs - IK, tail physics, ear rotation
    JumpController.cs     - Jumping to/from surfaces
  Interaction/
    PlayerInteraction.cs  - Hand tracking, petting, picking up
    VoiceCommands.cs      - "Here kitty", name recognition
    ToyInteraction.cs     - Playing with objects
```
