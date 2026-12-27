using System;
using UnityEngine;

namespace GreyboxWorkbench
{
    public enum GreyboxKind
    {
        Floor,
        Wall,
        Platform,
        Block,
        PlayerStart,
        Goal,
        PuzzleArea,
        Checkpoint,
        CameraArea
    }

    public enum GreyboxPhase
    {
        Intro2D,
        Core3D,
        Outro2D,
        Shared
    }

    public enum GreyboxViewMode
    {
        Perspective3D,
        Orthographic2D
    }

    [DisallowMultipleComponent]
    public sealed class GreyboxElement : MonoBehaviour
    {
        [SerializeField] private string elementId;
        [SerializeField] private GreyboxKind kind;
        [SerializeField] private GreyboxPhase phase = GreyboxPhase.Core3D;
        [SerializeField, TextArea] private string designNote;
        [SerializeField] private GreyboxViewMode viewMode = GreyboxViewMode.Perspective3D;
        [SerializeField, Range(20f, 100f)] private float fieldOfView = 60f;
        [SerializeField, Min(0.1f)] private float orthographicSize = 5f;
        [SerializeField, Min(0.1f)] private float cameraDistance = 8f;
        [SerializeField, Range(-180f, 180f)] private float cameraYaw;
        [SerializeField, Range(-89f, 89f)] private float cameraPitch = 20f;
        [SerializeField, Min(0f)] private float transitionSeconds = 0.5f;

        public string ElementId { get { return elementId; } }
        public GreyboxKind Kind { get { return kind; } }
        public GreyboxPhase Phase { get { return phase; } }

        public GreyboxLayoutItem ToLayoutItem()
        {
            Vector3 position = transform.position;
            Vector3 rotation = transform.eulerAngles;
            Vector3 scale = transform.localScale;
            return new GreyboxLayoutItem
            {
                id = elementId,
                name = gameObject.name,
                kind = (int)kind,
                phase = (int)phase,
                position = new[] { position.x, position.y, position.z },
                rotation = new[] { rotation.x, rotation.y, rotation.z },
                scale = new[] { scale.x, scale.y, scale.z },
                note = designNote,
                viewMode = (int)viewMode,
                fieldOfView = fieldOfView,
                orthographicSize = orthographicSize,
                cameraDistance = cameraDistance,
                cameraYaw = cameraYaw,
                cameraPitch = cameraPitch,
                transitionSeconds = transitionSeconds
            };
        }

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(elementId))
                elementId = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        }

        private void OnDrawGizmos()
        {
            Color color = GreyboxColors.For(kind);
            Gizmos.color = new Color(color.r, color.g, color.b, 0.18f);

            if (kind == GreyboxKind.CameraArea || kind == GreyboxKind.PuzzleArea || kind == GreyboxKind.Checkpoint)
            {
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawCube(Vector3.zero, Vector3.one);
                Gizmos.color = color;
                Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
                Gizmos.matrix = Matrix4x4.identity;
            }
        }
    }

    public static class GreyboxColors
    {
        public static Color For(GreyboxKind kind)
        {
            switch (kind)
            {
                case GreyboxKind.Floor: return new Color(0.62f, 0.66f, 0.70f);
                case GreyboxKind.Wall: return new Color(0.48f, 0.53f, 0.59f);
                case GreyboxKind.Platform: return new Color(0.22f, 0.52f, 0.92f);
                case GreyboxKind.Block: return new Color(0.70f, 0.73f, 0.76f);
                case GreyboxKind.PlayerStart: return new Color(0.22f, 0.78f, 0.38f);
                case GreyboxKind.Goal: return new Color(1.00f, 0.72f, 0.18f);
                case GreyboxKind.PuzzleArea: return new Color(0.08f, 0.78f, 0.82f);
                case GreyboxKind.Checkpoint: return new Color(0.82f, 0.52f, 0.18f);
                case GreyboxKind.CameraArea: return new Color(0.67f, 0.36f, 0.88f);
                default: return Color.white;
            }
        }
    }
}
