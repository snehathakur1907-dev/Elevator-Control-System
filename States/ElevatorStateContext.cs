using System;
using System.Collections.Generic;
using System.Text;

namespace ElevatorControlSystem.States
{
    public class ElevatorStateContext
    {
        public IElevatorState CurrentState { get; private set; }

        public ElevatorStateContext()
        {
            CurrentState = new IdleState();
        }

        public void SetState(IElevatorState newState)
        {
            CurrentState = newState;
        }

        public bool CanMove()
        {
            return CurrentState.CanMove;
        }

        public bool CanOpenDoors()
        {
            return CurrentState.CanOpenDoors;
        }
    }
}
