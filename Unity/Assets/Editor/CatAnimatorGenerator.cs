using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;

namespace VirtualCat.Editor
{
    /// <summary>
    /// Generates the Animator Controller for the Virtual Cat with all required states and transitions.
    /// </summary>
    public class CatAnimatorGenerator : EditorWindow
    {
        private AnimationClip idleSit;
        private AnimationClip idleStand;
        private AnimationClip idleLie;
        private AnimationClip walk;
        private AnimationClip trot;
        private AnimationClip run;
        private AnimationClip sleep;
        private AnimationClip groom;
        private AnimationClip eat;
        private AnimationClip play;
        private AnimationClip jump;
        private AnimationClip meow;
        
        private string controllerName = "CatAnimator";
        
        [MenuItem("Window/Virtual Cat/Generate Animator")]
        public static void ShowWindow()
        {
            GetWindow<CatAnimatorGenerator>("Cat Animator Generator");
        }
        
        void OnGUI()
        {
            GUILayout.Label("Cat Animator Controller Generator", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Drag your animation clips here to generate a complete Animator Controller.\n" +
                "Leave slots empty if you don't have that animation - placeholders will be created.",
                MessageType.Info);
            
            GUILayout.Space(10);
            
            controllerName = EditorGUILayout.TextField("Controller Name", controllerName);
            
            GUILayout.Space(10);
            GUILayout.Label("Idle Animations", EditorStyles.boldLabel);
            idleSit = (AnimationClip)EditorGUILayout.ObjectField("Idle Sit", idleSit, typeof(AnimationClip), false);
            idleStand = (AnimationClip)EditorGUILayout.ObjectField("Idle Stand", idleStand, typeof(AnimationClip), false);
            idleLie = (AnimationClip)EditorGUILayout.ObjectField("Idle Lie Down", idleLie, typeof(AnimationClip), false);
            
            GUILayout.Space(10);
            GUILayout.Label("Movement Animations", EditorStyles.boldLabel);
            walk = (AnimationClip)EditorGUILayout.ObjectField("Walk", walk, typeof(AnimationClip), false);
            trot = (AnimationClip)EditorGUILayout.ObjectField("Trot", trot, typeof(AnimationClip), false);
            run = (AnimationClip)EditorGUILayout.ObjectField("Run", run, typeof(AnimationClip), false);
            jump = (AnimationClip)EditorGUILayout.ObjectField("Jump", jump, typeof(AnimationClip), false);
            
            GUILayout.Space(10);
            GUILayout.Label("Behavior Animations", EditorStyles.boldLabel);
            sleep = (AnimationClip)EditorGUILayout.ObjectField("Sleep", sleep, typeof(AnimationClip), false);
            groom = (AnimationClip)EditorGUILayout.ObjectField("Groom", groom, typeof(AnimationClip), false);
            eat = (AnimationClip)EditorGUILayout.ObjectField("Eat", eat, typeof(AnimationClip), false);
            play = (AnimationClip)EditorGUILayout.ObjectField("Play/Pounce", play, typeof(AnimationClip), false);
            meow = (AnimationClip)EditorGUILayout.ObjectField("Meow", meow, typeof(AnimationClip), false);
            
            GUILayout.Space(20);
            
            if (GUILayout.Button("Generate Animator Controller", GUILayout.Height(40)))
            {
                GenerateController();
            }
        }
        
        void GenerateController()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Save Animator Controller",
                controllerName,
                "controller",
                "Choose location for the Animator Controller"
            );
            
            if (string.IsNullOrEmpty(path)) return;
            
            // Create the controller
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            
            // Add parameters
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Turn", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsSleeping", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsEating", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsGrooming", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsPlaying", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Meow", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("IdleVariant", AnimatorControllerParameterType.Int);
            
            // Get the root state machine
            var rootStateMachine = controller.layers[0].stateMachine;
            
            // Create Locomotion Blend Tree
            var locomotionState = rootStateMachine.AddState("Locomotion", new Vector3(300, 0, 0));
            var locomotionTree = new BlendTree();
            locomotionTree.name = "Locomotion";
            locomotionTree.blendParameter = "Speed";
            locomotionTree.blendType = BlendTreeType.Simple1D;
            
            // Add motion to blend tree
            locomotionTree.AddChild(idleSit ?? CreatePlaceholderClip("IdleSit"), 0f);
            locomotionTree.AddChild(walk ?? CreatePlaceholderClip("Walk"), 1f);
            locomotionTree.AddChild(trot ?? CreatePlaceholderClip("Trot"), 2.5f);
            locomotionTree.AddChild(run ?? CreatePlaceholderClip("Run"), 5f);
            
            locomotionState.motion = locomotionTree;
            
            // Create behavior states
            var sleepState = CreateState(rootStateMachine, "Sleep", sleep, new Vector3(500, 100, 0));
            var groomState = CreateState(rootStateMachine, "Groom", groom, new Vector3(500, 200, 0));
            var eatState = CreateState(rootStateMachine, "Eat", eat, new Vector3(500, 300, 0));
            var playState = CreateState(rootStateMachine, "Play", play, new Vector3(500, 400, 0));
            
            // Create action states
            var jumpState = CreateState(rootStateMachine, "Jump", jump, new Vector3(100, 200, 0));
            var meowState = CreateState(rootStateMachine, "Meow", meow, new Vector3(100, 300, 0));
            
            // Set default state
            rootStateMachine.defaultState = locomotionState;
            
            // Create transitions
            // Locomotion <-> Sleep
            var toSleep = locomotionState.AddTransition(sleepState);
            toSleep.AddCondition(AnimatorConditionMode.If, 0, "IsSleeping");
            toSleep.duration = 0.5f;
            
            var fromSleep = sleepState.AddTransition(locomotionState);
            fromSleep.AddCondition(AnimatorConditionMode.IfNot, 0, "IsSleeping");
            fromSleep.duration = 0.5f;
            
            // Locomotion <-> Eat
            var toEat = locomotionState.AddTransition(eatState);
            toEat.AddCondition(AnimatorConditionMode.If, 0, "IsEating");
            toEat.duration = 0.3f;
            
            var fromEat = eatState.AddTransition(locomotionState);
            fromEat.AddCondition(AnimatorConditionMode.IfNot, 0, "IsEating");
            fromEat.duration = 0.3f;
            
            // Locomotion <-> Groom
            var toGroom = locomotionState.AddTransition(groomState);
            toGroom.AddCondition(AnimatorConditionMode.If, 0, "IsGrooming");
            toGroom.duration = 0.3f;
            
            var fromGroom = groomState.AddTransition(locomotionState);
            fromGroom.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrooming");
            fromGroom.duration = 0.3f;
            
            // Locomotion <-> Play
            var toPlay = locomotionState.AddTransition(playState);
            toPlay.AddCondition(AnimatorConditionMode.If, 0, "IsPlaying");
            toPlay.duration = 0.2f;
            
            var fromPlay = playState.AddTransition(locomotionState);
            fromPlay.AddCondition(AnimatorConditionMode.IfNot, 0, "IsPlaying");
            fromPlay.duration = 0.2f;
            
            // Any State -> Jump (trigger)
            var anyToJump = rootStateMachine.AddAnyStateTransition(jumpState);
            anyToJump.AddCondition(AnimatorConditionMode.If, 0, "Jump");
            anyToJump.duration = 0.1f;
            
            var jumpToLoco = jumpState.AddTransition(locomotionState);
            jumpToLoco.hasExitTime = true;
            jumpToLoco.exitTime = 0.9f;
            jumpToLoco.duration = 0.1f;
            
            // Any State -> Meow (trigger)
            var anyToMeow = rootStateMachine.AddAnyStateTransition(meowState);
            anyToMeow.AddCondition(AnimatorConditionMode.If, 0, "Meow");
            anyToMeow.duration = 0.1f;
            
            var meowToLoco = meowState.AddTransition(locomotionState);
            meowToLoco.hasExitTime = true;
            meowToLoco.exitTime = 0.9f;
            meowToLoco.duration = 0.1f;
            
            // Save
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            
            EditorUtility.DisplayDialog("Animator Created", 
                $"Animator Controller created at:\n{path}\n\n" +
                "Assign it to your cat's Animator component.", "OK");
            
            Selection.activeObject = controller;
        }
        
        AnimatorState CreateState(AnimatorStateMachine machine, string name, AnimationClip clip, Vector3 position)
        {
            var state = machine.AddState(name, position);
            state.motion = clip ?? CreatePlaceholderClip(name);
            return state;
        }
        
        AnimationClip CreatePlaceholderClip(string name)
        {
            var clip = new AnimationClip();
            clip.name = name + "_Placeholder";
            
            // Create a simple placeholder animation (no actual keyframes)
            // In production, you'd replace these with real animations
            
            string folderPath = "Assets/Animations/Placeholders";
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                AssetDatabase.CreateFolder("Assets/Animations", "Placeholders");
            }
            
            string clipPath = $"{folderPath}/{clip.name}.anim";
            
            if (!File.Exists(clipPath))
            {
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            
            return clip;
        }
    }
}
