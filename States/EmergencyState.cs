using System;
using System.Collections.Generic;
using System.Text;

namespace ElevatorControlSystem.States
{
    public class EmergencyState : IElevatorState
    {
        public string StateName => "Emergency";
        public bool CanMove => false;
        public bool CanOpenDoors => false;
    }
}