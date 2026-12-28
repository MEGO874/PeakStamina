using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace PeakStamina
{
    internal sealed class PlayerOutlines : IDisposable
    {
        private const int MaxPlayers = 16;
        private const float Diagonal = 0.707107f;
        private static readonly Vector2[] Offsets =
        {
            Vector2.right, Vector2.left, Vector2.up, Vector2.down,
            new Vector2(Diagonal, Diagonal), new Vector2(Diagonal, -Diagonal),
            new Vector2(-Diagonal, Diagonal), new Vector2(-Diagonal, -Diagonal)
        };

        private readonly List<Mesh> poses = new List<Mesh>();
        private int usedPoses;
        private CommandBuffer commands;
        private RenderTexture mask;
        private Material living, downed, erase;
        private bool unavailable;
        private float lastDraw;

        public void Draw(Camera camera, List<Character> players, int thickness)
        {
            if (unavailable) return;
            if (!camera || players.Count == 0 || thickness <= 0)
            {
                if (commands != null && (!camera || Time.unscaledTime - lastDraw > 3f)) Dispose();
                return;
            }

            lastDraw = Time.unscaledTime;
            try
            {
                if (commands == null) Initialize();
                PrepareMask();
                Render(camera, players, thickness);
            }
            catch (Exception error)
            {
                unavailable = true;
                Dispose();
                Debug.LogWarning("Peak Stamina outlines disabled: " + error.Message);
            }
        }

        private void Initialize()
        {
            var shader = Shader.Find("Hidden/Internal-Colored");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Outline shader unavailable.");
            living = MaterialFor(shader, new Color32(104, 248, 198, 255), BlendMode.One);
            downed = MaterialFor(shader, new Color32(255, 188, 84, 255), BlendMode.One);
            erase = MaterialFor(shader, Color.clear, BlendMode.Zero);
            commands = new CommandBuffer { name = "Peak Stamina player contours" };
        }

        private static Material MaterialFor(Shader shader, Color color, BlendMode blend)
        {
            var material = new Material(shader) { color = color, hideFlags = HideFlags.HideAndDontSave };
            material.SetInt("_SrcBlend", (int)blend);
            material.SetInt("_DstBlend", (int)BlendMode.Zero);
            material.SetInt("_ZWrite", 0);
            material.SetInt("_Cull", (int)CullMode.Off);
            material.SetInt("_ZTest", (int)CompareFunction.Always);
            return material;
        }

        private void PrepareMask()
        {
            float scale = Mathf.Min(1f, Mathf.Min(2560f / Screen.width, 1440f / Screen.height));
            int width = Mathf.Max(1, Mathf.RoundToInt(Screen.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(Screen.height * scale));
            if (!mask || mask.width != width || mask.height != height)
            {
                ReleaseMask();
                mask = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
                {
                    hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear
                };
            }
            if (!mask.IsCreated() && !mask.Create()) throw new InvalidOperationException("Cannot allocate outline texture.");
        }

        private void Render(Camera camera, List<Character> players, int thickness)
        {
            usedPoses = 0;
            commands.Clear();
            commands.SetRenderTarget(mask);
            commands.ClearRenderTarget(false, true, Color.clear);
            float radius = Mathf.Max(1f, Mathf.Clamp(thickness, 1, 5) * mask.height / 1080f);
            var view = camera.worldToCameraMatrix;
            var projection = camera.projectionMatrix;
            for (int i = 0; i < players.Count && i < MaxPlayers; i++)
            {
                var player = players[i];
                if (!player || player.refs == null || player.data == null || player.data.dead) continue;
                var model = player.refs.hideTheBody;
                var body = model && model.body ? model.body : player.refs.mainRenderer;
                var head = model ? model.headRend : null;
                var torso = Prepare(body);
                var face = Prepare(head != body ? head : null);
                if (!torso.Mesh && !face.Mesh) continue;

                var color = player.data.passedOut || player.data.fullyPassedOut ? downed : living;
                foreach (var offset in Offsets)
                {
                    var shift = new Vector3(offset.x * 2 * radius / mask.width, offset.y * 2 * radius / mask.height, 0);
                    commands.SetViewProjectionMatrices(view, Matrix4x4.Translate(shift) * projection);
                    torso.Draw(commands, color);
                    face.Draw(commands, color);
                }
                commands.SetViewProjectionMatrices(view, projection);
                torso.Draw(commands, erase);
                face.Draw(commands, erase);
            }

            var previous = RenderTexture.active;
            var tint = GUI.color;
            try
            {
                Graphics.ExecuteCommandBuffer(commands);
                RenderTexture.active = previous;
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), mask, ScaleMode.StretchToFill, true);
            }
            finally
            {
                RenderTexture.active = previous;
                GUI.color = tint;
            }
        }

        private Part Prepare(Renderer renderer)
        {
            if (!renderer || !renderer.gameObject.activeInHierarchy) return default(Part);
            var skin = renderer as SkinnedMeshRenderer;
            Mesh mesh;
            if (skin)
            {
                if (!skin.sharedMesh) return default(Part);
                // Commands run after all players are recorded, so each pose needs its own mesh until execution.
                if (usedPoses == poses.Count)
                {
                    var pose = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                    pose.MarkDynamic();
                    poses.Add(pose);
                }
                mesh = poses[usedPoses++];
                skin.BakeMesh(mesh, false);
            }
            else
            {
                var filter = renderer.GetComponent<MeshFilter>();
                mesh = filter ? filter.sharedMesh : null;
            }
            if (!mesh || mesh.vertexCount == 0) return default(Part);
            return new Part { Mesh = mesh, Transform = renderer.localToWorldMatrix, Count = Math.Min(8, mesh.subMeshCount) };
        }

        private struct Part
        {
            public Mesh Mesh;
            public Matrix4x4 Transform;
            public int Count;

            public void Draw(CommandBuffer commands, Material material)
            {
                for (int index = 0; index < Count; index++)
                    commands.DrawMesh(Mesh, Transform, material, index, 0);
            }
        }

        private void ReleaseMask()
        {
            if (!mask) return;
            mask.Release();
            Object.Destroy(mask);
            mask = null;
        }

        public void Dispose()
        {
            if (commands != null) commands.Release();
            commands = null;
            ReleaseMask();
            foreach (var mesh in poses) if (mesh) Object.Destroy(mesh);
            poses.Clear();
            if (living) Object.Destroy(living);
            if (downed) Object.Destroy(downed);
            if (erase) Object.Destroy(erase);
            living = downed = erase = null;
        }
    }
}
