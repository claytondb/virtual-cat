using UnityEngine;

namespace VirtualCat.Interaction
{
    /// <summary>
    /// String/ribbon toy that dangles and wiggles enticingly.
    /// Can be attached to a wand or held directly.
    /// </summary>
    public class StringToy : CatToy
    {
        [Header("String Settings")]
        public int segmentCount = 10;
        public float segmentLength = 0.05f;
        public float stringWidth = 0.01f;
        public Color stringColor = Color.red;
        
        [Header("Physics")]
        public float stringStiffness = 50f;
        public float stringDamping = 5f;
        public float wiggleAmount = 0.1f;
        public float wiggleSpeed = 5f;
        
        private LineRenderer lineRenderer;
        private Vector3[] segmentPositions;
        private Vector3[] segmentVelocities;
        private float wigglePhase;
        
        protected override void Awake()
        {
            base.Awake();
            toyType = ToyType.String;
            toyName = "String";
            interestLevel = 0.9f; // Cats LOVE string
            
            SetupLineRenderer();
            InitializeSegments();
        }
        
        void SetupLineRenderer()
        {
            lineRenderer = GetComponent<LineRenderer>();
            if (lineRenderer == null)
            {
                lineRenderer = gameObject.AddComponent<LineRenderer>();
            }
            
            lineRenderer.positionCount = segmentCount;
            lineRenderer.startWidth = stringWidth;
            lineRenderer.endWidth = stringWidth * 0.5f;
            lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
            lineRenderer.startColor = stringColor;
            lineRenderer.endColor = stringColor;
            lineRenderer.useWorldSpace = true;
        }
        
        void InitializeSegments()
        {
            segmentPositions = new Vector3[segmentCount];
            segmentVelocities = new Vector3[segmentCount];
            
            for (int i = 0; i < segmentCount; i++)
            {
                segmentPositions[i] = transform.position + Vector3.down * i * segmentLength;
                segmentVelocities[i] = Vector3.zero;
            }
        }
        
        protected override void Update()
        {
            base.Update();
            UpdateStringPhysics();
            UpdateLineRenderer();
        }
        
        void UpdateStringPhysics()
        {
            wigglePhase += Time.deltaTime * wiggleSpeed;
            
            // First segment follows the handle
            segmentPositions[0] = transform.position;
            
            // Simulate each segment
            for (int i = 1; i < segmentCount; i++)
            {
                Vector3 currentPos = segmentPositions[i];
                Vector3 previousPos = segmentPositions[i - 1];
                
                // Direction to previous segment
                Vector3 toParent = previousPos - currentPos;
                float distance = toParent.magnitude;
                
                // Spring force to maintain segment length
                Vector3 springForce = Vector3.zero;
                if (distance > segmentLength)
                {
                    springForce = toParent.normalized * (distance - segmentLength) * stringStiffness;
                }
                
                // Gravity
                Vector3 gravity = Vector3.down * 9.8f;
                
                // Wiggle when being held/moved
                Vector3 wiggle = Vector3.zero;
                if (isBeingHeld || wasMoving)
                {
                    wiggle = new Vector3(
                        Mathf.Sin(wigglePhase + i * 0.5f),
                        0,
                        Mathf.Cos(wigglePhase * 1.3f + i * 0.5f)
                    ) * wiggleAmount;
                }
                
                // Apply forces
                Vector3 acceleration = springForce + gravity + wiggle;
                segmentVelocities[i] += acceleration * Time.deltaTime;
                segmentVelocities[i] *= (1f - stringDamping * Time.deltaTime);
                
                segmentPositions[i] += segmentVelocities[i] * Time.deltaTime;
                
                // Constrain to segment length
                Vector3 newToParent = previousPos - segmentPositions[i];
                if (newToParent.magnitude > segmentLength * 1.5f)
                {
                    segmentPositions[i] = previousPos - newToParent.normalized * segmentLength;
                }
            }
        }
        
        void UpdateLineRenderer()
        {
            lineRenderer.SetPositions(segmentPositions);
        }
        
        public Vector3 GetEndPosition()
        {
            return segmentPositions[segmentCount - 1];
        }
        
        public override void OnCatInteract()
        {
            base.OnCatInteract();
            
            // Add chaos to the string when cat bats at it
            for (int i = 1; i < segmentCount; i++)
            {
                segmentVelocities[i] += Random.insideUnitSphere * 2f;
            }
        }
    }
}
