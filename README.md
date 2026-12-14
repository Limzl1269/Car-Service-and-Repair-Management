# Car Service and Repair Management Web App (Toyoto Autocare Centre)

**Software Project / Installation Guide**  
**Version:** 1.0  
**Platform:** ASP.NET Core MVC | .NET 11.0 | SQLite

The Car Service and Repair Management Web App (Toyoto Autocare Centre) is a web-based workshop management platform built for the AMCS2194 Mini Project. Customers can register accounts, manage their Toyoto vehicles in My Garage, schedule fixed-price routine service packages or fault repair inspections, track live vehicle progress via SignalR, earn and redeem loyalty points, and download QuestPDF receipts with embedded QR code E-Passes. Workshop staff can monitor daily operations on a live dashboard, check arriving vehicles in via webcam QR scan or reference code, log used spare parts with automatic stock deduction and low-stock alerts, finalize repair invoices, and manage supported car models and team accounts.

---

## 1. Project information

| Item | Details |
|---|---|
| Project name | Car Service and Repair Management Web App (Toyoto Autocare Centre) |
| Course / Assignment | AMCS2194 Mini Project (September 2026) |
| Developers | Enrique Lim (25SMD08802), Jerome Lau Li Meng (25SMD01779), Lim Zi Liang (25SMD06048) |
| Programme & Group | Diploma in Information Technology (DIT) – DFTY2S2 |
| Tutor | Ellis Chieng |
| GitHub repository | https://github.com/Limzl1269/Car-Service-and-Repair-Management |
| Live website | Not applicable (local localhost deployment only) |
| Project version | 1.0 |

## 2. System requirements

| Software / component | Requirement |
|---|---|
| Operating system | Windows 10/11 or macOS |
| .NET SDK | .NET 11.0 SDK (verified on `11.0.100`) |
| Framework | ASP.NET Core MVC – `net11.0` |
| Database | SQLite (`carworkshop.db`, embedded; no separate database server required) |
| IDE / code editor | Visual Studio Code (with optional **C# Dev Kit** extension `ms-dotnettools.csdevkit`) |
| Web browser | Google Chrome, Microsoft Edge, or Safari |
| Webcam | Optional; used for live QR Code E-Pass scanning via `jsQR` (manual reference code check-in is also built in) |
| Internet connection | Required once for downloading the .NET SDK and restoring NuGet packages |
| Git | Optional; required only when cloning the repository using Git |

The project uses Entity Framework Core `11.0.0` with the SQLite provider (`Microsoft.EntityFrameworkCore.Sqlite`, `.Design`, `.Tools`), `QuestPDF` (`2026.9.2`, Community Licence), and `QRCoder` (`1.8.1`). NuGet dependencies are declared in `CarServiceAndRepairManagement.csproj` and restored with `dotnet restore`. Client-side libraries (`signalr.min.js`, `jsQR.min.js`, Bootstrap, jQuery Validation, and Effect Atlas) are bundled locally inside `wwwroot/lib/`.

## 3. Main system modules and functions

### Customer
- **Module 1 – Customer Management (Enrique Lim):** Register, sign in through the unified login page, update profile details and avatar images (JPG, PNG, or WebP up to 2 MB), safely delete accounts when no vehicle is inside the workshop, and add, view, edit, or remove Toyoto vehicles in **My garage** (with automatic plate normalization and soft-archiving for cars with past visits).
- **Module 2 – Service Appointment Management (Enrique Lim):** Book one of five fixed-price routine service packages for a valid future non-Sunday `dd/mm/yyyy` date and open bay slot finishing before 6:00 PM, view booking history, reschedule or cancel unstarted bookings with automatic refunds, and download A4 QuestPDF receipts.
- **Module 4 – Repair Appointment Management (Jerome Lau Li Meng):** Book fault repair inspections with a fixed RM 50.00 upfront diagnostic fee, review itemized spare parts, labor charges, and mechanic notes once invoiced, and settle the remaining balance online or at the counter.

### Staff
- **Module 3 – Inventory Management (Jerome Lau Li Meng):** Create, view, search, filter (by category or low-stock status), update, and delete workshop spare parts with unique uppercase SKUs, optimistic stock concurrency checks, automatic stock deduction when parts are logged on jobs, and foreign-key delete protection for parts used on past visits.
- **Module 4 – Repair Appointment Queue & Billing (Jerome Lau Li Meng):** Search and filter all workshop appointments, log replaced spare parts on checked-in jobs, enter labor costs and mechanic notes, finalize and lock repair invoices, and record counter payment collection.
- **Module 5 – Staff Management (Lim Zi Liang):** Monitor daily workshop metrics, open appointments, low-stock warnings, and timestamped activity logs on the Staff Dashboard; onboard new staff accounts; update own profile and avatar; and remove other staff accounts while strictly blocking self-deletion and preserving past audit logs.
- **Module 6 – Car Type Management (Lim Zi Liang):** Create, view, update, and delete the workshop's master list of supported Toyoto models with case-insensitive duplicate checks and delete protection when customer vehicles reference a model.

### Additional system functions (Unique Features)
- **Live Vehicle Status Tracker via SignalR (Enrique Lim):** Staff advance vehicles across seven workshop stages (`Booked`, `CheckedIn`, `Diagnosing`, `WaitingForParts`, `InProgress`, `ReadyForPickup`, `Completed`) with invoice and payment guards; `WorkshopHub` (`/hubs/workshop`) pushes live progress updates to customers and booking/low-stock toast alerts to staff without page reloads.
- **Workshop Loyalty and Rewards System (Jerome Lau Li Meng):** Automatically awards 1 loyalty point per RM 1.00 paid when a visit reaches `Completed`, lets customers redeem points in multiples of 100 (`100 points = RM 10.00 off`) during checkout or final balance settlement, and restores redeemed points automatically if an unstarted booking is cancelled.
- **QR Code Appointment E-Pass Check-In (Lim Zi Liang):** Generates a unique `TAC-XXXXXX` QR E-Pass on the customer dashboard and QuestPDF receipt (`QRCoder`), allowing counter staff to check arriving vehicles in immediately via webcam scan (`jsQR`) or manual code entry.

## 4. Project package / folder structure

The repository and submitted Source Code ZIP contain the `CarServiceAndRepairManagement` ASP.NET Core MVC project. Key folders and files include:

```text
CarServiceAndRepairManagement/
├── Controllers/                            9 MVC controllers (Home, Account, Garage, Booking,
│                                           Appointments, Staff, Workshop, Inventory, CarModels)
├── Data/                                   AppDbContext.cs (11 DbSets) and DbSeeder.cs
├── Hubs/                                   WorkshopHub.cs (SignalR real-time hub & helpers)
├── Models/                                 Entity models, workshop rules, and view models
├── Properties/                             Local launch settings (launchSettings.json)
├── Services/                               Passwords (PBKDF2), PdfService (QuestPDF + QRCoder),
│                                           LoyaltyService, ProfilePictures, Format, extensions
├── Views/                                  Razor views (.cshtml) and Shared layout/partials
├── wwwroot/                                Modular CSS, vanilla JS, bundled client libs,
│                                           and runtime avatar uploads (uploads/profiles/)
├── appsettings.json                        Default SQLite connection string configuration
├── appsettings.Development.json            Development logging and local settings
├── Program.cs                              Middleware pipeline, cookie auth & SignalR routing
├── CarServiceAndRepairManagement.csproj    Project and NuGet package definitions (.NET 11.0)
├── carworkshop.db                          Local SQLite database with sample demo records
└── README.md                               Project installation and testing guide
```

Do not publish real user personal information, private uploads, or production passwords in the source repository.

## 5. Download and prepare the application

1. Install the **.NET 11.0 SDK** from https://dotnet.microsoft.com/download. Confirm the installation by opening Terminal (macOS) or Command Prompt / PowerShell (Windows) and running:

   ```bash
   dotnet --version
   ```

   The returned SDK version should be `11.0.x` (tested on `11.0.100`).

2. Install **Visual Studio Code** from https://code.visualstudio.com/ *(recommended)*. Optionally install the **C# Dev Kit** (`ms-dotnettools.csdevkit`) extension for viewing or debugging C# files.

3. Clone the repository using Git:

   ```bash
   git clone [https://github.com/Limzl1269/Car-Service-and-Repair-Management.git](https://github.com/Limzl1269/Car-Service-and-Repair-Management.git)
   cd Car-Service-and-Repair-Management
   ```

   *(Alternatively, extract the submitted `SourceCode.zip` archive or click **Code > Download ZIP** on GitHub.)*

4. Open the project root folder and verify that `CarServiceAndRepairManagement.csproj` and `Program.cs` are directly inside it.

5. Open that folder in Visual Studio Code (**File > Open Folder...**) and open the integrated terminal (**Terminal > New Terminal**).

## 6. Database configuration and installation

### Step 1 – Configure and place the database

The supplied `appsettings.json` uses a local SQLite database file:

```json
{
  "ConnectionStrings": {
    "Default": "Data Source=carworkshop.db"
  }
}
```

If you downloaded the Database ZIP separately, extract `carworkshop.db` directly into the project root folder next to `Program.cs`. No separate database server (such as MySQL, XAMPP, or SQL Server) is required.

### Step 2 – Restore project dependencies

Run the following command inside the folder containing `CarServiceAndRepairManagement.csproj`:

```bash
dotnet restore
```

### Step 3 – Automatic schema initialization and startup seeding

On startup, `Program.cs` executes `DbSeeder.Seed(db)`, which calls `db.Database.EnsureCreated()`, verifies the `StagesReached` column on `Appointments` via SQLite `PRAGMA`, and runs internal self-checks (`LoyaltyService.SelfCheck()` and `Workshop.SelfCheck()`).

- If the submitted `carworkshop.db` is present, the application opens it directly with all existing demo accounts and records.
- If `carworkshop.db` is absent, the seeder creates all 11 tables automatically and populates 12 fictional Toyoto car models, 18 workshop spare parts, 5 fixed-price service packages, one default staff account, and one demo customer account.

> **Important:** Back up `carworkshop.db` before deleting or replacing it if you want to keep your test records.

### Step 4 – Run the application

Start the local web server from the project root terminal:

```bash
dotnet run
```

Wait until the terminal displays the local listening addresses, for example:

```text
Now listening on: https://localhost:xxxx
Now listening on: http://localhost:xxxx
```

Open the `https://localhost:xxxx` URL printed in the terminal in Google Chrome, Edge, or Safari. Keep the terminal running while using the application.

## 7. Built-in services and local simulation scope

All core and unique features run locally out of the box without requiring external API keys, email servers, or third-party payment credentials:

- **Real-time updates (`SignalR`):** Runs locally at `/hubs/workshop` using ASP.NET Core SignalR and the bundled `wwwroot/lib/signalr/signalr.min.js`.
- **Receipts & QR E-Pass (`QuestPDF` + `QRCoder` + `jsQR`):** Generated and decoded locally on the server and browser. Use `https://localhost` when testing webcam QR scanning so the browser allows camera permission.
- **Simulated payments:** Card, Online Banking, and Pay at Counter options are simulated locally for academic demonstration. The application does not connect to live bank payment gateways, SMS services, physical OBD diagnostic scanners, or external spare parts supplier APIs.

## 8. Login and demonstration accounts

All accounts sign in through the single unified login page (`/Account/Login`), which detects the user's role automatically and redirects Staff to `/Staff/Dashboard` and Customers to `/Appointments/Index`.

| Role | Demo email | Password | Availability |
|---|---|---|---|
| Staff | `staff@toyotoautocare.local` | `Staff123!` | Included in submitted `carworkshop.db` and auto-seeded on fresh startup |
| Customer | `customer123@gmail.com` | `Customer123` | Included in submitted `carworkshop.db` |
| Customer | `customer1234@gmail.com` | `Customer1234` | Included in submitted `carworkshop.db` |
| Customer (Fallback) | `customer@toyotoautocare.local` | `Customer123!` | Auto-seeded demo customer (owns Toyoto High-Lux `VKE 4821` with 250 welcome loyalty points) if starting from a fresh database |

These are disposable local demonstration accounts only, with passwords stored as salted PBKDF2 hashes in SQLite. Do not reuse them on a public production website.

## 9. Demonstration and system testing

Use the following workflow to verify every core module and unique feature:

1. **Public pages & theme toggle:** Open the Home page, inspect the services and supported Toyoto models, and switch between Light Mode and Dark Mode on the navigation bar.
2. **Customer Management (Module 1):** Sign in as a customer (`customer123@gmail.com`) or register a new account, update profile details or upload a JPG/PNG/WebP avatar (up to 2 MB), and add, edit, or remove a Toyoto vehicle in **My garage**.
3. **Service Appointment Management (Module 2):** Click **Book a service**, choose a vehicle and fixed-price package, pick a future non-Sunday `dd/mm/yyyy` date and open time slot, optionally apply loyalty points, and confirm checkout. Test **Move booking**, **Cancel booking**, and **Download booking PDF**.
4. **Inventory Management (Module 3):** Sign in as staff (`staff@toyotoautocare.local`) in a separate browser window or incognito tab. Open **Inventory**, search/filter parts, add and edit a spare part, and verify that deleting a part referenced on a past job is blocked.
5. **Repair Appointment Management & Loyalty System (Module 4 + Unique Feature):** As a customer, book a repair inspection (RM 50.00 upfront diagnostic fee). As staff, log spare parts on the job (confirming stock auto-deducts and fires a SignalR low-stock toast when stock reaches or drops below threshold), enter labor cost and mechanic notes, and click **Generate final invoice**. Back on the customer window, settle the remaining balance using loyalty points (`100 points = RM 10.00 off`) and confirm completion awards `1 point per RM 1.00 paid`.
6. **Staff Management & QR Code E-Pass Check-In (Module 5 + Unique Feature):** On the staff window, review the **Dashboard**, add and delete a test account in **Team** (confirming self-deletion is blocked on your own account), and open **Check-in** to scan a customer QR E-Pass via webcam or enter its `TAC-XXXXXX` reference code.
7. **Live Vehicle Status Tracker (Unique Feature):** Keep the customer booking details page open alongside the staff job page. Change the vehicle stage on the staff screen and verify the 7-stage progress bar updates live on the customer screen without reloading.
8. **Car Type Management (Module 6):** Open **Car types**, verify the case-insensitive duplicate guard (e.g., `toyoto` / `kamry`), add a new model and confirm it appears in the customer **My garage** dropdown, test deleting an in-use model (blocked), and delete the unused test model.
9. **Role-based access control:** Log out and confirm that staff routes (`/Staff/Dashboard`, `/Inventory`, `/CarModels`) reject unauthenticated and customer access.

## 10. Common problems and solutions

| Problem | Possible solution |
|---|---|
| `dotnet` command is not recognized or SDK version mismatch | Install the **.NET 11.0 SDK**, close and reopen VS Code / Terminal, and confirm with `dotnet --version`. |
| `dotnet restore` fails | Check your internet connection and verify the terminal is inside the folder containing `CarServiceAndRepairManagement.csproj`. |
| Port already in use on `dotnet run` | Stop any earlier `dotnet run` process (`Ctrl + C`) or run `dotnet run --urls "https://localhost:5051;http://localhost:5050"`. |
| Untrusted HTTPS certificate warning on localhost | Run `dotnet dev-certs https --trust` in the terminal, or click **Advanced > Proceed to localhost** in the browser. |
| `customer123@gmail.com` or `customer1234@gmail.com` fails to log in | Confirm the submitted `carworkshop.db` is placed directly next to `Program.cs` before running `dotnet run`, or sign in with the auto-seeded fallback `customer@toyotoautocare.local` (`Customer123!`). |
| Webcam QR scanner does not open | Open the site via `https://localhost`, allow browser camera permissions, or use the manual `TAC-XXXXXX` reference code input. |
| Live SignalR updates or low-stock toasts do not appear | Confirm both browser windows are signed in, verify the green `Live` badge appears on the Staff Dashboard, and disable any browser extension blocking local WebSockets. |
| Uploaded profile avatars return 404 or fail validation | Confirm uploads are `.jpg`, `.jpeg`, `.png`, or `.webp` at 2 MB or smaller and that the app has write permission to `wwwroot/uploads/profiles/`. |

## 11. Stop, restart and reset the application

- **To stop:** Log out in the browser and press `Ctrl + C` in the terminal running `dotnet run`.
- **To restart:** Run `dotnet run` again from the directory containing `CarServiceAndRepairManagement.csproj`.
- **Data persistence:** Records stay saved inside `carworkshop.db` after the server stops.
- **To reset demo data:** Stop the server first and back up `carworkshop.db` if needed. Replace `carworkshop.db` with a fresh copy from the Database ZIP to restore the submitted accounts, or delete `carworkshop.db` (along with any `.db-wal` / `.db-shm` files if present) and run `dotnet run` to generate a clean auto-seeded database.

## 12. Online deployment and security notes

This application is designed for local classroom demonstration. If published online in the future, host it on a `.NET 11.0`-compatible ASP.NET Core environment with HTTPS enforced and persistent storage for the SQLite file (or migrate the EF Core provider to a managed relational database).

Built-in security controls and deployment reminders:

- Passwords are stored as salted PBKDF2 hashes (`Services/Passwords.cs`), never in plain text.
- Global anti-forgery token validation (`AutoValidateAntiforgeryTokenAttribute`) protects all POST actions in `Program.cs`.
- Cookie authentication enforces `Customer` and `Staff` role authorization and validates active accounts on every request via `OnValidatePrincipal`.
- Before any public deployment, replace all local demo accounts, disable `Development` exception pages, configure HTTPS certificates, and back up the database and `wwwroot/uploads/profiles/` regularly.

## 13. Submission package and verification record

### Included submission files
- `Report.pdf` (Project Documentation, unzipped)
- `SourceCode.zip` (Complete ASP.NET Core MVC project, `.csproj`, and `README`)
- `Database.zip` (`carworkshop.db` SQLite database file)
- `Prototypes.zip` (Section 2.4 UI mockup screens)
- `Diagrams.zip` (DFDs, Flowcharts, UML Class Diagram, ERD, and Three-Tier Architecture diagrams)

### Installation verification record

| Item | Recorded Details |
|---|---|
| Test date | 11/12/2026 |
| Operating system tested | macOS / Windows 11 |
| .NET SDK version verified | `11.0.100` |
| Database verified | SQLite (`carworkshop.db`) |
| Result | Pass |
