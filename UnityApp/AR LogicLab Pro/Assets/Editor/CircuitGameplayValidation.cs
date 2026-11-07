using ARLogicLab.Core;
using ARLogicLab.Circuit;
using UnityEditor;
using UnityEngine;

namespace ARLogicLab.Editor
{
    public static class CircuitGameplayValidation
    {
        [MenuItem("Tools/AR LogicLab/Validate Circuit Signal Flow")]
        public static void Validate()
        {
            GameObject switchAObject = null;
            GameObject switchBObject = null;
            GameObject gateObject = null;
            GameObject ledObject = null;
            GameObject wireAObject = null;
            GameObject wireBObject = null;
            GameObject wireOutputObject = null;

            try
            {
                switchAObject = new GameObject("Validation Switch A");
                switchBObject = new GameObject("Validation Switch B");
                gateObject = new GameObject("Validation AND Gate");
                ledObject = new GameObject("Validation LED");

                CircuitInputSwitch switchA = switchAObject.AddComponent<CircuitInputSwitch>();
                CircuitInputSwitch switchB = switchBObject.AddComponent<CircuitInputSwitch>();
                LogicGateBehaviour gate = gateObject.AddComponent<LogicGateBehaviour>();
                gate.SetGateType(LogicGateType.AND);
                CircuitOutputLed led = ledObject.AddComponent<CircuitOutputLed>();

                CircuitPort sourceA = CreatePort(switchAObject, "PORT_OUT_A");
                CircuitPort sourceB = CreatePort(switchBObject, "PORT_OUT_A");
                CircuitPort targetA = CreatePort(gateObject, "PORT_IN_A");
                CircuitPort targetB = CreatePort(gateObject, "PORT_IN_B");
                CircuitPort gateOutput = CreatePort(gateObject, "PORT_OUT_Y");
                CircuitPort ledInput = CreatePort(ledObject, "PORT_IN_LED");

                wireAObject = new GameObject("Validation Wire A");
                wireBObject = new GameObject("Validation Wire B");
                wireOutputObject = new GameObject("Validation Wire Output");
                CircuitWire wireA = wireAObject.AddComponent<CircuitWire>();
                CircuitWire wireB = wireBObject.AddComponent<CircuitWire>();
                CircuitWire wireOutput = wireOutputObject.AddComponent<CircuitWire>();
                wireA.Initialize(sourceA, targetA);
                wireB.Initialize(sourceB, targetB);
                wireOutput.Initialize(gateOutput, ledInput);

                bool[] values = { false, true };
                for (int a = 0; a < values.Length; a++)
                {
                    for (int b = 0; b < values.Length; b++)
                    {
                        switchA.SetValue(values[a]);
                        switchB.SetValue(values[b]);
                        if (!wireA.RefreshSignal() || !wireB.RefreshSignal() || !wireOutput.RefreshSignal())
                            throw new System.InvalidOperationException("A circuit wire could not propagate its signal.");
                        bool expected = values[a] && values[b];
                        if (gate.Output != expected || led.Value != expected)
                            throw new System.InvalidOperationException("AND-to-LED signal flow failed for inputs " + a + ", " + b + ".");
                    }
                }

                Debug.Log("Circuit signal validation passed: two switches drive an AND gate and LED for all four input combinations.");
            }
            finally
            {
                DestroyTemporary(wireAObject);
                DestroyTemporary(wireBObject);
                DestroyTemporary(wireOutputObject);
                DestroyTemporary(switchAObject);
                DestroyTemporary(switchBObject);
                DestroyTemporary(gateObject);
                DestroyTemporary(ledObject);
            }
        }

        private static CircuitPort CreatePort(GameObject owner, string name)
        {
            GameObject portObject = new GameObject(name);
            portObject.transform.SetParent(owner.transform, false);
            CircuitPort port = portObject.AddComponent<CircuitPort>();
            port.Initialize(owner, name);
            return port;
        }

        private static void DestroyTemporary(GameObject target)
        {
            if (target != null)
                Object.DestroyImmediate(target);
        }
    }
}
