using UnityEngine;
using Platformer.Player;
using Platformer.CameraRig;
using Platformer.World;

namespace Platformer.Bootstrap
{
    /// <summary>
    /// One-click entry point. Drop a single GameObject with this component into an
    /// empty scene (or use Tools > Platformer > Build Test Scene) and press Play:
    /// it assembles the greybox playground, the player (with motor, input, carry
    /// and full state machine), an orbit camera, a light and the debug HUD.
    ///
    /// Everything is built from primitives and code so the prototype is fully
    /// playtestable with no manual scene authoring and stays diff-friendly.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Optional overrides")]
        [Tooltip("Tuning data. If empty, a default config is created at runtime.")]
        public MovementConfig config;
        public Vector3 spawnPoint = new Vector3(0f, 1.5f, 0f);
        public bool buildPlayground = true;
        public bool spawnCamera = true;
        public bool showHud = true;

        private void Awake()
        {
            if (config == null)
                config = ScriptableObject.CreateInstance<MovementConfig>();

            // Make sure our sensing casts never hit the player's own collider.
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
                config.groundMask &= ~(1 << playerLayer);
            else
                Debug.LogWarning("[GameBootstrap] No 'Player' layer found; ground sensing may self-collide. " +
                                 "Add a 'Player' layer in Project Settings > Tags and Layers.");

            if (buildPlayground)
            {
                var pgGo = new GameObject("Playground");
                pgGo.AddComponent<GreyboxPlayground>().Build();
            }

            PlayerController player = BuildPlayer();

            if (spawnCamera)
                BuildCamera(player.transform);

            BuildLight();

            if (showHud)
                gameObject.AddComponent<MovementHUD>().player = player;
        }

        private PlayerController BuildPlayer()
        {
            // Build inactive so component fields can be set before Awake runs.
            var root = new GameObject("Player");
            root.SetActive(false);
            root.transform.position = spawnPoint;

            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) root.layer = playerLayer;

            var cc = root.AddComponent<CharacterController>();
            cc.height = 2f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 1f, 0f);
            cc.slopeLimit = 60f;
            cc.stepOffset = 0.4f;
            cc.skinWidth = 0.06f;
            cc.minMoveDistance = 0f;

            root.AddComponent<PlayerMotor>();
            root.AddComponent<PlayerInputHandler>();
            root.AddComponent<PlayerCarry>();

            // Visual rig: a body capsule + a nose cube to read facing/flips.
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            DestroyImmediate(body.GetComponent<Collider>()); // CharacterController is the only collider
            body.transform.SetParent(visual, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Create(new Color(0.95f, 0.85f, 0.2f));

            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Nose";
            DestroyImmediate(nose.GetComponent<Collider>());
            nose.transform.SetParent(visual, false);
            nose.transform.localPosition = new Vector3(0f, 1.2f, 0.45f);
            nose.transform.localScale = new Vector3(0.25f, 0.25f, 0.3f);
            nose.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Create(new Color(0.2f, 0.2f, 0.25f));

            var player = root.AddComponent<PlayerController>();
            player.Config = config;
            player.Visual = visual;

            root.SetActive(true); // triggers Awake with fields populated
            return player;
        }

        private void BuildCamera(Transform target)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            var orbit = cam.gameObject.GetComponent<OrbitCamera>();
            if (orbit == null) orbit = cam.gameObject.AddComponent<OrbitCamera>();
            orbit.target = target;

            // Make sure the player picks up this camera for camera-relative input.
            var pc = target.GetComponent<PlayerController>();
            if (pc != null) pc.CameraTransform = cam.transform;
        }

        private void BuildLight()
        {
            if (FindObjectOfType<Light>() != null) return;
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientLight = new Color(0.4f, 0.42f, 0.48f);
        }
    }
}
