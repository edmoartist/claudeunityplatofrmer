using UnityEngine;
using Platformer.World;
using Platformer.Combat;
using Platformer.Gameplay;
using Platformer.Enemies;

namespace Platformer.Bootstrap
{
    public class GreyboxPlayground : MonoBehaviour
    {
        private Material _ground, _accent, _wall, _hazard, _prop, _collectible, _checkpoint;

        public void Build()
        {
            _ground = MaterialFactory.Create(new Color(0.45f, 0.5f, 0.55f), 0.3f);
            _accent = MaterialFactory.Create(new Color(0.30f, 0.55f, 0.75f), 0.6f);
            _wall = MaterialFactory.Create(new Color(0.6f, 0.45f, 0.4f), 0.25f);
            _hazard = MaterialFactory.Create(new Color(0.85f, 0.3f, 0.3f), 0.5f);
            _prop = MaterialFactory.Create(new Color(0.8f, 0.7f, 0.3f), 0.35f);
            _collectible = MaterialFactory.CreateEmissive(
                new Color(1f, 0.85f, 0.25f), new Color(1f, 0.9f, 0.4f), 1.5f, 0.8f);
            _checkpoint = MaterialFactory.Create(new Color(0.5f, 0.5f, 0.55f), 0.4f);

            // --- Base arena ---------------------------------------------------
            Box("Ground", new Vector3(0, -0.5f, 0), new Vector3(60, 1, 60), _ground);

            // --- Slopes for slide / slope behaviour ---------------------------
            Ramp("Ramp_Gentle", new Vector3(-14, 0, 8), 20f, new Vector3(6, 1, 10), _accent);
            Ramp("Ramp_Steep", new Vector3(-22, 0, 8), 48f, new Vector3(6, 1, 10), _hazard);

            // --- Rhythm jump-chain staircase ----------------------------------
            for (int i = 0; i < 4; i++)
            {
                Box($"ChainStep_{i}", new Vector3(6 + i * 4f, 0.5f + i * 1.2f, -14), new Vector3(3, 1, 3), _accent);
                Collectible(new Vector3(6 + i * 4f, 2f + i * 1.2f, -14));
            }

            // --- Long-jump gap ------------------------------------------------
            Box("LongJump_Near", new Vector3(-4, 0.5f, -18), new Vector3(6, 1, 6), _ground);
            Box("LongJump_Far", new Vector3(-4, 0.5f, -30), new Vector3(6, 1, 6), _ground);
            Collectible(new Vector3(-4, 2f, -24));
            Checkpoint(new Vector3(-4, 1f, -30), "cp_longjump");

            // --- Backflip overhang --------------------------------------------
            Box("Backflip_Floor", new Vector3(16, 0.5f, 12), new Vector3(6, 1, 6), _ground);
            Box("Backflip_Ledge", new Vector3(16, 4.5f, 16), new Vector3(6, 1, 4), _accent);
            Collectible(new Vector3(16, 5.6f, 16));

            // --- Wall-kick corridor -------------------------------------------
            Box("WallKick_L", new Vector3(-1, 4, 24), new Vector3(1, 8, 6), _wall);
            Box("WallKick_R", new Vector3(3, 4, 24), new Vector3(1, 8, 6), _wall);
            Box("WallKick_Top", new Vector3(1, 8.5f, 24), new Vector3(5, 1, 3), _accent);
            Collectible(new Vector3(1, 9.6f, 24));
            Checkpoint(new Vector3(1, 9.25f, 24), "cp_wallkick");

            // --- Ledge grab ---------------------------------------------------
            Box("LedgeGrab_Wall", new Vector3(24, 2.5f, -6), new Vector3(8, 5, 2), _wall);
            Box("LedgeGrab_Top", new Vector3(24, 5.25f, -8), new Vector3(8, 0.5f, 4), _accent);
            Collectible(new Vector3(24, 6.3f, -8));

            // --- Hazard pad ---------------------------------------------------
            Hazard(new Vector3(10, 0.1f, 4), new Vector3(4, 0.2f, 4));

            // --- Enemy --------------------------------------------------------
            CreateEnemy(new Vector3(-8, 0.7f, -6));

            // --- Throwable crate ----------------------------------------------
            CreateCrate(new Vector3(2, 0.6f, 4));

            // --- Ground-pound button ------------------------------------------
            CreateButton(new Vector3(-2, 0.15f, 14));

            // --- Boundary walls -----------------------------------------------
            Box("Bound_N", new Vector3(0, 2, 30), new Vector3(60, 4, 1), _wall);
            Box("Bound_S", new Vector3(0, 2, -30), new Vector3(60, 4, 1), _wall);
            Box("Bound_E", new Vector3(30, 2, 0), new Vector3(1, 4, 60), _wall);
            Box("Bound_W", new Vector3(-30, 2, 0), new Vector3(1, 4, 60), _wall);

            // --- Decorative pillars -------------------------------------------
            var pillarMat = MaterialFactory.Create(new Color(0.55f, 0.5f, 0.48f), 0.35f);
            Pillar(new Vector3(14, 0, 0), 4f, pillarMat);
            Pillar(new Vector3(-12, 0, -12), 3f, pillarMat);
            Pillar(new Vector3(20, 0, 18), 5f, pillarMat);

            // --- Point lights for atmosphere ----------------------------------
            AddPointLight(new Vector3(1, 6f, 24), new Color(0.4f, 0.6f, 1f), 8f, 1.5f);
            AddPointLight(new Vector3(-4, 2.5f, -30), new Color(0.3f, 1f, 0.5f), 6f, 1f);
            AddPointLight(new Vector3(10, 1f, 4), new Color(1f, 0.3f, 0.2f), 5f, 0.8f);

            // --- Kill zone (catch falls) --------------------------------------
            CreateKillZone(new Vector3(0, -12, 0), new Vector3(400, 2, 400));
        }

        private GameObject Box(string name, Vector3 position, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        private void Ramp(string name, Vector3 position, float angle, Vector3 size, Material mat)
        {
            var go = Box(name, position, size, mat);
            go.transform.rotation = Quaternion.Euler(-angle, 0f, 0f);
        }

        private void Pillar(Vector3 basePos, float height, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Pillar";
            go.transform.SetParent(transform, false);
            go.transform.position = basePos + Vector3.up * height * 0.5f;
            go.transform.localScale = new Vector3(0.8f, height * 0.5f, 0.8f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
        }

        private void AddPointLight(Vector3 position, Color color, float range, float intensity)
        {
            var go = new GameObject("PointLight");
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        private void Collectible(Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Collectible";
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.6f;
            go.GetComponent<Renderer>().sharedMaterial = _collectible;
            go.GetComponent<Collider>().isTrigger = true;
            go.AddComponent<Platformer.Gameplay.Collectible>();
        }

        private void Checkpoint(Vector3 position, string id)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Checkpoint";
            go.transform.SetParent(transform, false);
            go.transform.position = position + Vector3.up * 1f;
            go.transform.localScale = new Vector3(1f, 2f, 1f);
            go.GetComponent<Renderer>().sharedMaterial = _checkpoint;
            var col = go.GetComponent<Collider>();
            col.isTrigger = true;
            var cp = go.AddComponent<Platformer.Gameplay.Checkpoint>();
            cp.id = id;
            cp.spawnOffset = Vector3.down * 1f;
        }

        private void Hazard(Vector3 position, Vector3 size)
        {
            var go = Box("Hazard", position, size, _hazard);
            go.isStatic = false;
            var col = go.GetComponent<Collider>();
            col.isTrigger = true;
            go.AddComponent<Platformer.Combat.Hazard>();
        }

        private void CreateKillZone(Vector3 position, Vector3 size)
        {
            var go = new GameObject("KillZone");
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
            col.isTrigger = true;
            go.AddComponent<KillZone>();
        }

        private void CreateEnemy(Vector3 position)
        {
            var go = new GameObject("Enemy");
            go.transform.SetParent(transform, false);
            go.transform.position = position;

            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.2f;
            cc.radius = 0.5f;
            cc.center = new Vector3(0f, 0.6f, 0f);
            cc.slopeLimit = 60f;
            cc.stepOffset = 0.3f;

            var health = go.AddComponent<Health>();
            health.maxHealth = 1;
            health.invulnerabilityTime = 0f;

            go.AddComponent<StompTarget>();
            go.AddComponent<Enemy>();

            var enemyMat = MaterialFactory.Create(new Color(0.75f, 0.2f, 0.2f), 0.45f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            body.transform.localScale = new Vector3(1f, 1.2f, 1f);
            body.GetComponent<Renderer>().sharedMaterial = enemyMat;

            // Enemy eyes
            var eyeL = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeL.name = "Eye";
            DestroyImmediate(eyeL.GetComponent<Collider>());
            eyeL.transform.SetParent(go.transform, false);
            eyeL.transform.localPosition = new Vector3(-0.2f, 1.0f, 0.45f);
            eyeL.transform.localScale = Vector3.one * 0.15f;
            eyeL.GetComponent<Renderer>().sharedMaterial =
                MaterialFactory.CreateEmissive(Color.white, new Color(1f, 0.4f, 0.3f), 2f, 0.9f);

            var eyeR = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eyeR.name = "Eye";
            DestroyImmediate(eyeR.GetComponent<Collider>());
            eyeR.transform.SetParent(go.transform, false);
            eyeR.transform.localPosition = new Vector3(0.2f, 1.0f, 0.45f);
            eyeR.transform.localScale = Vector3.one * 0.15f;
            eyeR.GetComponent<Renderer>().sharedMaterial =
                MaterialFactory.CreateEmissive(Color.white, new Color(1f, 0.4f, 0.3f), 2f, 0.9f);
        }

        private void CreateCrate(Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Crate";
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.9f;
            go.GetComponent<Renderer>().sharedMaterial = _prop;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1f;
            go.AddComponent<Grabbable>();
        }

        private void CreateButton(Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "PoundButton";
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(2f, 0.15f, 2f);
            go.GetComponent<Renderer>().sharedMaterial = _accent;
            go.AddComponent<PoundButton>();
        }
    }
}
