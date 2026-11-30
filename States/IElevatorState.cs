using System;
using System.Collections.Generic;
using System.Text;

namespace ElevatorControlSystem.States
{
    public interface IElevatorState
    {
        string StateName { get; }

        bool CanMove { get; }

        bool CanOpenDoors { get; }
    }
}
