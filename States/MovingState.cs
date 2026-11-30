using System;
using System.Collections.Generic;
using System.Text;

namespace ElevatorControlSystem.States
{
    public class MovingState : IElevatorState
    {
        public string StateName => "Moving";
        public bool CanMove => false;
        public bool CanOpenDoors => false;
    }
}