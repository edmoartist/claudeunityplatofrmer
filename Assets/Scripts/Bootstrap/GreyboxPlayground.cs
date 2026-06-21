using UnityEngine;
using Platformer.World;

namespace Platformer.Bootstrap
{
    /// <summary>
    /// Procedurally builds a greybox playground from primitives that exercises
    /// every move in the kit: flat ground for running, ramps for slide/slope,
    /// stair-stepped platforms for the rhythm jump chain, a wide gap for the long
    /// jump, an overhang for the backflip, a corridor of facing walls for wall
    /// kicks, a grabbable ledge, a stompable enemy, a throwable crate and a
    /// ground-pound button.
    ///
    /// Building from code keeps the prototype version-control friendly (no binary
    /// scene/prefab assets) and trivially editable.
    /// </summary>
    public class GreyboxPlayground : MonoBehaviour
    {
        private static readonly Color GroundColor = new Color(0.45f, 0.5f, 0.55f);
        private static readonly Color AccentColor = new Color(0.30f, 0.55f, 0.75f);
        private static readonly Color WallColor = new Color(0.6f, 0.45f, 0.4f);
        private static readonly Color HazardColor = new Color(0.8f, 0.35f, 0.35f);
        private static readonly Color PropColor = new Color(0.8f, 0.7f, 0.3f);

        private Material _ground, _accent, _wall, _hazard, _prop;

        public void Build()
        {
            _ground = MaterialFactory.Create(GroundColor);
            _accent = MaterialFactory.Create(AccentColor);
            _wall = MaterialFactory.Create(WallColor);
            _hazard = MaterialFactory.Create(HazardColor);
            _prop = MaterialFactory.Create(PropColor);

            // --- Base arena ---------------------------------------------------
            Box("Ground", new Vector3(0, -0.5f, 0), new Vector3(60, 1, 60), _ground);

            // --- Run / skid lane (open flat space near spawn) -----------------
            // (the base ground covers this; no extra geometry needed)

            // --- Slopes for slide / slope behaviour ---------------------------
            Ramp("Ramp_Gentle", new Vector3(-14, 0, 8), 20f, new Vector3(6, 1, 10), _accent);
            Ramp("Ramp_Steep", new Vector3(-22, 0, 8), 48f, new Vector3(6, 1, 10), _hazard);

            // --- Rhythm jump-chain staircase ----------------------------------
            for (int i = 0; i < 4; i++)
                Box($"ChainStep_{i}", new Vector3(6 + i * 4f, 0.5f + i * 1.2f, -14), new Vector3(3, 1, 3), _accent);

            // --- Long-jump gap ------------------------------------------------
            Box("LongJump_Near", new Vector3(-4, 0.5f, -18), new Vector3(6, 1, 6), _ground);
            Box("LongJump_Far", new Vector3(-4, 0.5f, -30), new Vector3(6, 1, 6), _ground);
            // (gap of ~6 units between them at z = -24)

            // --- Backflip overhang (high ledge above a low pocket) ------------
            Box("Backflip_Floor", new Vector3(16, 0.5f, 12), new Vector3(6, 1, 6), _ground);
            Box("Backflip_Ledge", new Vector3(16, 4.5f, 16), new Vector3(6, 1, 4), _accent);

            // --- Wall-kick corridor (two close, tall, facing walls) -----------
            Box("WallKick_L", new Vector3(-1, 4, 24), new Vector3(1, 8, 6), _wall);
            Box("WallKick_R", new Vector3(3, 4, 24), new Vector3(1, 8, 6), _wall);
            Box("WallKick_Top", new Vector3(1, 8.5f, 24), new Vector3(5, 1, 3), _accent);

            // --- Ledge grab ---------------------------------------------------
            Box("LedgeGrab_Wall", new Vector3(24, 2.5f, -6), new Vector3(8, 5, 2), _wall);
            Box("LedgeGrab_Top", new Vector3(24, 5.25f, -8), new Vector3(8, 0.5f, 4), _accent);

            // --- Stompable enemy ----------------------------------------------
            CreateEnemy(new Vector3(-8, 0.6f, -6));

            // --- Throwable crate ----------------------------------------------
            CreateCrate(new Vector3(2, 0.6f, 4));

            // --- Ground-pound button ------------------------------------------
            CreateButton(new Vector3(-2, 0.15f, 14));

            // --- Boundary walls so the player can't run off ------------------
            Box("Bound_N", new Vector3(0, 2, 30), new Vector3(60, 4, 1), _wall);
            Box("Bound_S", new Vector3(0, 2, -30), new Vector3(60, 4, 1), _wall);
            Box("Bound_E", new Vector3(30, 2, 0), new Vector3(1, 4, 60), _wall);
            Box("Bound_W", new Vector3(-30, 2, 0), new Vector3(1, 4, 60), _wall);
        }

        // --- Primitive helpers ----------------------------------------------

        private GameObject Box(string name, Vector3 position, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private void Ramp(string name, Vector3 position, float angle, Vector3 size, Material mat)
        {
            var go = Box(name, position, size, mat);
            go.transform.rotation = Quaternion.Euler(-angle, 0f, 0f);
        }

        private void CreateEnemy(Vector3 position)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Enemy";
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(1.1f, 1.1f, 1.1f);
            go.GetComponent<Renderer>().sharedMaterial = _hazard;
            go.AddComponent<StompTarget>();
            go.AddComponent<SimpleEnemy>();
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
