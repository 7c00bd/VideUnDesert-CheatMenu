using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using VideUnDesert.Gameplay;
using VideUnDesert.Player;
using VideUnDesert.Progression;

namespace VideUnDesertCheatMenu
{
    public enum WtfWeaponKind
    {
        None = 0,
        MeteorBazooka = 1,
        OrbitalLaser = 2,
        BlackHoleGun = 3,
        TntLauncher = 4,
        TungTungBat = 5
    }

    public static class WeaponsMod
    {
        private class ActiveProjectile
        {
            public GameObject go;
            public WtfWeaponKind kind;
            public Vector3 velocity;
            public float age;
            public float life;
            public float tick;
        }

        public static WtfWeaponKind CurrentWeapon { get; private set; } = WtfWeaponKind.None;
        public static float PowerMultiplier = 1f;

        private static GameObject weaponModelGo;
        private static GameObject laserBeamGo;
        private static LineRenderer laserLine;
        private static float fireCooldown;
        private static float recoilKick;
        private static readonly List<ActiveProjectile> projectiles = new List<ActiveProjectile>();

        private static PlayerTool cachedPlayerTool;
        private static ToolViewModel cachedToolView;

        public static void Equip(WtfWeaponKind weapon)
        {
            CurrentWeapon = weapon;
            CleanupVisuals();

            cachedPlayerTool = UnityEngine.Object.FindAnyObjectByType<PlayerTool>();
            cachedToolView = UnityEngine.Object.FindAnyObjectByType<ToolViewModel>();

            if (weapon == WtfWeaponKind.None)
            {
                if (cachedPlayerTool != null) cachedPlayerTool.enabled = true;
                if (cachedToolView != null) cachedToolView.gameObject.SetActive(true);
                return;
            }

            if (cachedPlayerTool != null) cachedPlayerTool.enabled = false;
            if (cachedToolView != null) cachedToolView.gameObject.SetActive(false);

            BuildWeaponModel(weapon);
        }

        public static void CleanupAll()
        {
            Equip(WtfWeaponKind.None);
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                if (projectiles[i].go != null) UnityEngine.Object.Destroy(projectiles[i].go);
            }
            projectiles.Clear();
        }

        private static void CleanupVisuals()
        {
            if (weaponModelGo != null) { UnityEngine.Object.Destroy(weaponModelGo); weaponModelGo = null; }
            if (laserBeamGo != null) { UnityEngine.Object.Destroy(laserBeamGo); laserBeamGo = null; laserLine = null; }
        }

        public static void Tick(float dt, bool menuBlocking)
        {
            UpdateProjectiles(dt);

            if (CurrentWeapon == WtfWeaponKind.None) return;

            var cam = Camera.main;
            if (cam == null) return;

            if (weaponModelGo == null) BuildWeaponModel(CurrentWeapon);
            if (weaponModelGo != null)
            {
                recoilKick = Mathf.Lerp(recoilKick, 0f, dt * 12f);
                weaponModelGo.transform.position = cam.transform.position
                    + cam.transform.right * 0.42f
                    - cam.transform.up * 0.30f
                    + cam.transform.forward * (0.62f - recoilKick * 0.18f);
                weaponModelGo.transform.rotation = cam.transform.rotation * Quaternion.Euler(-recoilKick * 22f, 0f, 0f);
            }

            if (fireCooldown > 0f) fireCooldown -= dt;

            bool held = !menuBlocking && Mouse.current != null && Mouse.current.leftButton.isPressed;
            bool pressed = !menuBlocking && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

            if (CurrentWeapon == WtfWeaponKind.OrbitalLaser)
            {
                UpdateOrbitalLaser(cam, held, dt);
            }
            else if ((pressed || held) && fireCooldown <= 0f)
            {
                FireWeapon(cam);
            }
        }

        private static void UpdateOrbitalLaser(Camera cam, bool firing, float dt)
        {
            if (!firing || SandField.Instance == null || !SandField.Instance.Ready)
            {
                if (laserBeamGo != null) laserBeamGo.SetActive(false);
                return;
            }

            if (laserLine == null)
            {
                laserBeamGo = new GameObject("CheatMenu_LaserBeam");
                laserLine = laserBeamGo.AddComponent<LineRenderer>();
                laserLine.positionCount = 2;
                laserLine.startWidth = 0.16f;
                laserLine.endWidth = 0.38f;
                laserLine.sharedMaterial = ModelChanger.GetColorMaterial(new Color(0.15f, 0.92f, 1f));
            }

            laserBeamGo.SetActive(true);
            Vector3 muzzle = weaponModelGo != null
                ? weaponModelGo.transform.position + weaponModelGo.transform.forward * 0.55f
                : cam.transform.position + cam.transform.forward * 0.6f;

            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            Vector3 end = cam.transform.position + cam.transform.forward * 120f;
            if (SandField.Instance.Raycast(ray, 250f, out Vector3 hit))
            {
                end = hit;
                float r = 4.2f * PowerMultiplier;
                float vol = 650f * PowerMultiplier * dt * 10f;
                SandField.Instance.Remove(hit, r, vol);
                recoilKick = 0.25f;
            }

            laserLine.SetPosition(0, muzzle);
            laserLine.SetPosition(1, end);
        }

        private static void FireWeapon(Camera cam)
        {
            recoilKick = 1f;
            Vector3 muzzle = weaponModelGo != null
                ? weaponModelGo.transform.position + weaponModelGo.transform.forward * 0.55f
                : cam.transform.position + cam.transform.forward * 0.8f;

            switch (CurrentWeapon)
            {
                case WtfWeaponKind.MeteorBazooka:
                    fireCooldown = 0.28f;
                    SpawnProjectile(WtfWeaponKind.MeteorBazooka, muzzle, cam.transform.forward * 55f, 3.5f,
                        PrimitiveType.Sphere, new Vector3(0.55f, 0.55f, 0.55f), new Color(1f, 0.42f, 0.08f));
                    break;

                case WtfWeaponKind.BlackHoleGun:
                    fireCooldown = 0.55f;
                    SpawnProjectile(WtfWeaponKind.BlackHoleGun, muzzle, cam.transform.forward * 16f, 4.2f,
                        PrimitiveType.Sphere, new Vector3(1.1f, 1.1f, 1.1f), new Color(0.28f, 0.05f, 0.45f));
                    break;

                case WtfWeaponKind.TntLauncher:
                    fireCooldown = 0.22f;
                    SpawnProjectile(WtfWeaponKind.TntLauncher, muzzle, cam.transform.forward * 30f + Vector3.up * 6f, 2.5f,
                        PrimitiveType.Cube, new Vector3(0.65f, 0.65f, 0.65f), new Color(0.88f, 0.14f, 0.14f));
                    break;

                case WtfWeaponKind.TungTungBat:
                    fireCooldown = 0.20f;
                    if (SandField.Instance != null && SandField.Instance.Ready)
                    {
                        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
                        Vector3 hit = cam.transform.position + cam.transform.forward * 6f;
                        SandField.Instance.Raycast(ray, 16f, out hit);
                        SandField.Instance.Remove(hit, 7f * PowerMultiplier, 1400f * PowerMultiplier);
                        // Onde de choc devant
                        SandField.Instance.Remove(hit + cam.transform.forward * 5f, 5f * PowerMultiplier, 900f * PowerMultiplier);
                    }
                    break;
            }
        }

        private static void SpawnProjectile(
            WtfWeaponKind kind,
            Vector3 pos,
            Vector3 vel,
            float life,
            PrimitiveType shape,
            Vector3 scale,
            Color color)
        {
            var go = GameObject.CreatePrimitive(shape);
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            go.transform.position = pos;
            go.transform.localScale = scale;
            ModelChanger.ApplyColorToPrimitive(go, color);

            projectiles.Add(new ActiveProjectile
            {
                go = go,
                kind = kind,
                velocity = vel,
                life = life
            });
        }

        private static void UpdateProjectiles(float dt)
        {
            var field = SandField.Instance;
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var p = projectiles[i];
                p.age += dt;
                if (p.go == null || p.age >= p.life)
                {
                    if (p.go != null)
                    {
                        ExplodeProjectile(p);
                        UnityEngine.Object.Destroy(p.go);
                    }
                    projectiles.RemoveAt(i);
                    continue;
                }

                if (p.kind == WtfWeaponKind.TntLauncher)
                {
                    p.velocity += Vector3.down * 18f * dt;
                    p.go.transform.Rotate(240f * dt, 180f * dt, 0f);
                }
                else if (p.kind == WtfWeaponKind.BlackHoleGun)
                {
                    p.go.transform.Rotate(0f, 360f * dt, 180f * dt);
                    p.tick += dt;
                    if (p.tick >= 0.08f && field != null && field.Ready)
                    {
                        p.tick = 0f;
                        field.Remove(p.go.transform.position, 9.5f * PowerMultiplier, 420f * PowerMultiplier);
                    }
                }

                p.go.transform.position += p.velocity * dt;

                if (field != null && field.Ready && p.kind != WtfWeaponKind.BlackHoleGun)
                {
                    float groundY = field.SampleHeight(p.go.transform.position);
                    if (p.go.transform.position.y <= groundY + 0.25f)
                    {
                        ExplodeProjectile(p);
                        UnityEngine.Object.Destroy(p.go);
                        projectiles.RemoveAt(i);
                    }
                }
            }
        }

        private static void ExplodeProjectile(ActiveProjectile p)
        {
            if (SandField.Instance == null || !SandField.Instance.Ready || p.go == null) return;
            Vector3 pos = p.go.transform.position;

            switch (p.kind)
            {
                case WtfWeaponKind.MeteorBazooka:
                    SandField.Instance.Remove(pos, 11f * PowerMultiplier, 3200f * PowerMultiplier);
                    Happenings.Instance?.StartMeteor(pos);
                    break;
                case WtfWeaponKind.TntLauncher:
                    SandField.Instance.Remove(pos, 8.5f * PowerMultiplier, 2200f * PowerMultiplier);
                    break;
                case WtfWeaponKind.BlackHoleGun:
                    SandField.Instance.Remove(pos, 15f * PowerMultiplier, 5000f * PowerMultiplier);
                    break;
            }
        }

        private static void BuildWeaponModel(WtfWeaponKind kind)
        {
            weaponModelGo = new GameObject($"CheatMenu_Weapon_{kind}");
            Transform root = weaponModelGo.transform;

            switch (kind)
            {
                case WtfWeaponKind.MeteorBazooka:
                    Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0f, 0.15f), new Vector3(0.18f, 0.55f, 0.18f), new Color(0.24f, 0.28f, 0.20f), new Vector3(90f, 0f, 0f));
                    Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0f, 0.65f), new Vector3(0.22f, 0.10f, 0.22f), new Color(0.95f, 0.40f, 0.10f), new Vector3(90f, 0f, 0f));
                    break;
                case WtfWeaponKind.OrbitalLaser:
                    Part(PrimitiveType.Cube, root, new Vector3(0f, 0f, 0.12f), new Vector3(0.14f, 0.18f, 0.72f), new Color(0.14f, 0.16f, 0.22f));
                    Part(PrimitiveType.Cube, root, new Vector3(0f, 0.06f, 0.22f), new Vector3(0.08f, 0.08f, 0.55f), new Color(0.15f, 0.90f, 1f));
                    break;
                case WtfWeaponKind.BlackHoleGun:
                    Part(PrimitiveType.Cube, root, new Vector3(0f, 0f, 0.12f), new Vector3(0.16f, 0.18f, 0.56f), new Color(0.18f, 0.12f, 0.24f));
                    Part(PrimitiveType.Sphere, root, new Vector3(0f, 0.04f, 0.42f), new Vector3(0.20f, 0.20f, 0.20f), new Color(0.45f, 0.10f, 0.85f));
                    break;
                case WtfWeaponKind.TntLauncher:
                    Part(PrimitiveType.Cube, root, new Vector3(0f, 0f, 0.12f), new Vector3(0.20f, 0.20f, 0.58f), new Color(0.75f, 0.15f, 0.15f));
                    Part(PrimitiveType.Cube, root, new Vector3(0f, 0.02f, 0.44f), new Vector3(0.16f, 0.16f, 0.16f), Color.white);
                    break;
                case WtfWeaponKind.TungTungBat:
                    Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.15f, 0.25f), new Vector3(0.10f, 0.52f, 0.10f), new Color(0.76f, 0.54f, 0.30f), new Vector3(24f, 0f, 0f));
                    break;
            }
        }

        private static void Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color color, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (euler.HasValue) go.transform.localEulerAngles = euler.Value;
            ModelChanger.ApplyColorToPrimitive(go, color);
        }
    }
}
