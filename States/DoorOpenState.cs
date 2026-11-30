using System;
using System.Collections.Generic;
using System.Text;

namespace ElevatorControlSystem.States
{
    public class DoorOpenState : IElevatorState
    {
        public string StateName => "Door Open";
        public bool CanMove => false;
        public bool CanOpenDoors => true;
    }
}