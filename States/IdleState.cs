using System;
using System.Collections.Generic;
using System.Text;
using ElevatorControlSystem.States;

namespace ElevatorControlSystem.States
{
    public class IdleState : IElevatorState
    {
        public string StateName => "Idle";
        public bool CanMove => true;
        public bool CanOpenDoors => true;
    }
}