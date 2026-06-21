using UnityEngine;
using Platformer.Player;
using Platformer.CameraRig;
using Platformer.World;
using Platformer.Core;
using Platformer.Combat;
using Platformer.Audio;
using Platformer.UI;

namespace Platformer.Bootstrap
{
    /// <summary>
    /// One-click entry point. Drop a single GameObject with this component into an
    /// empty scene (or use Tools ▸ Platformer ▸ Build Test Scene) and press Play.
    /// It assembles the full vertical slice: managers (game/audio/UI), the player
    /// (motor + input + carry + health + state machine), an orbit camera, lighting,
    /// and the greybox playground with checkpoints, collectibles, hazards and an
    /// enemy.
    ///
    /// Everything is built from primitives and code so the prototype is fully
    /// playtestable with no manual scene authoring and stays diff-friendly.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Optional overrides")]
        public MovementConfig config;
        public Vector3 spawnPoint = new Vector3(0f, 1.5f, 0f);
        public bool buildPlayground = true;
        public bool showDebugHud = false;

        private void Awake()
        {
            if (config == null)
                config = ScriptableObject.CreateInstance<MovementConfig>();

            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
                config.groundMask &= ~(1 << playerLayer);
            else
                Debug.LogWarning("[GameBootstrap] No 'Player' layer found; ground sensing may self-collide. " +
                                 "Add a 'Player' layer in Project Settings > Tags and Layers.");

            // --- Managers ---------------------------------------------------
            new GameObject("AudioManager").AddComponent<AudioManager>();
            var gm = new GameObject("GameManager").AddComponent<GameManager>();

            // --- World ------------------------------------------------------
            if (buildPlayground)
                new GameObject("Playground").AddComponent<GreyboxPlayground>().Build();

            PlayerController player = BuildPlayer(playerLayer);
            OrbitCamera cam = BuildCamera(player.transform);
            BuildLight();

            // --- Wire up + UI ----------------------------------------------
            gm.Configure(player, cam, spawnPoint);
            new GameObject("UIManager").AddComponent<UIManager>();

            if (showDebugHud)
                gameObject.AddComponent<MovementHUD>().player = player;
        }

        private PlayerController BuildPlayer(int playerLayer)
        {
            // Build inactive so component fields can be set before Awake runs.
            var root = new GameObject("Player");
            root.SetActive(false);
            root.transform.position = spawnPoint;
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

            var health = root.AddComponent<Health>();
            health.maxHealth = 3;
            health.invulnerabilityTime = 1f;

            // Visual rig: body capsule + nose cube to read facing / flips.
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            DestroyImmediate(body.GetComponent<Collider>());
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

            root.SetActive(true);
            return player;
        }

        private OrbitCamera BuildCamera(Transform target)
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

            var pc = target.GetComponent<PlayerController>();
            if (pc != null) pc.CameraTransform = cam.transform;
            return orbit;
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
