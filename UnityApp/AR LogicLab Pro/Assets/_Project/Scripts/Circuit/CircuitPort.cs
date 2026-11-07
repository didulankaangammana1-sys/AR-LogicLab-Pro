using ARLogicLab.Core;
using UnityEngine;

namespace ARLogicLab.Circuit
{
    public enum CircuitPortDirection { Input, Output }

    [DisallowMultipleComponent]
    public sealed class CircuitPort : MonoBehaviour
    {
        private GameObject ownerObject;
        private string portName;
        private int inputIndex;

        public CircuitPortDirection Direction { get; private set; }
        public string PortName { get { return portName; } }
        public GameObject OwnerObject { get { return ownerObject; } }

        public void Initialize(GameObject owner, string anchorName)
        {
            ownerObject = owner;
            portName = anchorName;
            Direction = anchorName.StartsWith("PORT_OUT", System.StringComparison.Ordinal)
                ? CircuitPortDirection.Output : CircuitPortDirection.Input;
            inputIndex = anchorName.EndsWith("_B", System.StringComparison.Ordinal) ? 1 : 0;
        }

        public bool TryReadSignal(out bool value)
        {
            value = false;
            if (Direction != CircuitPortDirection.Output || ownerObject == null) return false;

            CircuitInputSwitch inputSwitch = ownerObject.GetComponent<CircuitInputSwitch>();
            if (inputSwitch != null && portName == "PORT_OUT_A")
            { value = inputSwitch.Value; return true; }

            LogicGateBehaviour gate = ownerObject.GetComponent<LogicGateBehaviour>();
            if (gate != null && portName == "PORT_OUT_Y")
            { value = gate.Output; return true; }

            HalfAdderBehaviour halfAdder = ownerObject.GetComponent<HalfAdderBehaviour>();
            if (halfAdder != null && portName == "PORT_OUT_SUM")
            { value = halfAdder.Sum; return true; }
            if (halfAdder != null && portName == "PORT_OUT_CARRY")
            { value = halfAdder.Carry; return true; }

            CircuitSignalRelay relay = ownerObject.GetComponent<CircuitSignalRelay>();
            if (relay != null && portName == "PORT_OUT")
            { value = relay.Value; return true; }
            return false;
        }

        public bool ApplySignal(bool value)
        {
            if (Direction != CircuitPortDirection.Input || ownerObject == null) return false;

            LogicGateBehaviour gate = ownerObject.GetComponent<LogicGateBehaviour>();
            if (gate != null && (portName == "PORT_IN_A" || portName == "PORT_IN_B"))
            { gate.SetInput(inputIndex, value); return true; }

            HalfAdderBehaviour halfAdder = ownerObject.GetComponent<HalfAdderBehaviour>();
            if (halfAdder != null && (portName == "PORT_IN_A" || portName == "PORT_IN_B"))
            {
                if (inputIndex == 0) halfAdder.SetInputA(value);
                else halfAdder.SetInputB(value);
                return true;
            }

            CircuitOutputLed led = ownerObject.GetComponent<CircuitOutputLed>();
            if (led != null && portName == "PORT_IN_LED")
            { led.SetValue(value); return true; }

            CircuitSignalRelay relay = ownerObject.GetComponent<CircuitSignalRelay>();
            if (relay != null && portName == "PORT_IN")
            { relay.SetValue(value); return true; }
            return false;
        }
    }
}
