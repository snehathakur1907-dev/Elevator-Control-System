using System;
using System.Collections.Generic;
using System.Text;

namespace ElevatorControlSystem.Observers
{
    public interface IElevatorObserver
    {
        void UpdateElevatorStatus(
            string elevatorName,
            string floor,
            string direction,
            string doors,
            string status
        );
    }
}