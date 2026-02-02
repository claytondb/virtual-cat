using UnityEngine;
using UnityEngine.AI;

namespace VirtualCat.Movement
{
    public class CatLocomotion : MonoBehaviour
    {
        [Header("References")]
        public NavMeshAgent agent;
        public Animator animator;
        public ProceduralAnimation proceduralAnim;
        
        [Header("Movement Settings")]
        public float walkSpeed = 0.8f;
        public float trotSpeed = 2f;
        public float runSpeed = 5f;
        public float turnSpeed = 180f;
        public float arrivalThreshold = 0.3f;
        
        [Header("Current State")]
        public MovementState currentState = MovementState.Idle;
        public float currentSpeed;
        public Vector3 targetPosition;
        public Transform targetTransform;
        public float targetStopDistance;
        
        [Header("Animation")]
        public string speedParam = "Speed";
        public string turnParam = "Turn";
        public string groundedParam = "Grounded";
        public string jumpParam = "Jump";
        
        public bool HasArrived => Vector3.Distance(transform.position, GetDestination()) < arrivalThreshold;
        public bool IsMoving => currentState != MovementState.Idle;
        
        public enum MovementState
        {
            Idle,
            Walking,
            Trotting,
            Running,
            Jumping
        }
        
        void Awake()
        {
            if (agent == null)
                agent = GetComponent<NavMeshAgent>();
            if (animator == null)
                animator = GetComponent<Animator>();
        }
        
        void Start()
        {
            if (agent != null)
            {
                agent.speed = walkSpeed;
                agent.angularSpeed = turnSpeed;
                agent.stoppingDistance = arrivalThreshold;
            }
        }
        
        void Update()
        {
            UpdateMovement();
            UpdateAnimation();
            
            // Follow target transform if set
            if (targetTransform != null)
            {
                Vector3 targetPos = targetTransform.position;
                if (Vector3.Distance(transform.position, targetPos) > targetStopDistance + 0.5f)
                {
                    SetDestination(targetPos);
                }
            }
        }
        
        void UpdateMovement()
        {
            if (agent == null || !agent.isOnNavMesh) return;
            
            currentSpeed = agent.velocity.magnitude;
            
            // Determine movement state based on speed
            if (currentSpeed < 0.1f)
            {
                currentState = MovementState.Idle;
            }
            else if (currentSpeed < walkSpeed + 0.5f)
            {
                currentState = MovementState.Walking;
            }
            else if (currentSpeed < trotSpeed + 0.5f)
            {
                currentState = MovementState.Trotting;
            }
            else
            {
                currentState = MovementState.Running;
            }
        }
        
        void UpdateAnimation()
        {
            if (animator == null) return;
            
            // Speed for blend tree
            animator.SetFloat(speedParam, currentSpeed);
            
            // Turn amount for leaning
            if (agent != null && agent.velocity.magnitude > 0.1f)
            {
                Vector3 desiredDir = agent.desiredVelocity.normalized;
                Vector3 currentDir = transform.forward;
                float turnAmount = Vector3.SignedAngle(currentDir, desiredDir, Vector3.up) / 90f;
                animator.SetFloat(turnParam, Mathf.Clamp(turnAmount, -1f, 1f));
            }
            else
            {
                animator.SetFloat(turnParam, 0);
            }
            
            animator.SetBool(groundedParam, IsGrounded());
        }
        
        bool IsGrounded()
        {
            return Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 0.2f);
        }
        
        Vector3 GetDestination()
        {
            if (targetTransform != null)
                return targetTransform.position;
            return targetPosition;
        }
        
        void SetDestination(Vector3 destination)
        {
            if (agent != null && agent.isOnNavMesh)
            {
                agent.SetDestination(destination);
            }
        }
        
        // Public movement commands
        
        public void MoveTo(Vector3 position)
        {
            targetPosition = position;
            targetTransform = null;
            targetStopDistance = arrivalThreshold;
            
            agent.speed = walkSpeed;
            SetDestination(position);
        }
        
        public void TrotTo(Vector3 position)
        {
            targetPosition = position;
            targetTransform = null;
            targetStopDistance = arrivalThreshold;
            
            agent.speed = trotSpeed;
            SetDestination(position);
        }
        
        public void RunTo(Vector3 position)
        {
            targetPosition = position;
            targetTransform = null;
            targetStopDistance = arrivalThreshold;
            
            agent.speed = runSpeed;
            SetDestination(position);
        }
        
        public void MoveToTarget(Transform target, float stopDistance = 0.5f)
        {
            targetTransform = target;
            targetStopDistance = stopDistance;
            
            agent.speed = walkSpeed;
            agent.stoppingDistance = stopDistance;
        }
        
        public void Stop()
        {
            targetTransform = null;
            if (agent != null && agent.isOnNavMesh)
            {
                agent.ResetPath();
            }
            currentState = MovementState.Idle;
        }
        
        public void LookAt(Vector3 position)
        {
            Vector3 direction = (position - transform.position).normalized;
            direction.y = 0;
            
            if (direction.magnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    targetRotation,
                    turnSpeed * Time.deltaTime
                );
            }
        }
        
        public void JumpTo(Vector3 position)
        {
            if (currentState == MovementState.Jumping) return;
            
            currentState = MovementState.Jumping;
            
            // Disable agent during jump
            if (agent != null)
                agent.enabled = false;
            
            // Trigger jump animation
            if (animator != null)
                animator.SetTrigger(jumpParam);
            
            // Calculate jump arc
            StartCoroutine(PerformJump(position));
        }
        
        System.Collections.IEnumerator PerformJump(Vector3 targetPos)
        {
            Vector3 startPos = transform.position;
            float jumpDuration = 0.6f;
            float jumpHeight = Mathf.Max(0.5f, (targetPos.y - startPos.y) + 0.3f);
            float elapsed = 0;
            
            // Face target
            Vector3 dir = (targetPos - startPos).normalized;
            dir.y = 0;
            transform.rotation = Quaternion.LookRotation(dir);
            
            while (elapsed < jumpDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / jumpDuration;
                
                // Horizontal movement (linear)
                Vector3 horizontal = Vector3.Lerp(startPos, targetPos, t);
                
                // Vertical movement (parabola)
                float verticalOffset = jumpHeight * 4f * t * (1f - t);
                
                transform.position = new Vector3(
                    horizontal.x,
                    Mathf.Lerp(startPos.y, targetPos.y, t) + verticalOffset,
                    horizontal.z
                );
                
                yield return null;
            }
            
            transform.position = targetPos;
            
            // Re-enable agent
            if (agent != null)
            {
                agent.enabled = true;
                agent.Warp(targetPos);
            }
            
            currentState = MovementState.Idle;
        }
        
        // Utility
        
        public float GetDistanceTo(Vector3 position)
        {
            if (agent != null && agent.isOnNavMesh)
            {
                NavMeshPath path = new NavMeshPath();
                agent.CalculatePath(position, path);
                
                float distance = 0;
                for (int i = 0; i < path.corners.Length - 1; i++)
                {
                    distance += Vector3.Distance(path.corners[i], path.corners[i + 1]);
                }
                return distance;
            }
            
            return Vector3.Distance(transform.position, position);
        }
        
        public bool CanReach(Vector3 position)
        {
            if (agent == null || !agent.isOnNavMesh) return false;
            
            NavMeshPath path = new NavMeshPath();
            return agent.CalculatePath(position, path) && 
                   path.status == NavMeshPathStatus.PathComplete;
        }
    }
}
