# 🛗 Elevator Control System

A Windows desktop-based Elevator Control System developed using **C# and .NET Windows Forms**. This project simulates the operation of two elevators, including elevator movement, floor selection, door operations, real-time status updates, and operation logging.

The system demonstrates the practical implementation of Object-Oriented Programming concepts, software design patterns, event-driven programming, and database connectivity.

## 📌 Project Overview

The Elevator Control System is designed to simulate how multiple elevators operate within a building. Users can interact with the system through a graphical user interface to control elevator movement, request floors, monitor elevator status, and view recorded operations.

The application manages two independent elevators and uses design patterns to organize elevator behaviour and status communication.

## ✨ Features

- **Dual Elevator Management:** Controls two elevators independently.
- **Floor Selection:** Allows users to request elevator movement between configured floors.
- **Elevator Movement Simulation:** Uses Windows Forms timers to simulate elevator movement.
- **Automatic Door Operations:** Supports opening, closing, and automatic door closing.
- **Real-Time Status Monitoring:** Displays the current floor, direction, door status, and elevator condition.
- **State Management:** Controls elevator behaviour according to its current state.
- **Observer-Based Updates:** Automatically updates the user interface when elevator status changes.
- **Operation Logging:** Records elevator activities and displays operation history.
- **Database Integration:** Uses Microsoft Access to store and retrieve operation records.
- **Background Processing:** Uses BackgroundWorker and a queue to handle operation-log processing.

## 🛠️ Technologies Used

| Technology | Purpose |
|---|---|
| C# | Main programming language |
| .NET 10.0 | Application framework |
| Windows Forms | Graphical User Interface |
| Microsoft Access | Database management |
| OLE DB | Database connectivity |
| Visual Studio | Development environment |
| Git & GitHub | Version control |

## 🏗️ Design Patterns Implemented

### 1. State Design Pattern

The State Pattern manages elevator behaviour depending on its current state.

The system includes:

- `IdleState` – Elevator is not moving.
- `MovingState` – Elevator is travelling between floors.
- `DoorOpenState` – Elevator doors are open or undergoing door operations.

**Purpose:** Prevents invalid operations and manages state-dependent elevator behaviour.

### 2. Observer Design Pattern

The Observer Pattern is used to notify the user interface whenever elevator information changes.

The implementation includes:

- `ElevatorStatusSubject` – Maintains and notifies observers.
- `ElevatorStatusDisplay` – Receives updates and refreshes the elevator status display.

**Purpose:** Keeps the elevator information displayed on the interface synchronized with the current elevator status.

## 📂 Project Structure

```text
Elevator-Control-System/
│
├── Images/
│
├── Observers/
│   ├── ElevatorStatusSubject.cs
│   └── ElevatorStatusDisplay.cs
│
├── Properties/
│
├── Resources/
│
├── States/
│   ├── IdleState.cs
│   ├── MovingState.cs
│   ├── DoorOpenState.cs
│   └── ElevatorStateContext.cs
│
├── ElevatorDatabase.accdb
│
├── ElevatorControlSystem.csproj
├── ElevatorControlSystem.slnx
│
├── Form1.cs
├── Form1.Designer.cs
├── Form1.resx
│
├── Program.cs
└── README.md
```

*Note: The structure above illustrates the main project components; individual filenames may vary depending on the current repository version.*

## ⚙️ Installation and Setup

Follow these steps to run the project locally.

### Prerequisites

Make sure you have installed:

- Windows 10 or Windows 11
- Visual Studio 2022 or a compatible Visual Studio version supporting .NET 10
- .NET 10 SDK
- Microsoft Access Database Engine (ACE OLE DB Provider)

### Step 1: Clone the Repository

Open PowerShell or Command Prompt and execute:

```bash
git clone https://github.com/snehathakur1907-dev/Elevator-Control-System.git
```

### Step 2: Navigate to the Project Folder

```bash
cd Elevator-Control-System
```

### Step 3: Open the Project

Open the solution file:

```text
ElevatorControlSystem.slnx
```

Alternatively, open `ElevatorControlSystem.csproj` directly in Visual Studio.

### Step 4: Restore Dependencies

Run the following command in the project directory:

```bash
dotnet restore
```

### Step 5: Build the Project

```bash
dotnet build
```

### Step 6: Run the Application

```bash
dotnet run
```

Alternatively, press **F5** in Visual Studio to build and run the application.

## 🗄️ Database Configuration

The application uses a Microsoft Access database:

```text
ElevatorDatabase.accdb
```

Database connectivity is implemented using:

- `System.Data.OleDb`
- Microsoft ACE OLE DB Provider

Make sure the Microsoft Access Database Engine is installed and the database file is available in the expected project location.

The database is configured to be copied to the build output directory.

## 🧠 Key Programming Concepts

This project demonstrates several important programming concepts:

- Object-Oriented Programming (OOP)
- Encapsulation
- Abstraction
- Event-Driven Programming
- Delegates and Events
- State Design Pattern
- Observer Design Pattern
- Queue Data Structure
- Multithreading and Background Processing
- Database Connectivity
- Exception Handling
- Windows Forms Timer Operations

## 🎯 Project Objectives

1. Develop a functional elevator simulation system.
2. Implement multiple elevator controls.
3. Apply the State and Observer Design Patterns.
4. Manage elevator movement and door operations.
5. Display real-time elevator status.
6. Maintain an operation history using database integration.
7. Improve understanding of Object-Oriented Programming and software design principles.

## 🚀 Future Improvements

- Add support for more elevators and floors.
- Implement an intelligent elevator allocation algorithm.
- Improve passenger request scheduling.
- Add priority handling for emergency situations.
- Introduce advanced elevator monitoring and analytics.
- Improve database management and reporting.

## 👩‍💻 Developer

**Sneha Thakur**

GitHub: [@snehathakur1907-dev](https://github.com/snehathakur1907-dev)

Project: [Elevator Control System](https://github.com/snehathakur1907-dev/Elevator-Control-System)

---

⭐ If you find this project interesting, feel free to explore the repository and share your feedback.

**Developed with C# and .NET Windows Forms.**