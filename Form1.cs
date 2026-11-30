using System;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
using System.ComponentModel;
using System.Collections.Generic;
using ElevatorControlSystem.States;
using ElevatorControlSystem.Observers;


namespace ElevatorControlSystem
{
//----------------------------------------variables---------------------------------------//
    public partial class Form1 : Form
    {
        // Database connection string
        private readonly string connectionString =
            @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" +
            Path.GetFullPath(
                Path.Combine(
                    Application.StartupPath,
                    @"..\..\..\ElevatorDatabase.accdb"
                )
            ) +
            ";Persist Security Info=False;";

        // BackgroundWorker for Operation Log
        private BackgroundWorker logWorker = new BackgroundWorker();
        private bool logRefreshPending = false;

        //-------State--------//
        private ElevatorStateContext elevator1State =
             new ElevatorStateContext();

        private ElevatorStateContext elevator2State =
            new ElevatorStateContext();

        // OBSERVER PATTERN
        private ElevatorStatusSubject elevator1Subject =
            new ElevatorStatusSubject();

        private ElevatorStatusSubject elevator2Subject =
            new ElevatorStatusSubject();

        private ElevatorStatusDisplay elevator1Display;
        private ElevatorStatusDisplay elevator2Display;

        // ELEVATOR 1 VARIABLES

        int elevator1CurrentFloor = 0;
        int elevator1TargetFloor = 0;
        bool elevator1Moving = false;

        // Pending request variables
        private bool elevator1PendingRequest = false;
        private bool elevator2PendingRequest = false;

        // ELEVATOR 2 VARIABLES
        int elevator2CurrentFloor = 0;
        int elevator2TargetFloor = 0;
        bool elevator2Moving = false;

        // ELEVATOR 1 MOVEMENT VARIABLES
        private int elevator1Floor0Y = 480;
        private int elevator1Floor1Y = 120;
        private int elevator1MoveSpeed = 10;

        // ELEVATOR 2 MOVEMENT VARIABLES
        private int elevator2Floor0Y = 480;
        private int elevator2Floor1Y = 120;
        private int elevator2MoveSpeed = 10;
        private bool elevator1DoorOpen = false;
        private bool elevator2DoorOpen = false;

        // ELEVATOR 1 MOVING DOOR VARIABLES
        private bool movingDoor1Open = false;
        private bool movingDoor1Opening = false;
        private bool movingDoor1Closing = false;

        // ELEVATOR 2 MOVING DOOR VARIABLES
        private bool movingDoor2Open = false;
        private bool movingDoor2Opening = false;
        private bool movingDoor2Closing = false;

        // MOVING DOOR TIMERS
        private System.Windows.Forms.Timer movingDoorTimer1;
        private System.Windows.Forms.Timer movingDoorTimer2;
        private System.Windows.Forms.Timer movingDoorAutoCloseTimer1;
        private System.Windows.Forms.Timer movingDoorAutoCloseTimer2;

        // DOOR CLOSED POSITIONS
        private const int movingDoorLeftClosedX = 0;
        private const int movingDoorRightClosedX = 108;

        // Passenger detection simulation
        private bool elevator1PassengerDetected = false;
        private bool elevator2PassengerDetected = false;

        private int elevator1MovementTicks = 0;
        private int elevator2MovementTicks = 0;

        //-----------Elevator 1 --------------//
        private System.Windows.Forms.Timer doorTimer1;
        private bool elevator1DoorsOpening = false;
        private bool elevator1DoorsClosing = false;
        private readonly int door1LeftClosedX = 3;
        private readonly int door1RightClosedX = 106;

        //-----------Elevator 2 --------------//
        private System.Windows.Forms.Timer doorTimer2;
        private bool elevator2DoorsOpening = false;
        private bool elevator2DoorsClosing = false;
        private readonly int door2LeftClosedX = 3;
        private readonly int door2RightClosedX = 106;

        // ------ Automatic Door Timer--------- //
        private System.Windows.Forms.Timer autoCloseTimer1;
        private System.Windows.Forms.Timer autoCloseTimer2;

        //-----------Backgroundworker ------//
        private BackgroundWorker logSaveWorker = new BackgroundWorker();
        private Queue<LogEntry> logSaveQueue = new Queue<LogEntry>();

        private readonly object logQueueLock = new object();
        private class LogEntry
        {
            public int ElevatorID { get; set; }
            public string Action { get; set; }
            public int Floor { get; set; }
            public string Details { get; set; }
        }

         //  -----DELEGATE---------//
        private delegate void ElevatorMovementAction(
     object sender, EventArgs e);




    //--------------------------- constructor-------------------------//


        public Form1()
        {
            InitializeComponent();

       // --------dvg opeartionLog-----------//
            dgvOperationLog.AutoGenerateColumns = true;
            dgvOperationLog.ReadOnly = true;

         //--------- OBSERVER PATTERN SETUP------------//
            elevator1Display = new ElevatorStatusDisplay(
                (name, floor, direction, doors, status) =>
                {
                    lblE1FloorValue.Text = floor;
                    lblE1DirectionValue.Text = direction;
                    lblE1DoorsValue.Text = doors;
                    lblE1StatusValue.Text = status;
                });

            elevator2Display = new ElevatorStatusDisplay(
                (name, floor, direction, doors, status) =>
                {
                    lblE2FloorValue.Text = floor;
                    lblE2DirectionValue.Text = direction;
                    lblE2DoorsValue.Text = doors;
                    lblE2StatusValue.Text = status;
                });
            elevator1Subject.Subscribe(elevator1Display);
            elevator2Subject.Subscribe(elevator2Display);

            // Elevator 1 Door Timer
            doorTimer1 = new System.Windows.Forms.Timer();
            doorTimer1.Interval = 20;
            doorTimer1.Tick += doorTimer1_Tick;

            // Elevator 2 Door Timer
            doorTimer2 = new System.Windows.Forms.Timer();
            doorTimer2.Interval = 20;
            doorTimer2.Tick += doorTimer2_Tick;

            // Automatic Door Close Timer - Elevator 1
            autoCloseTimer1 = new System.Windows.Forms.Timer();
            autoCloseTimer1.Interval = 3000;
            autoCloseTimer1.Tick += autoCloseTimer1_Tick;

            // Automatic Door Close Timer - Elevator 2
            autoCloseTimer2 = new System.Windows.Forms.Timer();
            autoCloseTimer2.Interval = 3000;
            autoCloseTimer2.Tick += autoCloseTimer2_Tick;

            // Moving Cabin Door Timer
            movingDoorTimer1 = new System.Windows.Forms.Timer();
            movingDoorTimer1.Interval = 20;
            movingDoorTimer1.Tick += movingDoorTimer1_Tick;

            // ELEVATOR 2 MOVING CABIN DOOR TIMER
            movingDoorTimer2 = new System.Windows.Forms.Timer();
            movingDoorTimer2.Interval = 20;
            movingDoorTimer2.Tick += movingDoorTimer2_Tick;

            // ELEVATOR 1 MOVEMENT TIMER
            timerElevator1 = new System.Windows.Forms.Timer();
            timerElevator1.Interval = 20;

            ElevatorMovementAction elevator1Action =
                timerElevator1_Tick;

            timerElevator1.Tick += (sender, e) =>
                elevator1Action(sender, e);

            // ELEVATOR 2 MOVEMENT TIMER
            timerElevator2 = new System.Windows.Forms.Timer();
            timerElevator2.Interval = 20;

            ElevatorMovementAction elevator2Action =
                timerElevator2_Tick;

            timerElevator2.Tick += (sender, e) =>
                elevator2Action(sender, e);

            // --- Form KeyPreview Enable---//
            this.KeyPreview = true;
            this.KeyDown += Form1_KeyDown;

            // ELEVATOR 1
            tlpElevator1.Parent = pnlSharedShaft1;
            tlpElevator1.Dock = DockStyle.Fill;
            pnlSharedShaft1.Visible = true;

            // ELEVATOR 2
            tlpElevator2.Parent = pnlSharedShaft2;
            tlpElevator2.Dock = DockStyle.Fill;
            pnlSharedShaft2.Visible = true;

            // ELEVATOR 1 CABIN AUTO CLOSE TIMER
            movingDoorAutoCloseTimer1 = new System.Windows.Forms.Timer();
            movingDoorAutoCloseTimer1.Interval = 3000;
            movingDoorAutoCloseTimer1.Tick += movingDoorAutoCloseTimer1_Tick;

            // ELEVATOR 2 CABIN DOOR AUTO CLOSE TIMER
            movingDoorAutoCloseTimer2 = new System.Windows.Forms.Timer();
            movingDoorAutoCloseTimer2.Interval = 3000;
            movingDoorAutoCloseTimer2.Tick += movingDoorAutoCloseTimer2_Tick;

            // Elevator 1 Arrow Cursor
            lblArrowUp1.Cursor = Cursors.Hand;
            lblArrowDown1.Cursor = Cursors.Hand;
            lblArrowUp0.Cursor = Cursors.Hand;
            lblArrowDown0.Cursor = Cursors.Hand;

            // Elevator 2 Arrow Cursor
            lblArrowUp2.Cursor = Cursors.Hand;
            lblArrowDown2.Cursor = Cursors.Hand;
            lblArrowUp2Bottom.Cursor = Cursors.Hand;
            lblArrowDown2Bottom.Cursor = Cursors.Hand;

            // BackgroundWorker Setup
            logWorker.WorkerSupportsCancellation = false;
            logWorker.DoWork += logWorker_DoWork;
            logWorker.RunWorkerCompleted += logWorker_RunWorkerCompleted;

            // Save BackgroundWorker Setup
            logSaveWorker.WorkerSupportsCancellation = false;
            logSaveWorker.DoWork += logSaveWorker_DoWork;
            logSaveWorker.RunWorkerCompleted += logSaveWorker_RunWorkerCompleted;

            UpdateCurrentStatus();
            LoadOperationLog();
        }




 //--------------------------------Methods------------------------------------------------------------//



    //------------------ START ELEVATOR 1 MOVEMENT--------------//
        private void StartElevator1Movement()
        {
            if (!elevator1State.CanMove())
            {
                MessageBox.Show("Elevator 1 cannot move in current state.");
                return;
            }

            if (elevator1DoorOpen ||
                elevator1DoorsOpening ||
                elevator1DoorsClosing ||
                movingDoor1Open ||
                movingDoor1Opening ||
                movingDoor1Closing)
            {
                MessageBox.Show("Please close Elevator 1 doors first.");
                return;
            }

            elevator1Moving = true;
            elevator1MovementTicks = 0;

            // STATE PATTERN
            elevator1State.SetState(new MovingState());

            UpdateCurrentStatus();

            timerElevator1.Start();
        }

        //--------------------------------START ELEVATOR 2 MOVEMENT----------------------------------//
        private void StartElevator2Movement()
        {
            if (!elevator2State.CanMove())
            {
                MessageBox.Show("Elevator 2 cannot move in current state.");
                return;
            }

            if (elevator2DoorOpen ||
                elevator2DoorsOpening ||
                elevator2DoorsClosing ||
                movingDoor2Open ||
                movingDoor2Opening ||
                movingDoor2Closing)
            {
                MessageBox.Show("Please close Elevator 2 doors first.");
                return;
            }

            elevator2Moving = true;
            elevator2MovementTicks = 0;

            // STATE PATTERN
            elevator2State.SetState(new MovingState());

            UpdateCurrentStatus();

            timerElevator2.Start();
        }

//--------------------------------State Observer----------------------------------------//
        private void RefreshElevator1State()
        {
            if (elevator1Moving)
            {
                elevator1State.SetState(new MovingState());
            }
            else if (elevator1DoorOpen ||
                     elevator1DoorsOpening ||
                     elevator1DoorsClosing ||
                     movingDoor1Open ||
                     movingDoor1Opening ||
                     movingDoor1Closing)
            {
                elevator1State.SetState(new DoorOpenState());
            }
            else
            {
                elevator1State.SetState(new IdleState());
            }
        }

        private void RefreshElevator2State()
        {
            if (elevator2Moving)
            {
                elevator2State.SetState(new MovingState());
            }
            else if (elevator2DoorOpen ||
                     elevator2DoorsOpening ||
                     elevator2DoorsClosing ||
                     movingDoor2Open ||
                     movingDoor2Opening ||
                     movingDoor2Closing)
            {
                elevator2State.SetState(new DoorOpenState());
            }
            else
            {
                elevator2State.SetState(new IdleState());
            }
        }

//------------------------- Update Current Status --------------------------------------//
        private void UpdateCurrentStatus()
        {
 // ----------------- ELEVATOR 1 DIRECTION -------------//
            string e1Direction = elevator1Moving
                ? (elevator1TargetFloor > elevator1CurrentFloor ? "Up" : "Down")
                : "Idle";

            // ELEVATOR 1 DOORS
            string e1Doors;

            if (elevator1DoorsOpening || movingDoor1Opening)
                e1Doors = "Opening";
            else if (elevator1DoorsClosing || movingDoor1Closing)
                e1Doors = "Closing";
            else if (elevator1DoorOpen || movingDoor1Open)
                e1Doors = "Open";
            else
                e1Doors = "Closed";

            string e1Status = elevator1Moving ? "Moving" : "Online";

            // NOTIFY ELEVATOR 1 OBSERVER
            elevator1Subject.Notify(
                "Elevator 1",
                elevator1CurrentFloor.ToString(),
                e1Direction,
                e1Doors,
                e1Status
            );


     // -------------ELEVATOR 2 DIRECTION ----------------//
            string e2Direction = elevator2Moving
                ? (elevator2TargetFloor > elevator2CurrentFloor ? "Up" : "Down")
                : "Idle";

            // ELEVATOR 2 DOORS
            string e2Doors;

            if (elevator2DoorsOpening || movingDoor2Opening)
                e2Doors = "Opening";
            else if (elevator2DoorsClosing || movingDoor2Closing)
                e2Doors = "Closing";
            else if (elevator2DoorOpen || movingDoor2Open)
                e2Doors = "Open";
            else
                e2Doors = "Closed";

            string e2Status = elevator2Moving ? "Moving" : "Online";

            // NOTIFY ELEVATOR 2 OBSERVER
            elevator2Subject.Notify(
                "Elevator 2",
                elevator2CurrentFloor.ToString(),
                e2Direction,
                e2Doors,
                e2Status
            );

            UpdateArrowIndicators();
        }

 //-------------------------Door timer--------------------------------------------//

        private void doorTimer1_Tick(object sender, EventArgs e)
        {
            int step = 8;


            Panel leftDoor = elevator1CurrentFloor == 0
                ? pnlDoorLeft0
                : pnlDoorLeft1;

            Panel rightDoor = elevator1CurrentFloor == 0
                ? pnlDoorRight0
                : pnlDoorRight1;


            if (leftDoor == null || rightDoor == null)
                return;

            if (elevator1DoorsOpening)
            {
                if (leftDoor.Left > -102)
                    leftDoor.Left -= step;

                if (rightDoor.Left < 211)
                    rightDoor.Left += step;

                if (leftDoor.Left <= -102 &&
                    rightDoor.Left >= 211)
                {
                    leftDoor.Left = -102;
                    rightDoor.Left = 211;

                    elevator1DoorsOpening = false;
                    doorTimer1.Stop();

                    elevator1DoorOpen = true;
                    RefreshElevator1State();

                    SaveOperationLog(
                        1,
                        "Door Open",
                        elevator1CurrentFloor,
                        "Elevator 1 doors opened"
                    );

                    autoCloseTimer1.Stop();
                    autoCloseTimer1.Start();

                    LoadOperationLog();
                    UpdateCurrentStatus();
                }
            }
            else if (elevator1DoorsClosing)
            {
                if (leftDoor.Left < door1LeftClosedX)
                    leftDoor.Left += step;

                if (rightDoor.Left > door1RightClosedX)
                    rightDoor.Left -= step;

                if (leftDoor.Left >= door1LeftClosedX &&
                    rightDoor.Left <= door1RightClosedX)
                {
                    leftDoor.Left = door1LeftClosedX;
                    rightDoor.Left = door1RightClosedX;

                    elevator1DoorsClosing = false;
                    doorTimer1.Stop();

                    elevator1DoorOpen = false;
                    RefreshElevator1State();

                    SaveOperationLog(
                        1,
                        "Door Close",
                        elevator1CurrentFloor,
                        "Elevator 1 doors closed"
                    );

                    LoadOperationLog();
                    UpdateCurrentStatus();

                    TryStartPendingElevator1();
                }
            }
        }

        private void doorTimer2_Tick(object sender, EventArgs e)
        {
            int step = 8;

            Panel leftDoor = elevator2CurrentFloor == 0
                ? pnlDoorLeft2Bottom
                : pnlDoorLeft2;

            Panel rightDoor = elevator2CurrentFloor == 0
                ? pnlDoorRight2Bottom
                : pnlDoorRight2;

            if (leftDoor == null || rightDoor == null)
                return;

            if (elevator2DoorsOpening)
            {
                if (leftDoor.Left > -102)
                    leftDoor.Left -= step;

                if (rightDoor.Left < 211)
                    rightDoor.Left += step;

                if (leftDoor.Left <= -102 &&
                    rightDoor.Left >= 211)
                {
                    leftDoor.Left = -102;
                    rightDoor.Left = 211;

                    elevator2DoorsOpening = false;
                    doorTimer2.Stop();

                    elevator2DoorOpen = true;
                    RefreshElevator2State();

                    SaveOperationLog(
                        2,
                        "Door Open",
                        elevator2CurrentFloor,
                        "Elevator 2 doors opened"
                    );

                    autoCloseTimer2.Stop();
                    autoCloseTimer2.Start();

                    LoadOperationLog();
                    UpdateCurrentStatus();
                }
            }
            else if (elevator2DoorsClosing)
            {
                if (leftDoor.Left < door2LeftClosedX)
                    leftDoor.Left += step;

                if (rightDoor.Left > door2RightClosedX)
                    rightDoor.Left -= step;

                if (leftDoor.Left >= door2LeftClosedX &&
                    rightDoor.Left <= door2RightClosedX)
                {
                    leftDoor.Left = door2LeftClosedX;
                    rightDoor.Left = door2RightClosedX;

                    elevator2DoorsClosing = false;
                    doorTimer2.Stop();

                    elevator2DoorOpen = false;
                    RefreshElevator2State();

                    SaveOperationLog(
                        2,
                        "Door Close",
                        elevator2CurrentFloor,
                        "Elevator 2 doors closed"
                    );

                    LoadOperationLog();
                    UpdateCurrentStatus();

                    TryStartPendingElevator2();
                }
            }
        }

//---------------------------------UpdateFloorDisplays---------------------------------//
        private void UpdateFloorDisplays()
        {
            // Elevator 1 - Current Floor
            lblE1FloorValue.Text = elevator1CurrentFloor.ToString();

            // Elevator 2 - Current Floor
            lblE2FloorValue.Text = elevator2CurrentFloor.ToString();

            // Update direction arrows
            UpdateArrowIndicators();
        }


        // ------------------------------ ButtonFloor -------------------------------------//


        // ELEVATOR 1 - CALL FLOOR 1
        private void btnCallFloor1_E1_Click(object sender, EventArgs e)
        {
            RequestElevator1(1);
        }

        //private void btnCallFloor1_E1_Click(object sender, EventArgs e) => RequestElevator1(1);

        // ELEVATOR 1 - CALL FLOOR 0
        private void btnCallFloor0_E1_Click(object sender, EventArgs e)
        {
            RequestElevator1(0);
        }


        // ELEVATOR 2 - CALL FLOOR 1
        private void btnCallFloor1_E2_Click(object sender, EventArgs e)
        {
            RequestElevator2(1);
        }


        // ELEVATOR 2 - CALL FLOOR 0
        private void btnCallFloor0_E2_Click(object sender, EventArgs e)
        {
            RequestElevator2(0);
        }



 // ----------------------------------------- ELEVATOR 1 REQUEST -------------------------------//



        // ELEVATOR 1 REQUEST

        private void RequestElevator1(int targetFloor)
        {
            if (targetFloor != 0 && targetFloor != 1)
                return;

            if (elevator1Moving || elevator1PendingRequest)
            {
                MessageBox.Show("Elevator 1 is busy. Please wait.");
                return;
            }

            if (elevator1CurrentFloor == targetFloor)
            {
                MessageBox.Show("Elevator 1 is already at Floor " + targetFloor);
                return;
            }

            elevator1TargetFloor = targetFloor;

            // Check whether any door is open or animating
            if (elevator1DoorOpen ||
                elevator1DoorsOpening ||
                elevator1DoorsClosing ||
                movingDoor1Open ||
                movingDoor1Opening ||
                movingDoor1Closing)
            {
                elevator1PendingRequest = true;

                SaveOperationLog(
                    1,
                    "Pending Request",
                    targetFloor,
                    "Elevator 1 waiting for doors to close"
                );

                LoadOperationLog();
                UpdateCurrentStatus();
                return;
            }

            StartElevator1Movement();

            if (elevator1Moving)
            {
                pnlMovingCabin1.Visible = true;

                SaveOperationLog(
                    1,
                    "Floor Request",
                    targetFloor,
                    "Elevator 1 requested Floor " + targetFloor
                );

                LoadOperationLog();
            }
        }

 // ELEVATOR 2 REQUEST //
      private void RequestElevator2(int targetFloor)
        {
            if (targetFloor != 0 && targetFloor != 1)
                return;

            if (elevator2Moving || elevator2PendingRequest)
            {
                MessageBox.Show("Elevator 2 is busy. Please wait.");
                return;
            }

            if (elevator2CurrentFloor == targetFloor)
            {
                MessageBox.Show("Elevator 2 is already at Floor " + targetFloor);
                return;
            }

            elevator2TargetFloor = targetFloor;

            // Check whether any door is open or animating
            if (elevator2DoorOpen ||
                elevator2DoorsOpening ||
                elevator2DoorsClosing ||
                movingDoor2Open ||
                movingDoor2Opening ||
                movingDoor2Closing)
            {
                elevator2PendingRequest = true;

                SaveOperationLog(
                    2,
                    "Pending Request",
                    targetFloor,
                    "Elevator 2 waiting for doors to close"
                );

                LoadOperationLog();
                UpdateCurrentStatus();
                return;
            }

            StartElevator2Movement();

            if (elevator2Moving)
            {
                pnlMovingCabin2.Visible = true;

                SaveOperationLog(
                    2,
                    "Floor Request",
                    targetFloor,
                    "Elevator 2 requested Floor " + targetFloor
                );

                LoadOperationLog();
            }
        }


       private void TryStartPendingElevator1()
        {
            if (!elevator1PendingRequest || elevator1Moving)
                return;

            // Both cabin and shaft doors must be completely closed
            if (elevator1DoorOpen ||
                elevator1DoorsOpening ||
                elevator1DoorsClosing ||
                movingDoor1Open ||
                movingDoor1Opening ||
                movingDoor1Closing)
                return;

            elevator1PendingRequest = false;

            StartElevator1Movement();

            if (elevator1Moving)
                pnlMovingCabin1.Visible = true;
        }



        private void TryStartPendingElevator2()
        {
            if (!elevator2PendingRequest || elevator2Moving)
                return;

            if (elevator2DoorOpen ||
                elevator2DoorsOpening ||
                elevator2DoorsClosing ||
                movingDoor2Open ||
                movingDoor2Opening ||
                movingDoor2Closing)
                return;

            elevator2PendingRequest = false;

            StartElevator2Movement();

            if (elevator2Moving)
                pnlMovingCabin2.Visible = true;
        }

// ---------------Elevators Doors-------------------//

  // --------OpenElevator1Doors-------//
        private void OpenElevator1Doors()
        {
            if (!elevator1State.CanOpenDoors())
            {
                return;
            }

            if (elevator1DoorsOpening ||
                elevator1Moving ||
                elevator1DoorsClosing ||
                elevator1DoorOpen)
            {
                return;
            }

            elevator1DoorsOpening = true;
            elevator1DoorsClosing = false;

            UpdateCurrentStatus();

            doorTimer1.Start();
        }

        // ---------CloseElevator1Doors ------//
        private void CloseElevator1Doors()
        {
            if (elevator1PassengerDetected)
            {
                OpenElevator1Doors();
                return;
            }

            if (elevator1DoorsOpening ||
                elevator1Moving ||
                elevator1DoorsClosing ||
                !elevator1DoorOpen)
            {
                return;
            }

            elevator1DoorsClosing = true;
            elevator1DoorsOpening = false;

            UpdateCurrentStatus();

            doorTimer1.Start();
        }

        // --------OpenElevator2Doors-------//
        private void OpenElevator2Doors()
        {
            if (!elevator2State.CanOpenDoors())
            {
                return;
            }

            if (elevator2DoorsOpening ||
                elevator2Moving ||
                elevator2DoorsClosing ||
                elevator2DoorOpen)
            {
                return;
            }

            elevator2DoorsOpening = true;
            elevator2DoorsClosing = false;

            UpdateCurrentStatus();

            doorTimer2.Start();
        }

        // --------CloseElevator2Doors-------//
        private void CloseElevator2Doors()
        {
            if (elevator2PassengerDetected)
            {
                OpenElevator2Doors();
                return;
            }

            if (elevator2DoorsOpening ||
                elevator2Moving ||
                elevator2DoorsClosing ||
                !elevator2DoorOpen)
            {
                return;
            }

            elevator2DoorsClosing = true;
            elevator2DoorsOpening = false;

            UpdateCurrentStatus();

            doorTimer2.Start();
        }


        private void lblFloorDisplay1_Click(object sender, EventArgs e)
        {

        }
        private void lblFloorDisplay0_Click(object sender, EventArgs e)
        {

        }

        private void lblFloorDisplay2_Click(object sender, EventArgs e)
        {

        }

        private void lblFloorDisplay2Bottom_Click(object sender, EventArgs e)
        {

        }


   // -------------- Elevator 1 Timer Code ------------//


        private void timerElevator1_Tick(object sender, EventArgs e)
        {
            int targetY = elevator1TargetFloor == 1
                ? elevator1Floor1Y
                : elevator1Floor0Y;

            // Move Cabin Up
            if (pnlMovingCabin1.Top > targetY)
            {
                pnlMovingCabin1.Top -= elevator1MoveSpeed;

                if (pnlMovingCabin1.Top < targetY)
                    pnlMovingCabin1.Top = targetY;
            }

            // Move Cabin Down
            else if (pnlMovingCabin1.Top < targetY)
            {
                pnlMovingCabin1.Top += elevator1MoveSpeed;

                if (pnlMovingCabin1.Top > targetY)
                    pnlMovingCabin1.Top = targetY;
            }

            // Check Arrival
            if (pnlMovingCabin1.Top == targetY)
            {
                pnlMovingCabin1.Visible = false;
                timerElevator1.Stop();

                elevator1CurrentFloor = elevator1TargetFloor;
                elevator1Moving = false;
                elevator1MovementTicks = 0;

                // STATE PATTERN
                RefreshElevator1State();

                SaveOperationLog(
                    1,
                    "Arrived",
                    elevator1CurrentFloor,
                    "Elevator 1 arrived at Floor " + elevator1CurrentFloor
                );

                LoadOperationLog();

                UpdateCurrentStatus();
                UpdateFloorDisplays();
                UpdateArrowIndicators();

                OpenMovingCabinDoors1();
                OpenElevator1Doors();

                MessageBox.Show(
                    "Elevator 1 arrived at Floor " + elevator1CurrentFloor
                );
            }
        }
        // -------------- ELEVATOR 2 MOVEMENT TIMER --------------//

        private void timerElevator2_Tick(object sender, EventArgs e)
        {
            int targetY = elevator2TargetFloor == 1
                ? elevator2Floor1Y
                : elevator2Floor0Y;

            // MOVE CABIN UP
            if (pnlMovingCabin2.Top > targetY)
            {
                pnlMovingCabin2.Top -= elevator2MoveSpeed;

                if (pnlMovingCabin2.Top < targetY)
                    pnlMovingCabin2.Top = targetY;
            }

            // MOVE CABIN DOWN
            else if (pnlMovingCabin2.Top < targetY)
            {
                pnlMovingCabin2.Top += elevator2MoveSpeed;

                if (pnlMovingCabin2.Top > targetY)
                    pnlMovingCabin2.Top = targetY;
            }

            // CHECK ARRIVAL
            if (pnlMovingCabin2.Top == targetY)
            {
                pnlMovingCabin2.Visible = false;

                timerElevator2.Stop();

                elevator2CurrentFloor = elevator2TargetFloor;
                elevator2Moving = false;
                elevator2MovementTicks = 0;
                // STATE PATTERN
                RefreshElevator2State();

                SaveOperationLog(
                    2,
                    "Arrived",
                    elevator2CurrentFloor,
                    "Elevator 2 arrived at Floor " + elevator2CurrentFloor
                );

                LoadOperationLog();
                UpdateCurrentStatus();
                UpdateFloorDisplays();
                UpdateArrowIndicators();

                // Open Elevator 2 Moving Cabin Doors
                OpenMovingCabinDoors2();

                // Open Elevator 2 Shaft Doors
                OpenElevator2Doors();

                MessageBox.Show(
                    "Elevator 2 arrived at Floor " + elevator2CurrentFloor
                );
            }
        }

        //-------------Buttonevent-----------//
        private void btnE1Open_Click(object sender, EventArgs e)
        {

            if (!elevator1Moving)
            {
                OpenElevator1Doors();
            }
        }

        private void btnE1Close_Click(object sender, EventArgs e)
        {
            if (!elevator1Moving)
            {
                CloseElevator1Doors();
            }
        }

        private void btnE2Open_Click(object sender, EventArgs e)
        {
            if (!elevator2Moving)
            {
                OpenElevator2Doors();
            }
        }

        private void btnE2Close_Click(object sender, EventArgs e)
        {
            if (!elevator2Moving)
            {
                CloseElevator2Doors();
            }
        }

        private void lblE1FloorValue_Click(object sender, EventArgs e)
        {

        }

        private void lblE1DirectionValue_Click(object sender, EventArgs e)
        {

        }

        private void lblE1DoorsValue_Click(object sender, EventArgs e)
        {

        }

        private void lblE1StatusValue_Click(object sender, EventArgs e)
        {

        }

        private void lblE2FloorValue_Click(object sender, EventArgs e)
        {

        }

        private void lblE2DirectionValue_Click(object sender, EventArgs e)
        {

        }

        private void lblE2DoorsValue_Click(object sender, EventArgs e)
        {

        }

        private void lblE2StatusValue_Click(object sender, EventArgs e)
        {

        }



 // -------------------------------------------SaveOperation ----------------------------------//


        private void SaveOperationLog(
        int elevatorID,
        string action,
        int floor,
        string details)
        {
            lock (logQueueLock)
            {
                logSaveQueue.Enqueue(new LogEntry
                {
                    ElevatorID = elevatorID,
                    Action = action,
                    Floor = floor,
                    Details = details
                });
            }

            if (!logSaveWorker.IsBusy)
            {
                logSaveWorker.RunWorkerAsync();
            }
        }

 // -------------------------------------Load Operation ----------------------------------------------------//
        private void LoadOperationLog()
        {
            if (logWorker.IsBusy)
            {
                logRefreshPending = true;
                return;
            }

            logWorker.RunWorkerAsync();
        }


// ------------------------Elevator Automatic Door Close----------------------//
 // Elevator 2 Automatic Door Close
        private void autoCloseTimer1_Tick(object sender, EventArgs e)
        {
            autoCloseTimer1.Stop();
            if (!elevator1Moving &&
                elevator1DoorOpen &&
                !elevator1PassengerDetected &&
                !elevator1DoorsOpening &&
                !elevator1DoorsClosing)
            {
                CloseElevator1Doors();
            }
        }

 // Elevator 2 Automatic Door Close
        private void autoCloseTimer2_Tick(object sender, EventArgs e)
        {
            autoCloseTimer2.Stop();
            if (!elevator2Moving &&
                elevator2DoorOpen &&
                !elevator2PassengerDetected &&
                !elevator2DoorsOpening &&
                !elevator2DoorsClosing)
            {
                CloseElevator2Doors();
            }
        }



 // ------------------------------------ Passenger Detect Door Reopen Methods -----------------------------------//


     //--------------Passenger DetectElevator1--------------//
        private void DetectPassengerElevator1()
        {
            elevator1PassengerDetected = true;

            // SHAFT DOOR SAFETY
            if (elevator1DoorsClosing)
            {
                doorTimer1.Stop();
                elevator1DoorsClosing = false;
                OpenElevator1Doors();
            }

            // CABIN DOOR SAFETY
            if (movingDoor1Closing)
            {
                movingDoorTimer1.Stop();
                movingDoor1Closing = false;
                OpenMovingCabinDoors1();
            }

            UpdateCurrentStatus();
        }

        //--------------Passenger DetectElevator2--------------//
        private void DetectPassengerElevator2()
        {
            elevator2PassengerDetected = true;

            // SHAFT DOOR SAFETY
            if (elevator2DoorsClosing)
            {
                doorTimer2.Stop();
                elevator2DoorsClosing = false;
                OpenElevator2Doors();
            }

            // CABIN DOOR SAFETY
            if (movingDoor2Closing)
            {
                movingDoorTimer2.Stop();
                movingDoor2Closing = false;
                OpenMovingCabinDoors2();
            }

            UpdateCurrentStatus();
        }


        
 // ------------------- Passenger Door Auto Close  ---------------------------------//



        //Passenger Door Auto Close elevator 1

        private void PassengerLeftElevator1()
        {
            elevator1PassengerDetected = false;

            UpdateCurrentStatus();

            if (elevator1DoorOpen && !elevator1Moving)
            {
                autoCloseTimer1.Stop();
                autoCloseTimer1.Start();
            }
            // CABIN DOOR AUTO CLOSE
            if (movingDoor1Open && !elevator1Moving)
            {
                movingDoorAutoCloseTimer1.Stop();
                movingDoorAutoCloseTimer1.Start();
            }
        }


        //Passenger Door Auto Close elevator 2
        private void PassengerLeftElevator2()
        {
            elevator2PassengerDetected = false;

            UpdateCurrentStatus();

            // SHAFT DOOR AUTO CLOSE
            if (elevator2DoorOpen && !elevator2Moving)
            {
                autoCloseTimer2.Stop();
                autoCloseTimer2.Start();
            }

            // CABIN DOOR AUTO CLOSE
            if (movingDoor2Open && !elevator2Moving)
            {
                movingDoorAutoCloseTimer2.Stop();
                movingDoorAutoCloseTimer2.Start();
            }
        }



  // ----------------- Keyboard Event Method ----------------------------//


        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            // Passenger Detected
            if (e.KeyCode == Keys.P)
            {
                // ELEVATOR 1
                if (!elevator1Moving &&
                    (elevator1DoorOpen || movingDoor1Open))
                {
                    DetectPassengerElevator1();
                }

                // ELEVATOR 2
                if (!elevator2Moving &&
                    (elevator2DoorOpen || movingDoor2Open))
                {
                    DetectPassengerElevator2();
                }
            }

            // Passenger Left
            else if (e.KeyCode == Keys.L)
            {
                PassengerLeftElevator1();
                PassengerLeftElevator2();
            }
        }



        private void pnlDoorLeft0_Paint(object sender, PaintEventArgs e)
        {

        }

        private void pnlDoorRight0_Paint(object sender, PaintEventArgs e)
        {

        }

        private void pnlDoorLeft2Bottom_Paint(object sender, PaintEventArgs e)
        {

        }

        private void pnlDoorRight2Bottom_Paint(object sender, PaintEventArgs e)
        {

        }

 // ------------------------------------------FLOOR 0 -FLOOR 1 INTERNAL--------------------------//

        //Elevator 1 – Floor 1
        private void lblArrowUp1_Click(object sender, EventArgs e)
        {
            RequestElevator1(1);
        }
        private void lblArrowDown1_Click(object sender, EventArgs e)
        {
            RequestElevator1(1);
        }

        // Elevator 1 – Floor 0
        private void lblArrowUp0_Click(object sender, EventArgs e)
        {
            RequestElevator1(0);
        }
        private void lblArrowDown0_Click(object sender, EventArgs e)
        {
            RequestElevator1(0);
        }

        //Elevator 2 – Floor 1
        private void lblArrowUp2_Click(object sender, EventArgs e)
        {
            RequestElevator2(1);
        }
        private void lblArrowDown2_Click(object sender, EventArgs e)
        {
            RequestElevator2(1);
        }

        //Elevator 2 – Floor 0
        private void lblArrowUp2Bottom_Click(object sender, EventArgs e)
        {
            RequestElevator2(0);
        }
        private void lblArrowDown2Bottom_Click(object sender, EventArgs e)
        {
            RequestElevator2(0);
        }


// --------------------------------------UpdateArrowIndicators--------------------------------------//


        private void UpdateArrowIndicators()
        {
            // ELEVATOR 1
            if (elevator1Moving)
            {
                if (elevator1TargetFloor > elevator1CurrentFloor)
                {
                    lblArrowUp1.ForeColor = Color.LimeGreen;
                    lblArrowDown1.ForeColor = Color.Gray;

                    lblArrowUp0.ForeColor = Color.LimeGreen;
                    lblArrowDown0.ForeColor = Color.Gray;
                }
                else
                {
                    lblArrowUp1.ForeColor = Color.Gray;
                    lblArrowDown1.ForeColor = Color.LimeGreen;

                    lblArrowUp0.ForeColor = Color.Gray;
                    lblArrowDown0.ForeColor = Color.LimeGreen;
                }
            }
            else
            {
                lblArrowUp1.ForeColor = Color.Gray;
                lblArrowDown1.ForeColor = Color.Gray;
                lblArrowUp0.ForeColor = Color.Gray;
                lblArrowDown0.ForeColor = Color.Gray;
            }
 
            // ELEVATOR 2
            if (elevator2Moving)
            {
                if (elevator2TargetFloor > elevator2CurrentFloor)
                {
                    lblArrowUp2.ForeColor = Color.LimeGreen;
                    lblArrowDown2.ForeColor = Color.Gray;

                    lblArrowUp2Bottom.ForeColor = Color.LimeGreen;
                    lblArrowDown2Bottom.ForeColor = Color.Gray;
                }
                else
                {
                    lblArrowUp2.ForeColor = Color.Gray;
                    lblArrowDown2.ForeColor = Color.LimeGreen;

                    lblArrowUp2Bottom.ForeColor = Color.Gray;
                    lblArrowDown2Bottom.ForeColor = Color.LimeGreen;
                }
            }
            else
            {
                lblArrowUp2.ForeColor = Color.Gray;
                lblArrowDown2.ForeColor = Color.Gray;
                lblArrowUp2Bottom.ForeColor = Color.Gray;
                lblArrowDown2Bottom.ForeColor = Color.Gray;
            }
        }

//--------------------------------Door Animation Method--------------------------------------------------------//
        //----- Elevator 1 Door Animation Method -----//
        private void OpenMovingCabinDoors1()
        {
            if (elevator1Moving || movingDoor1Open ||
                movingDoor1Opening || movingDoor1Closing)
                return;

            movingDoor1Opening = true;
            movingDoorTimer1.Start();
        }

        private void CloseMovingCabinDoors1()
        {
            if (elevator1Moving || movingDoor1Opening ||
                movingDoor1Closing || !movingDoor1Open)
                return;

            movingDoorAutoCloseTimer1.Stop();
            movingDoor1Closing = true;
            movingDoorTimer1.Start();
        }

        //----- Elevator 2 Door Animation Method -----//
        private void OpenMovingCabinDoors2()
        {
            if (elevator2Moving || movingDoor2Open ||
                movingDoor2Opening || movingDoor2Closing)
                return;

            movingDoor2Opening = true;
            movingDoorTimer2.Start();
        }
        private void CloseMovingCabinDoors2()
        {
            if (elevator2Moving || movingDoor2Opening ||
                movingDoor2Closing || !movingDoor2Open)
                return;

            movingDoorAutoCloseTimer2.Stop();
            movingDoor2Closing = true;
            movingDoorTimer2.Start();
        }



 //--------------------DOOR TIMER TICK------------------------//


        // ------- ELEVATOR 1 DOOR TIMER TICK -------//
        private void movingDoorTimer1_Tick(object sender, EventArgs e)
        {
            int step = 8;

            if (movingDoor1Opening)
            {
                if (pnlMovingDoorLeft1.Left > -108)
                    pnlMovingDoorLeft1.Left -= step;

                if (pnlMovingDoorRight1.Left < 217)
                    pnlMovingDoorRight1.Left += step;

                if (pnlMovingDoorLeft1.Left <= -108 &&
                    pnlMovingDoorRight1.Left >= 217)
                {
                    pnlMovingDoorLeft1.Left = -108;
                    pnlMovingDoorRight1.Left = 217;

                    movingDoor1Opening = false;
                    movingDoor1Open = true;
                    movingDoorTimer1.Stop();
                    RefreshElevator1State();

                    movingDoorAutoCloseTimer1.Stop();
                    movingDoorAutoCloseTimer1.Start();
                }
            }
            else if (movingDoor1Closing)
            {
                if (pnlMovingDoorLeft1.Left < movingDoorLeftClosedX)
                    pnlMovingDoorLeft1.Left += step;

                if (pnlMovingDoorRight1.Left > movingDoorRightClosedX)
                    pnlMovingDoorRight1.Left -= step;

                if (pnlMovingDoorLeft1.Left >= movingDoorLeftClosedX &&
                    pnlMovingDoorRight1.Left <= movingDoorRightClosedX)
                {
                    pnlMovingDoorLeft1.Left = movingDoorLeftClosedX;
                    pnlMovingDoorRight1.Left = movingDoorRightClosedX;

                    movingDoor1Closing = false;           
                    movingDoor1Open = false;
                    movingDoorTimer1.Stop();
                    RefreshElevator1State();

                    TryStartPendingElevator1();

                    movingDoorAutoCloseTimer1.Stop();
                }
            }
        }

        // ------- ELEVATOR 2 DOOR TIMER TICK -------//
        private void movingDoorTimer2_Tick(object sender, EventArgs e)
        {
            int step = 8;

            // OPEN CABIN DOORS
            if (movingDoor2Opening)
            {
                if (pnlMovingDoorLeft2.Left > -108)
                    pnlMovingDoorLeft2.Left -= step;

                if (pnlMovingDoorRight2.Left < 217)
                    pnlMovingDoorRight2.Left += step;

                if (pnlMovingDoorLeft2.Left <= -108 &&
                    pnlMovingDoorRight2.Left >= 217)
                {
                    pnlMovingDoorLeft2.Left = -108;
                    pnlMovingDoorRight2.Left = 217;

                    movingDoor2Opening = false;
                    movingDoor2Open = true;

                    movingDoorTimer2.Stop();
                    RefreshElevator2State();

                    // START AUTO CLOSE AFTER OPENING
                    movingDoorAutoCloseTimer2.Stop();
                    movingDoorAutoCloseTimer2.Start();
                }
            }

            // CLOSE CABIN DOORS
            else if (movingDoor2Closing)
            {
                if (pnlMovingDoorLeft2.Left < movingDoorLeftClosedX)
                    pnlMovingDoorLeft2.Left += step;

                if (pnlMovingDoorRight2.Left > movingDoorRightClosedX)
                    pnlMovingDoorRight2.Left -= step;

                if (pnlMovingDoorLeft2.Left >= movingDoorLeftClosedX &&
                    pnlMovingDoorRight2.Left <= movingDoorRightClosedX)
                {
                    pnlMovingDoorLeft2.Left = movingDoorLeftClosedX;
                    pnlMovingDoorRight2.Left = movingDoorRightClosedX;

                    movingDoor2Closing = false;
                    movingDoor2Open = false;

                    movingDoorTimer2.Stop();
                    RefreshElevator2State();

                    TryStartPendingElevator2();

                    // STOP AUTO CLOSE TIMER
                    movingDoorAutoCloseTimer2.Stop();
                }
            }
        }


// ------------------Elevator cabin door autoclose---------------//

        // ELEVATOR 1 CABIN DOOR AUTO CLOSE
        private void movingDoorAutoCloseTimer1_Tick(object sender, EventArgs e)
        {
            movingDoorAutoCloseTimer1.Stop();

            if (!elevator1Moving &&
                movingDoor1Open &&
                !elevator1PassengerDetected &&
                !movingDoor1Opening &&
                !movingDoor1Closing)
            {
                CloseMovingCabinDoors1();
            }
        }

        // ELEVATOR 2 CABIN DOOR AUTO CLOSE
        private void movingDoorAutoCloseTimer2_Tick(object sender, EventArgs e)
        {
            movingDoorAutoCloseTimer2.Stop();

            if (!elevator2Moving &&
                movingDoor2Open &&
                !elevator2PassengerDetected &&
                !movingDoor2Opening &&
                !movingDoor2Closing)
            {
                CloseMovingCabinDoors2();
            }
        }

//--------------------------------------------------------------------------------------------//
        private void btnHome_Click(object sender, EventArgs e)
        {
        }

        private void btnOperationLog_Click(object sender, EventArgs e)
        {
            LoadOperationLog();
        }



 // --------------------------------SETTINGS -------------------------------------//


        private void btnSettings_Click(object sender, EventArgs e)
        {
            using (Form settingsForm = new Form())
            {
                settingsForm.Text = "Elevator Control System - Settings";
                settingsForm.Size = new Size(380, 250);
                settingsForm.StartPosition = FormStartPosition.CenterParent;
                settingsForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                settingsForm.MaximizeBox = false;
                settingsForm.MinimizeBox = false;
                settingsForm.BackColor = Color.White;

                Label lblTitle = new Label();
                lblTitle.Text = "System Settings";
                lblTitle.Font = new Font("Segoe UI", 16, FontStyle.Bold);
                lblTitle.ForeColor = Color.Navy;
                lblTitle.Location = new Point(25, 20);
                lblTitle.AutoSize = true;

                Label lblSpeed = new Label();
                lblSpeed.Text = "Elevator Timer Speed (milliseconds):";
                lblSpeed.Location = new Point(25, 80);
                lblSpeed.AutoSize = true;

                NumericUpDown numSpeed = new NumericUpDown();
                numSpeed.Minimum = 100;
                numSpeed.Maximum = 2000;
                numSpeed.Increment = 100;
                numSpeed.Value = 100;

                numSpeed.Location = new Point(25, 110);
                numSpeed.Width = 150;

                Button btnSave = new Button();
                btnSave.Text = "Save Settings";
                btnSave.BackColor = Color.SeaGreen;
                btnSave.ForeColor = Color.White;
                btnSave.FlatStyle = FlatStyle.Flat;
                btnSave.Location = new Point(25, 155);
                btnSave.Size = new Size(130, 35);

                btnSave.Click += (s, args) =>
                {
                    timerElevator1.Interval = (int)numSpeed.Value;
                    timerElevator2.Interval = (int)numSpeed.Value;

                    MessageBox.Show(
                        "Settings saved successfully!",
                        "Settings",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    settingsForm.Close();
                };

                settingsForm.Controls.Add(lblTitle);
                settingsForm.Controls.Add(lblSpeed);
                settingsForm.Controls.Add(numSpeed);
                settingsForm.Controls.Add(btnSave);

                settingsForm.ShowDialog(this);
            }
        }

// ---------------------------------- ABOUT -------------------------------------//


        private void btnAbout_Click(object sender, EventArgs e)
        {
            using (Form aboutForm = new Form())
            {
                aboutForm.Text = "About - SkyView Tower";
                aboutForm.Size = new Size(450, 400);
                aboutForm.StartPosition = FormStartPosition.CenterParent;
                aboutForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                aboutForm.MaximizeBox = false;
                aboutForm.MinimizeBox = false;
                aboutForm.BackColor = Color.White;

                Label lblTitle = new Label();
                lblTitle.Text = "SKYVIEW TOWER";
                lblTitle.Font = new Font("Segoe UI", 20, FontStyle.Bold);
                lblTitle.ForeColor = Color.Navy;
                lblTitle.TextAlign = ContentAlignment.MiddleCenter;
                lblTitle.Location = new Point(20, 25);
                lblTitle.Size = new Size(390, 45);

                Label lblSubtitle = new Label();
                lblSubtitle.Text = "ELEVATOR CONTROL SYSTEM";
                lblSubtitle.Font = new Font("Segoe UI", 11, FontStyle.Bold);
                lblSubtitle.ForeColor = Color.DarkGoldenrod;
                lblSubtitle.TextAlign = ContentAlignment.MiddleCenter;
                lblSubtitle.Location = new Point(20, 75);
                lblSubtitle.Size = new Size(390, 30);

                Label lblDescription = new Label();
                lblDescription.Text =
                    "A Windows Forms application designed to manage " +
                    "two elevators in a building.\n\n" +
                    "Main Features:\n" +
                    "• Floor request and floor status display\n" +
                    "• Elevator door open and close controls\n" +
                    "• Operation history stored in MS Access\n" +
                    "• Delete selected logs and clear all logs\n" +
                    "• Timer-based floor movement simulation";

                lblDescription.Font = new Font("Segoe UI", 10);
                lblDescription.Location = new Point(30, 125);
                lblDescription.Size = new Size(370, 175);

                Button btnClose = new Button();
                btnClose.Text = "Close";
                btnClose.Font = new Font("Segoe UI", 10, FontStyle.Bold);
                btnClose.BackColor = Color.Navy;
                btnClose.ForeColor = Color.White;
                btnClose.FlatStyle = FlatStyle.Flat;
                btnClose.Location = new Point(155, 310);
                btnClose.Size = new Size(120, 35);
                btnClose.Click += (s, args) => aboutForm.Close();

                aboutForm.Controls.Add(lblTitle);
                aboutForm.Controls.Add(lblSubtitle);
                aboutForm.Controls.Add(lblDescription);
                aboutForm.Controls.Add(btnClose);

                aboutForm.ShowDialog(this);
            }
        }



//-------------------------------------- BackgroundWorker - Database Loading-------------------------------------------//


        private void logWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            try
            {
                DataTable dt = new DataTable();

                using (OleDbConnection con =
                    new OleDbConnection(connectionString))
                {
                    string query = "SELECT * FROM ElevatorLogs ORDER BY LogID DESC";

                    using (OleDbDataAdapter adapter =
                        new OleDbDataAdapter(query, con))
                    {
                        adapter.Fill(dt);
                    }
                }

                e.Result = dt;
            }
            catch (Exception ex)
            {
                e.Result = ex.Message;
            }
        }



// -------------------------------------BackgroundWorker - Display Result-------------------------------//


        private void logWorker_RunWorkerCompleted(
            object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Result is string error)
            {
                MessageBox.Show(error, "Database Error");
                return;
            }

            dgvOperationLog.DataSource = e.Result as DataTable;

            if (logRefreshPending)
            {
                logRefreshPending = false;
                LoadOperationLog();
            }
        }

        private void logSaveWorker_DoWork(
              object sender, DoWorkEventArgs e)
        {
            List<string> errors = new List<string>();

            while (true)
            {
                LogEntry entry;

                lock (logQueueLock)
                {
                    if (logSaveQueue.Count == 0)
                        break;

                    entry = logSaveQueue.Dequeue();
                }

                try
                {
                    using (OleDbConnection con =
                        new OleDbConnection(connectionString))
                    {
                        string query =
                            "SELECT * FROM ElevatorLogs WHERE 1 = 0";

                        using (OleDbDataAdapter adapter =
                            new OleDbDataAdapter(query, con))
                        {
                            using (OleDbCommandBuilder builder =
                                new OleDbCommandBuilder(adapter))
                            {
                                builder.QuotePrefix = "[";
                                builder.QuoteSuffix = "]";

                                DataTable dt = new DataTable();

                                adapter.FillSchema(dt, SchemaType.Source);

                                DataRow newRow = dt.NewRow();

                                newRow["LogTime"] = DateTime.Now;
                                newRow["ElevatorID"] = entry.ElevatorID;
                                newRow["Action"] = entry.Action;
                                newRow["Floor"] = entry.Floor;
                                newRow["Details"] = entry.Details;

                                dt.Rows.Add(newRow);

                                adapter.Update(dt);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(ex.Message);
                }
            }

            e.Result = errors;
        }
        private void logSaveWorker_RunWorkerCompleted(
            object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Error != null)
            {
                MessageBox.Show(
                    "Unable to save operation log: " + e.Error.Message);
                return;
            }

            List<string> errors = e.Result as List<string>;

            if (errors != null && errors.Count > 0)
            {
                MessageBox.Show(
                    "Some operation logs could not be saved:\n" +
                    string.Join("\n", errors));
            }

            LoadOperationLog();
        }


    }

}