using System;
using System.Collections.Generic;
using System.Text;

namespace ElevatorControlSystem.Observers
{
    public class ElevatorStatusSubject
    {
        private List<IElevatorObserver> observers =
            new List<IElevatorObserver>();

        public void Subscribe(IElevatorObserver observer)
        {
            observers.Add(observer);
        }

        public void Unsubscribe(IElevatorObserver observer)
        {
            observers.Remove(observer);
        }

        public void Notify(
            string elevatorName,
            string floor,
            string direction,
            string doors,
            string status)
        {
            foreach (IElevatorObserver observer in observers)
            {
                observer.UpdateElevatorStatus(
                    elevatorName,
                    floor,
                    direction,
                    doors,
                    status
                );
            }
        }
    }
}
