# ALARBA_SITIN_SYSTEM

[![.NET 10](https://img.shields.io/badge/.NET-10.0-blue.svg)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![PostgreSQL](https://img.shields.io/badge/Database-PostgreSQL-336791.svg)](https://www.postgresql.org/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

A comprehensive **Laboratory Sit-in Management System** built with ASP.NET Core MVC. This system streamlines the process of managing student laboratory sessions, seat reservations, and real-time laboratory occupancy tracking.

## 🚀 Overview

The ALARBA_SITIN_SYSTEM is designed to modernize how educational institutions manage their computer laboratories. It provides a robust platform for students to reserve seats, admins to monitor lab usage, and instructors to broadcast announcements and manage laboratory rules.

## ✨ Key Features

### 👤 For Students
- **Real-time Reservations:** Book specific seats in various laboratories with specified time slots.
- **Sit-in Tracking:** Monitor active sit-in sessions and history.
- **Reward System:** Earn and track reward points for consistent lab usage.
- **Profile Management:** Update personal information and emergency contacts.
- **Notifications:** Receive instant updates on reservation approvals and announcements.

### 🛠 For Administrators
- **Dashboard Analytics:** Comprehensive overview of laboratory occupancy and student activity.
- **Reservation Management:** Review, approve, or reject student seat requests.
- **Live Updates:** Real-time monitoring of laboratory sessions via SignalR.
- **Reporting:** Export detailed reports on laboratory usage and student attendance.
- **Resource Management:** Manage Laboratory PCs, rules, and announcements.
- **System Seeding:** Built-in tools for seeding demo and identity data.

## 🛠 Tech Stack

- **Framework:** ASP.NET Core 10.0 (MVC)
- **Database:** PostgreSQL with Entity Framework Core
- **Authentication:** ASP.NET Core Identity
- **Real-time Communication:** SignalR
- **Styling:** CSS3 & Bootstrap (Standard MVC)
- **Utilities:** DotNetEnv (Environment variables), ReportExportService

## 📂 Project Structure

```text
├── Controllers/      # Application logic and request handling
├── Models/           # Data structures and EF Core entities
├── Views/            # Razor views for the UI
├── Services/         # Business logic (Reports, Notifiers, Seeders)
├── Hubs/             # SignalR hubs for real-time updates
├── Migrations/       # Database schema versions
├── ViewModels/       # UI-specific data models
└── wwwroot/          # Static assets (JS, CSS, Images, Uploads)
```

## ⚙️ Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [PostgreSQL](https://www.postgresql.org/download/)
- [Git](https://git-scm.com/)

### Installation

1. **Clone the repository:**
   ```bash
   git clone https://github.com/yourusername/ALARBA_SITIN_SYSTEM.git
   cd ALARBA_SITIN_SYSTEM
   ```

2. **Configure Environment Variables:**
   Create a `.env` file in the root directory (or update `appsettings.json`):
   ```env
   DATABASE_URL=Host=localhost;Database=AlarbaSitInDb;Username=postgres;Password=your_password;
   ```

3. **Database Setup:**
   The application uses EF Core Migrations. Run the following to set up your database:
   ```bash
   dotnet ef database update
   ```

4. **Run the Application:**
   ```bash
   dotnet run
   ```
   Open `http://localhost:5000` (or the port specified in `launchSettings.json`) in your browser.

## 🔒 Security
- **Data Protection:** Uses local file system key persistence for session security.
- **Identity:** Implements ASP.NET Core Identity with customizable password policies.
- **Authorization:** Role-based access control (Student vs. Admin).

## 🤝 Contributing

Contributions are welcome! Please feel free to submit a Pull Request.
1. Fork the Project
2. Create your Feature Branch (`git checkout -b feature/AmazingFeature`)
3. Commit your Changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the Branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

## 📄 License

Distributed under the MIT License. See `LICENSE` for more information.

---
Developed by **Alarba**
