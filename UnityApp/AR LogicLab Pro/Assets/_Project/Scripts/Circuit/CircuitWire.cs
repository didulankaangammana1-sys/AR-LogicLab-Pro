using UnityEngine;

namespace ARLogicLab.Circuit
{
    [DisallowMultipleComponent]
    public sealed class CircuitWire : MonoBehaviour
    {
        private CircuitPort source;
        private CircuitPort target;
        private LineRenderer line;
        private bool hasLoggedConnectionError;

        public CircuitPort Source { get { return source; } }
        public CircuitPort Target { get { return target; } }

        public void Initialize(CircuitPort sourcePort, CircuitPort targetPort)
        {
            source = sourcePort;
            target = targetPort;
            line = GetComponent<LineRenderer>();
            if (line == null) line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = 0.008f;
            line.endWidth = 0.008f;
            line.numCapVertices = 4;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null) line.material = new Material(shader);
            RefreshSignal();
        }

        public bool RefreshSignal()
        {
            if (source == null || target == null || line == null) return false;
            bool signal;
            if (!source.TryReadSignal(out signal) || !target.ApplySignal(signal))
            {
                if (!hasLoggedConnectionError)
                {
                    Debug.LogError("Circuit wire has an unsupported source or target port.", this);
                    hasLoggedConnectionError = true;
                }
                return false;
            }

            line.SetPosition(0, source.transform.position);
            line.SetPosition(1, target.transform.position);
            Color color = signal ? new Color(0.05f, 0.92f, 1.0f, 1.0f) : new Color(0.22f, 0.38f, 0.50f, 1.0f);
            line.startColor = color;
            line.endColor = color;
            return true;
        }

        private void OnDestroy()
        {
            if (line != null && line.material != null)
            {
                if (Application.isPlaying) Destroy(line.material);
                else DestroyImmediate(line.material);
            }
        }
    }
}


