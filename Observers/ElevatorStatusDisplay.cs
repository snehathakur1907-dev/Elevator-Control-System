using System;
using System.Collections.Generic;
using System.Text;

namespace ElevatorControlSystem.Observers
{
    public class ElevatorStatusDisplay : IElevatorObserver
    {
        private readonly Action<string, string, string, string, string> updateDisplay;
        public ElevatorStatusDisplay(
            Action<string, string, string, string, string> updateDisplay)
        {
            this.updateDisplay = updateDisplay;
        }

        public void UpdateElevatorStatus(
            string elevatorName,
            string floor,
            string direction,
            string doors,
            string status)
        {
            updateDisplay?.Invoke(
                elevatorName,
                floor,
                direction,
                doors,
                status
            );
        }
    }
}
