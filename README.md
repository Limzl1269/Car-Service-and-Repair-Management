# Car Service and Repair Management Web App (Toyoto Autocare Centre)

**Version 1.0** | ASP.NET Core MVC (`.NET 11.0`) + SQLite | Windows & macOS (`localhost`)

A browser-based workshop management web application built for **AMCS2194 Mini Project (September 2026)** at TAR UMT (Diploma in Information Technology, Group DFTY2S2). The system handles customer profiles, Toyoto vehicle garages, fixed-price service packages, fault repair inspections, spare parts inventory, staff administration, supported car models, real-time SignalR vehicle status tracking, workshop loyalty rewards, downloadable QuestPDF receipts, and QR code E-Pass check-in.

---

## Project Information

| Field | Details |
| :--- | :--- |
| **Course** | AMCS2194 Mini Project (September 2026) |
| **Programme & Group** | Diploma in Information Technology (DIT) - DFTY2S2 |
| **Tutor** | Ellis Chieng |
| **Date Submitted** | 11/12/2026 |
| **Repository** | https://github.com/Limzl1269/Car-Service-and-Repair-Management |
| **Deployment** | Localhost only (no live production deployment) |

### Developers & Module Ownership

| Team Member | Student ID | Core CRUD Modules | Unique Feature |
| :--- | :--- | :--- | :--- |
| **Enrique Lim** | 25SMD08802 | Customer Management, Service Appointment Management | Live Vehicle Status Tracker (SignalR) |
| **Jerome Lau Li Meng** | 25SMD01779 | Inventory Management, Repair Appointment Management | Workshop Loyalty and Rewards System |
| **Lim Zi Liang** | 25SMD06048 | Staff Management, Car Type Management | QR Code Appointment E-Pass Check-In |

---

## System Requirements

| Software / Component | Requirement |
| :--- | :--- |
| **Operating System** | Windows 10/11 or macOS |
| **Framework & SDK** | [.NET 11.0 SDK](https://dotnet.microsoft.com/download) (`net11.0`, ASP.NET Core MVC) |
| **Database** | SQLite (`carworkshop.db`, embedded — no external database server required) |
| **Code Editor (Recommended)** | [Visual Studio Code](https://code.visualstudio.com/) |
| **VS Code Extension (Optional)** | C# Dev Kit (`ms-dotnettools.csdevkit`) for viewing or debugging C# |
| **Web Browser** | Google Chrome, Microsoft Edge, or Safari |
| **Webcam (Optional)** | For live QR Code E-Pass scanning via `jsQR` (manual reference entry is also built in) |
| **Git** | Required for cloning the repository |

> **Dependencies:** Internet access is needed once to restore NuGet packages (`Microsoft.EntityFrameworkCore.Sqlite`, `.Design`, `.Tools` `11.0.0`; `QuestPDF` `2026.9.2` Community Licence; `QRCoder` `1.8.1`). Client-side libraries (`signalr.min.js`, `jsQR.min.js`, Bootstrap, jQuery Validation, and Effect Atlas) are bundled locally in `wwwroot/lib/`.

---

## Project Structure

```text
CarServiceAndRepairManagement/
├── CarServiceAndRepairManagement.csproj   # Project file (.NET 11.0 & NuGet packages)
├── Program.cs                             # Middleware pipeline, cookie auth & SignalR routing
├── appsettings.json                       # SQLite connection string configuration
├── carworkshop.db                         # SQLite database (11 tables & demo data)
├── Controllers/                           # 9 MVC controllers (Home, Account, Garage, Booking,
│                                          # Appointments, Staff, Workshop, Inventory, CarModels)
├── Data/                                  # AppDbContext.cs & DbSeeder.cs
├── Hubs/                                  # WorkshopHub.cs (SignalR real-time notifications)
├── Models/                                # Entity models & view models
├── Services/                              # Passwords, PdfService, LoyaltyService,
│                                          # ProfilePictures, Format, HtmlExtensions, UserExtensions
├── Views/                                 # Razor views (.cshtml) & Shared layout/partials
├── wwwroot/                               # CSS, JS, bundled client libs & uploaded avatars
└── README.md                              # Project documentation & setup guide
```

---

## Installation & Setup

### 1. Install Prerequisites

1. Download and install the **.NET 11.0 SDK** from https://dotnet.microsoft.com/download.
2. *(Recommended)* Install **Visual Studio Code** and the optional **C# Dev Kit** (`ms-dotnettools.csdevkit`) extension.
3. Verify the SDK installation in your terminal:

```bash
dotnet --version
```

### 2. Clone the Repository

```bash
git clone [https://github.com/Limzl1269/Car-Service-and-Repair-Management.git](https://github.com/Limzl1269/Car-Service-and-Repair-Management.git)
cd Car-Service-and-Repair-Management
```

*(Alternatively, click **Code > Download ZIP** on GitHub, extract the archive, and open the folder containing `CarServiceAndRepairManagement.csproj` and `Program.cs`.)*

### 3. Verify Database Configuration

Confirm `appsettings.json` points to the local SQLite database:

```json
{
  "ConnectionStrings": {
    "Default": "Data Source=carworkshop.db"
  }
}
```

No separate database server (such as MySQL or XAMPP) is needed. If `carworkshop.db` is not present in the project root, `DbSeeder.Seed(db)` automatically creates all 11 tables on startup and seeds 12 Toyoto models, 18 spare parts, 5 fixed-price service packages, one staff account, and one demo customer account.

### 4. Restore & Run

Open the project folder in Visual Studio Code, launch the integrated terminal (**Terminal > New Terminal**, or press `Ctrl + backtick`), and run:

```bash
dotnet restore
dotnet run
```

Wait for the terminal to output:

```text
Now listening on: https://localhost:xxxx
Now listening on: http://localhost:xxxx
```

### 5. Open in Browser

Keep the terminal running, then open the printed `https://localhost:xxxx` URL in Google Chrome, Edge, or Safari. Use `https://localhost` when testing the webcam QR Code E-Pass scanner so the browser permits camera access.

---

## Demo Accounts & Testing

All users sign in on the single unified login page (`/Account/Login`), which detects the account role and redirects Staff to `/Staff/Dashboard` and Customers to `/Appointments/Index`.

| Role | Email | Password | Availability |
| :--- | :--- | :--- | :--- |
| **Staff** | `staff@toyotoautocare.local` | `Staff123!` | Included in submitted `carworkshop.db` and auto-seeded on fresh startup |
| **Customer** | `customer123@gmail.com` | `Customer123` | Included in submitted `carworkshop.db` |
| **Customer** | `customer1234@gmail.com` | `Customer1234` | Included in submitted `carworkshop.db` |
| **Customer (Fallback)** | `customer@toyotoautocare.local` | `Customer123!` | Auto-seeded demo customer (250 welcome loyalty points) on a fresh database |

*All demo accounts are disposable local test credentials stored with salted PBKDF2 password hashes.*

### Feature Walkthrough

1. **Public Pages & Theme Switcher:** Browse services and supported Toyoto models on the Home page and toggle Light/Dark mode from the navigation bar.
2. **Customer Management:** Log in as a customer or register a new account, update profile details or upload a JPG/PNG/WebP avatar (up to 2 MB), and manage Toyoto vehicles in **My garage**.
3. **Service Appointment Management:** Book a fixed-price service package on a valid future non-Sunday `dd/mm/yyyy` slot, optionally redeem loyalty points, then test **Move booking**, **Cancel booking**, and **Download booking PDF**.
4. **Inventory Management:** Sign in as staff in a separate browser window or incognito tab, open **Inventory**, search/filter parts, add or edit items, and verify delete protection on parts referenced by past jobs.
5. **Repair Appointment Management & Loyalty System:** Book a repair appointment (RM 50.00 upfront diagnostic fee), log parts as staff (verifying automatic stock deduction and SignalR low-stock warning toasts), enter labor cost and mechanic notes, click **Generate final invoice**, settle the balance as the customer using loyalty points (`100 points = RM 10.00 off`), and mark the job **Completed** to award points (`1 point per RM 1.00 paid`).
6. **Staff Management & QR Code E-Pass Check-In:** View the **Staff Dashboard**, add and delete a test account in **Team** (confirming self-deletion is blocked), and use **Check-in** to scan a customer's QR E-Pass via webcam or type its `TAC-XXXXXX` reference code.
7. **Live Vehicle Status Tracker:** Keep the customer booking details page open alongside the staff job page; update the stage as staff and confirm the 7-stage progress bar updates live via SignalR without refreshing.
8. **Car Type Management:** Open **Car types**, verify the case-insensitive duplicate guard (e.g., `toyoto` / `kamry`), add a model and confirm it appears in **My garage**, test deleting an in-use model (blocked), and delete the unused test model.
9. **Role-Based Access Control:** Log out and confirm staff routes (`/Staff/Dashboard`, `/Inventory`, `/CarModels`) reject unauthenticated or customer requests.

---

## Troubleshooting

| Problem | Solution |
| :--- | :--- |
| `dotnet` not recognized or SDK version mismatch | Install the **.NET 11.0 SDK**, restart VS Code and Terminal, and verify with `dotnet --version`. |
| `dotnet restore` fails | Check internet connectivity and confirm the terminal is inside the folder containing `CarServiceAndRepairManagement.csproj`. |
| Port already in use on `dotnet run` | Stop any running instance (`Ctrl + C`) or run `dotnet run --urls "https://localhost:5051;http://localhost:5050"`. |
| Untrusted HTTPS localhost warning | Run `dotnet dev-certs https --trust`, or select **Advanced > Proceed to localhost** in the browser. |
| `customer123@gmail.com` or `customer1234@gmail.com` fails to log in | Confirm the submitted `carworkshop.db` sits next to `Program.cs`, or sign in with the auto-seeded fallback `customer@toyotoautocare.local` (`Customer123!`). |
| Webcam QR scanner does not open | Access the site via `https://localhost`, allow browser camera permissions, or use the manual `TAC-XXXXXX` code input. |
| SignalR updates or low-stock toasts do not appear | Verify both windows are logged in, check for the green `Live` badge on the Staff Dashboard, and disable any browser extension blocking local WebSockets. |

---

## Stopping, Restarting & Resetting

- **Stop:** Log out in the browser and press `Ctrl + C` in the terminal.
- **Restart:** Run `dotnet run` in the project root folder.
- **Reset Database:** Stop the server, delete `carworkshop.db` (plus any `.db-wal` / `.db-shm` files if present), and run `dotnet run` to generate a clean auto-seeded SQLite database.

---

## Scope, Security & Known Limitations

- **Localhost Simulation:** Built for local academic demonstration; does not integrate with live payment gateways, SMS APIs, physical OBD scanners, or external supplier APIs. Card, online banking, and counter payments are simulated locally.
- **Security Controls:** Salted PBKDF2 password hashing (`Services/Passwords.cs`), global anti-forgery tokens on POST endpoints (`Program.cs`), role-based cookie authentication (`Customer` / `Staff`), and live principal validation that signs out deleted accounts immediately.
- **Privacy:** Local demo databases and test credentials are for local testing only and should not be used in production.

---

## Verification Record

| Item | Details |
| :--- | :--- |
| **Test Date** | 11/12/2026 |
| **Operating System** | macOS / Windows 11 |
| **.NET SDK Version** | `11.0.100` |
| **Result** | Pass |
