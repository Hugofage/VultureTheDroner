using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Playables;
using UnityEngine.Animations;

namespace DRONER.Environment
{
    /// <summary>
    /// Single-file bird manager.
    /// - Spawns individual birds (no flocks) that wander within a defined area at a target altitude band.
    /// - Each bird has a trigger collider + kinematic Rigidbody so collisions fire reliably.
    /// - Colliding with the drone/camera inflicts damage via DRONER.Gameplay.DroneHealth.
    /// - Per-bird animation alternation using Playables (no Animator Controller required) OR Legacy fallback.
    /// - Local avoidance so birds don't fly through each other.
    /// </summary>
    public class BirdSystem : MonoBehaviour
    {
        [Header("Bird Prefabs (visual only)")]
        [Tooltip("If set, a single fallback prefab used when the list below is empty.")]
        [SerializeField] private GameObject birdPrefab;

        [Tooltip("Optional: assign multiple variants (e.g., different models/skins). Not required for animation alternation.")]
        [SerializeField] private List<GameObject> birdPrefabs = new List<GameObject>();

        [Tooltip("If true, spawns will alternate through the list instead of random.")]
        [SerializeField] private bool alternateVariants = false;

        private int _nextVariantIndex = 0;

        [Header("Population")]
        [SerializeField] private int targetBirdCount = 20;
        [SerializeField] private int maxBirdCount = 40;

        [Header("Map Area (XZ bounds)")]
        [Tooltip("Birds will spawn and wander within the XZ extents of this Transform (use scale to define width/length). If null, a 300x300 default is used.")]
        [SerializeField] private Transform spawnArea;

        [Header("Altitude")]
        [SerializeField] private float minAltitude = 60f;
        [SerializeField] private float maxAltitude = 90f;
        [SerializeField] private float altitudeLerp = 2f;

        [Header("Movement")]
        [SerializeField] private Vector2 speedRange = new Vector2(12f, 22f);
        [SerializeField] private float turnRate = 120f;
        [SerializeField] private Vector2 retargetIntervalRange = new Vector2(4f, 10f);

        [Header("Local Avoidance")]
        [Tooltip("Enable simple separation so birds don't overlap.")]
        [SerializeField] private bool enableSeparation = true;
        [Tooltip("Radius within which birds repel each other (keep this >= 2 * birdTriggerRadius).")]
        [SerializeField] private float separationRadius = 2.0f;
        [Tooltip("Weight of the separation steering vs. target direction (0.0–3.0 typical).")]
        [SerializeField] private float separationWeight = 1.2f;
        [Tooltip("If birds still get too close, a small push keeps them apart at this minimum distance.")]
        [SerializeField] private float hardSeparationDistance = 1.4f;

        [Header("Spawning")]
        [SerializeField] private float spawnCheckInterval = 2f;
        [SerializeField] private float edgeBuffer = 10f;

        [Header("Collision → Drone Damage")]
        [SerializeField] private int collisionDamage = 1;
        [SerializeField] private float birdHitCooldown = 1.0f;
        [SerializeField] private float birdTriggerRadius = 0.9f;

        [Header("Clip Alternation (NO controller)")]
        [Tooltip("Use two AnimationClips directly via Playables. No Animator Controller needed.")]
        [SerializeField] private bool useClipsWithoutController = true;
        [SerializeField] private AnimationClip clipA;
        [SerializeField] private AnimationClip clipB;
        [Tooltip("Seconds between switches (random within range).")]
        [SerializeField] private Vector2 stateSwitchIntervalRange = new Vector2(3f, 7f);
        [Tooltip("Crossfade duration when switching clips.")]
        [SerializeField] private float crossFadeDuration = 0.25f;
        [Tooltip("Randomize starting time to desync flaps/motions.")]
        [SerializeField] private bool randomizeStartTime = true;

        [Header("Legacy Fallback (only if not using Playables)")]
        [Tooltip("If you prefer Legacy Animation, assign two clips here and set useClipsWithoutController=false.")]
        [SerializeField] private AnimationClip legacyClipA;
        [SerializeField] private AnimationClip legacyClipB;

        [Header("Culling/Despawn")]
        [SerializeField] private float softOutOfBoundsMargin = 25f;
        [SerializeField] private float maxCameraDistance = 350f;

        [Header("Debug")]
        [SerializeField] private bool showDebugGizmos = false;
        [SerializeField] private Color areaGizmoColor = new Color(0f, 0.7f, 1f, 0.08f);

        // Runtime
        private readonly List<BirdAgent> _agents = new List<BirdAgent>();
        private Camera _cam;
        private float _nextSpawnCheck;

        // ---------------- internal agent ----------------
        private class BirdAgent : MonoBehaviour
        {
            public BirdSystem mgr;
            public float speed;
            public float nextRetargetTime;
            public float chosenAltitude;
            public float lastHitTime;
            public Vector3 targetXZ;

            // Local avoidance
            private const float EPS = 0.0001f;

            // Animation — Playables (preferred)
            private bool playablesActive;
            private PlayableGraph graph;
            private AnimationMixerPlayable mixer;
            private AnimationClipPlayable pA, pB;
            private int currentIndex;           // 0 uses clipA, 1 uses clipB
            private bool fading;
            private float fadeT;
            private float nextSwitchTime;

            // Legacy fallback
            private Animation legacy;
            private string legacyAName, legacyBName;
            private bool legacyAlternation;

            // Physics for trigger hits
            private Rigidbody rb;
            private SphereCollider sphere;

            private void Awake()
            {
                rb = gameObject.GetComponent<Rigidbody>();
                if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

                sphere = gameObject.GetComponent<SphereCollider>();
                if (sphere == null) sphere = gameObject.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
            }

            public void Init(BirdSystem system)
            {
                mgr = system;
                sphere.radius = Mathf.Max(0.05f, mgr.birdTriggerRadius);

                speed = Random.Range(system.speedRange.x, system.speedRange.y);
                chosenAltitude = Random.Range(system.minAltitude, system.maxAltitude);
                SetNextTarget();

                // Prefer Playables with two clips (no controller)
                if (mgr.useClipsWithoutController && mgr.clipA != null)
                {
                    var animator = GetComponentInChildren<Animator>(true);
                    if (animator == null) animator = gameObject.AddComponent<Animator>(); // no controller needed
                    SetupPlayables(animator, mgr.clipA, mgr.clipB);
                }
                else
                {
                    // Legacy fallback if requested
                    legacy = GetComponentInChildren<Animation>(true);
                    if (!mgr.useClipsWithoutController && legacy != null)
                    {
                        SetupLegacy(legacy, mgr.legacyClipA, mgr.legacyClipB);
                    }
                }
            }

            private void SetupPlayables(Animator animator, AnimationClip a, AnimationClip b)
            {
                try
                {
                    graph = PlayableGraph.Create("BirdAgentGraph");
                    graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

                    var output = AnimationPlayableOutput.Create(graph, "AnimOut", animator);

                    if (a == null)
                    {
                        // Nothing to play
                        graph.Destroy();
                        playablesActive = false;
                        return;
                    }

                    // Create playables
                    pA = AnimationClipPlayable.Create(graph, a);
                    if (mgr.randomizeStartTime && a.length > 0.01f)
                    {
                        pA.SetTime(Random.Range(0f, a.length));
                        pA.SetSpeed(1f);
                    }
                    pA.SetApplyFootIK(false);

                    if (b != null)
                    {
                        pB = AnimationClipPlayable.Create(graph, b);
                        if (mgr.randomizeStartTime && b.length > 0.01f)
                        {
                            pB.SetTime(Random.Range(0f, b.length));
                            pB.SetSpeed(1f);
                        }
                        pB.SetApplyFootIK(false);

                        mixer = AnimationMixerPlayable.Create(graph, 2, true);
                        graph.Connect(pA, 0, mixer, 0);
                        graph.Connect(pB, 0, mixer, 1);
                        mixer.SetInputWeight(0, 1f);
                        mixer.SetInputWeight(1, 0f);
                        currentIndex = 0;
                        fading = false;
                        ScheduleNextSwitch();

                        output.SetSourcePlayable(mixer);
                    }
                    else
                    {
                        // Only one clip provided — no alternation
                        output.SetSourcePlayable(pA);
                        currentIndex = 0;
                    }

                    graph.Play();
                    playablesActive = true;
                }
                catch
                {
                    playablesActive = false;
                }
            }

            private void SetupLegacy(Animation anim, AnimationClip a, AnimationClip b)
            {
                if (anim == null) return;
                anim.playAutomatically = true;
                anim.cullingType = AnimationCullingType.AlwaysAnimate;

                if (a != null && anim.GetClip(a.name) == null) anim.AddClip(a, a.name);
                if (b != null && anim.GetClip(b.name) == null) anim.AddClip(b, b.name);

                // Determine what to play
                if (a != null && b != null)
                {
                    legacyAName = a.name;
                    legacyBName = b.name;
                    legacyAlternation = true;

                    bool startA = Random.value < 0.5f;
                    var first = startA ? legacyAName : legacyBName;
                    if (anim[first] != null && mgr.randomizeStartTime)
                        anim[first].time = Random.Range(0f, anim[first].length);
                    anim.Play(first);
                    ScheduleNextSwitch();
                }
                else if (a != null)
                {
                    legacyAlternation = false;
                    if (anim[a.name] != null && mgr.randomizeStartTime)
                        anim[a.name].time = Random.Range(0f, anim[a.name].length);
                    anim.Play(a.name);
                }
                else if (anim.clip != null)
                {
                    legacyAlternation = false;
                    if (mgr.randomizeStartTime && anim[anim.clip.name] != null)
                        anim[anim.clip.name].time = Random.Range(0f, anim[anim.clip.name].length);
                    anim.Play(anim.clip.name);
                }
            }

            private void OnDestroy()
            {
                if (playablesActive && graph.IsValid())
                    graph.Destroy();
            }

            private void Update()
            {
                if (mgr == null) return;

                // Retarget wander
                if (Time.time >= nextRetargetTime)
                    SetNextTarget();

                Vector3 pos = transform.position;

                // Desired flat direction to target
                Vector3 to = new Vector3(targetXZ.x, pos.y, targetXZ.z);
                Vector3 desiredDir = to - pos; desiredDir.y = 0f;
                if (desiredDir.sqrMagnitude > EPS) desiredDir.Normalize(); else desiredDir = transform.forward;

                // Separation steering (XZ)
                Vector3 sepDir = Vector3.zero;
                if (mgr.enableSeparation)
                {
                    float r = Mathf.Max(0.01f, mgr.separationRadius);
                    float r2 = r * r;

                    for (int i = 0; i < mgr._agents.Count; i++)
                    {
                        var other = mgr._agents[i];
                        if (other == null || other == this) continue;

                        Vector3 d = pos - other.transform.position;
                        d.y = 0f;
                        float d2 = d.sqrMagnitude;
                        if (d2 > EPS && d2 < r2)
                        {
                            float w = 1f - Mathf.Sqrt(d2) / r; // stronger when closer
                            sepDir += d.normalized * w;
                        }
                    }

                    if (sepDir.sqrMagnitude > EPS) sepDir.Normalize();
                }

                // Combine and steer
                Vector3 steerDir = (desiredDir + sepDir * mgr.separationWeight);
                if (steerDir.sqrMagnitude > EPS) steerDir.Normalize(); else steerDir = desiredDir;

                Quaternion desiredRot = Quaternion.LookRotation(steerDir, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desiredRot, mgr.turnRate * Time.deltaTime);

                // Maintain altitude
                float newY = Mathf.MoveTowards(pos.y, chosenAltitude, mgr.altitudeLerp * Time.deltaTime);

                // Move forward
                Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
                Vector3 step = fwd * speed * Time.deltaTime;
                Vector3 next = new Vector3(pos.x + step.x, newY, pos.z + step.z);

                // Hard push-off if still too close after move
                if (mgr.enableSeparation && mgr.hardSeparationDistance > 0f)
                {
                    float minD = mgr.hardSeparationDistance;
                    float minD2 = minD * minD;

                    for (int i = 0; i < mgr._agents.Count; i++)
                    {
                        var other = mgr._agents[i];
                        if (other == null || other == this) continue;

                        Vector3 oPos = other.transform.position;
                        Vector3 diff = next - oPos; diff.y = 0f;
                        float d2 = diff.sqrMagnitude;
                        if (d2 > EPS && d2 < minD2)
                        {
                            float d = Mathf.Sqrt(d2);
                            Vector3 away = diff / d;
                            float push = (minD - d) * 0.55f;
                            next += away * push;
                        }
                    }
                }

                // Bounds enforcement
                Bounds b = mgr.GetAreaBounds();
                if (!b.Contains(new Vector3(next.x, b.center.y, next.z)))
                {
                    Bounds expanded = b; expanded.Expand(mgr.softOutOfBoundsMargin * 2f);
                    if (!expanded.Contains(new Vector3(next.x, b.center.y, next.z)))
                    {
                        next = new Vector3(
                            Mathf.Clamp(next.x, b.min.x + 0.5f, b.max.x - 0.5f),
                            next.y,
                            Mathf.Clamp(next.z, b.min.z + 0.5f, b.max.z - 0.5f)
                        );
                    }
                    SetNextTarget();
                }

                transform.position = next;

                // Alternation updates
                if (mgr.useClipsWithoutController && playablesActive)
                {
                    if (mixer.IsValid())
                    {
                        // Crossfade weights
                        if (fading)
                        {
                            fadeT += Time.deltaTime / Mathf.Max(0.01f, mgr.crossFadeDuration);
                            float t = Mathf.Clamp01(fadeT);
                            int a = currentIndex;
                            int bIndex = 1 - currentIndex;
                            mixer.SetInputWeight(a, 1f - t);
                            mixer.SetInputWeight(bIndex, t);
                            if (t >= 1f)
                            {
                                currentIndex = bIndex;
                                fading = false;
                                ScheduleNextSwitch();
                            }
                        }
                        else if (Time.time >= nextSwitchTime && pB.IsValid())
                        {
                            // Start a crossfade to the other clip
                            fading = true;
                            fadeT = 0f;
                        }
                    }
                }
                else if (legacy != null && legacyAlternation)
                {
                    if (Time.time >= nextSwitchTime)
                    {
                        string nextName = legacy.IsPlaying(legacyAName) ? legacyBName : legacyAName;
                        legacy.CrossFade(nextName, Mathf.Max(0f, mgr.crossFadeDuration));
                        ScheduleNextSwitch();
                    }
                }

                // Safety cull vs camera
                if (mgr.maxCameraDistance > 0f && mgr._cam != null)
                {
                    if (Vector3.Distance(transform.position, mgr._cam.transform.position) > mgr.maxCameraDistance)
                        mgr.Despawn(this);
                }
            }

            private void ScheduleNextSwitch()
            {
                nextSwitchTime = Time.time + Random.Range(mgr.stateSwitchIntervalRange.x, mgr.stateSwitchIntervalRange.y);
            }

            private void SetNextTarget()
            {
                Bounds b = mgr.GetAreaBounds();
                float x = Random.Range(b.min.x + mgr.edgeBuffer, b.max.x - mgr.edgeBuffer);
                float z = Random.Range(b.min.z + mgr.edgeBuffer, b.max.z - mgr.edgeBuffer);
                targetXZ = new Vector3(x, 0f, z);

                if (Random.value < 0.45f)
                {
                    chosenAltitude = Mathf.Clamp(
                        chosenAltitude + Random.Range(-6f, 6f),
                        mgr.minAltitude, mgr.maxAltitude
                    );
                }

                nextRetargetTime = Time.time + Random.Range(mgr.retargetIntervalRange.x, mgr.retargetIntervalRange.y);
            }

            private void TryDamage(Collider other)
            {
                if (Time.time - lastHitTime < mgr.birdHitCooldown) return;

                var health = other.GetComponentInParent<DRONER.Gameplay.DroneHealth>();
                if (health != null)
                {
                    lastHitTime = Time.time;
                    health.TakeDamage(mgr.collisionDamage);
                }
            }

            private void OnTriggerEnter(Collider other) { TryDamage(other); }
            private void OnTriggerStay(Collider other) { TryDamage(other); }
        }
        // ---------------- end internal agent ----------------

        private void Start()
        {
            _cam = Camera.main;
            _nextSpawnCheck = Time.time + 0.25f;

            while (_agents.Count < Mathf.Min(targetBirdCount, maxBirdCount))
                SpawnOne();
        }

        private void Update()
        {
            if (Time.time >= _nextSpawnCheck)
            {
                _nextSpawnCheck = Time.time + spawnCheckInterval;
                int want = Mathf.Min(targetBirdCount, maxBirdCount);
                while (_agents.Count < want) SpawnOne();
            }

            // Clean up nulls (in case of external deletes)
            for (int i = _agents.Count - 1; i >= 0; i--)
                if (_agents[i] == null) _agents.RemoveAt(i);
        }

        private void SpawnOne()
        {
            var prefab = ChoosePrefab();
            if (prefab == null) return;

            Bounds b = GetAreaBounds();
            float x = Random.Range(b.min.x + edgeBuffer, b.max.x - edgeBuffer);
            float z = Random.Range(b.min.z + edgeBuffer, b.max.z - edgeBuffer);
            float y = Random.Range(minAltitude, maxAltitude);
            Vector3 pos = new Vector3(x, y, z);

            Vector3 fwd = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(fwd.normalized, Vector3.up);

            var go = Instantiate(prefab, pos, rot, transform);

            var agent = go.GetComponent<BirdAgent>();
            if (agent == null) agent = go.AddComponent<BirdAgent>();
            agent.Init(this);

            _agents.Add(agent);
        }

        private GameObject ChoosePrefab()
        {
            if (birdPrefabs != null && birdPrefabs.Count > 0)
            {
                if (alternateVariants)
                {
                    var p = birdPrefabs[_nextVariantIndex % birdPrefabs.Count];
                    _nextVariantIndex++;
                    return p;
                }
                return birdPrefabs[Random.Range(0, birdPrefabs.Count)];
            }
            return birdPrefab;
        }

        // ▼▼ CHANGED: make this private so it's not more accessible than BirdAgent ▼▼
        private void Despawn(BirdAgent agent)
        {
            if (agent == null) return;
            _agents.Remove(agent);
            if (agent.gameObject != null) Destroy(agent.gameObject);
        }
        // ▲▲ CHANGED ▲▲

        internal Bounds GetAreaBounds()
        {
            if (spawnArea != null)
            {
                Vector3 size = spawnArea.lossyScale;
                size.y = Mathf.Max(1f, size.y);
                return new Bounds(spawnArea.position, size);
            }
            return new Bounds(Vector3.zero, new Vector3(300f, 20f, 300f));
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!showDebugGizmos) return;
            Gizmos.color = areaGizmoColor;

            Bounds b = GetAreaBounds();
            Gizmos.DrawCube(b.center, new Vector3(b.size.x, 0.2f, b.size.z));

            Gizmos.color = new Color(0f, 1f, 0.5f, 0.15f);
            Vector3 minY = new Vector3(b.center.x, minAltitude, b.center.z);
            Vector3 maxY = new Vector3(b.center.x, maxAltitude, b.center.z);
            Gizmos.DrawCube(minY, new Vector3(b.size.x, 0.2f, b.size.z));
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.15f);
            Gizmos.DrawCube(maxY, new Vector3(b.size.x, 0.2f, b.size.z));
        }
#endif
    }
}
