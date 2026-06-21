using UnityEngine;
using Platformer.Player;
using Platformer.CameraRig;
using Platformer.World;
using Platformer.Core;
using Platformer.Combat;
using Platformer.Audio;
using Platformer.UI;
using Platformer.Rendering;

namespace Platformer.Bootstrap
{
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

            new GameObject("AudioManager").AddComponent<AudioManager>();
            var gm = new GameObject("GameManager").AddComponent<GameManager>();

            if (buildPlayground)
                new GameObject("Playground").AddComponent<GreyboxPlayground>().Build();

            PlayerController player = BuildPlayer(playerLayer);
            OrbitCamera cam = BuildCamera(player.transform);
            BuildLighting();

            gm.Configure(player, cam, spawnPoint);
            new GameObject("UIManager").AddComponent<UIManager>();

            if (showDebugHud)
                gameObject.AddComponent<MovementHUD>().player = player;
        }

        private PlayerController BuildPlayer(int playerLayer)
        {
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

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            // Body — warm yellow with moderate smoothness
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(visual, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.GetComponent<Renderer>().sharedMaterial =
                MaterialFactory.Create(new Color(0.95f, 0.85f, 0.2f), 0.65f);

            // Nose — dark accent
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Nose";
            DestroyImmediate(nose.GetComponent<Collider>());
            nose.transform.SetParent(visual, false);
            nose.transform.localPosition = new Vector3(0f, 1.2f, 0.45f);
            nose.transform.localScale = new Vector3(0.25f, 0.25f, 0.3f);
            nose.GetComponent<Renderer>().sharedMaterial =
                MaterialFactory.Create(new Color(0.2f, 0.2f, 0.25f), 0.4f);

            // Eyes — emissive white dots
            AddEye(visual, new Vector3(-0.12f, 1.35f, 0.32f));
            AddEye(visual, new Vector3(0.12f, 1.35f, 0.32f));

            var player = root.AddComponent<PlayerController>();
            player.Config = config;
            player.Visual = visual;

            root.SetActive(true);
            return player;
        }

        private void AddEye(Transform parent, Vector3 localPos)
        {
            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "Eye";
            DestroyImmediate(eye.GetComponent<Collider>());
            eye.transform.SetParent(parent, false);
            eye.transform.localPosition = localPos;
            eye.transform.localScale = Vector3.one * 0.1f;
            eye.GetComponent<Renderer>().sharedMaterial =
                MaterialFactory.CreateEmissive(Color.white, Color.white, 2f, 0.9f);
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

            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.18f, 0.22f, 0.32f);
            cam.allowHDR = true;

            PostProcessSetup.ConfigureCamera(cam);

            var orbit = cam.gameObject.GetComponent<OrbitCamera>();
            if (orbit == null) orbit = cam.gameObject.AddComponent<OrbitCamera>();
            orbit.target = target;

            var pc = target.GetComponent<PlayerController>();
            if (pc != null) pc.CameraTransform = cam.transform;
            return orbit;
        }

        private void BuildLighting()
        {
            if (FindObjectOfType<Light>() != null) return;

            // Key light — warm directional
            var keyGo = new GameObject("Key Light");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.96f, 0.88f);
            key.intensity = 1.3f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.7f;
            key.shadowBias = 0.02f;
            key.shadowNormalBias = 0.4f;
            keyGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Fill light — cool, no shadows
            var fillGo = new GameObject("Fill Light");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.6f, 0.7f, 0.9f);
            fill.intensity = 0.3f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(30f, 150f, 0f);

            // Ambient
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.48f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.22f, 0.20f);

            // Fog
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.65f, 0.72f, 0.82f);
            RenderSettings.fogDensity = 0.012f;

            // Skybox — procedural gradient
            var skyMat = new Material(Shader.Find("Skybox/Procedural"));
            if (skyMat.shader != null && skyMat.shader.name != "Hidden/InternalErrorShader")
            {
                skyMat.SetColor("_SkyTint", new Color(0.45f, 0.55f, 0.75f));
                skyMat.SetColor("_GroundColor", new Color(0.35f, 0.38f, 0.42f));
                skyMat.SetFloat("_Exposure", 1.2f);
                skyMat.SetFloat("_SunSize", 0.04f);
                skyMat.SetFloat("_AtmosphereThickness", 1.1f);
                RenderSettings.skybox = skyMat;
            }

            PostProcessSetup.CreateGlobalVolume();
        }
    }
}
