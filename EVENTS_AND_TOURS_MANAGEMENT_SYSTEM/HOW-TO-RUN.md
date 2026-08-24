# How to run Scenery Events and Tours

This is the **real** system: a .NET 8 API (`LegacySummit.API`) plus static HTML (`LegacySummitFrontend`). You need both running at the same time.

---

## What you need on your computer

Install these **before** you start. Use the default options unless noted.

| Software | Why | Download |
|---|---|---|
| **.NET 8 SDK** | Builds and runs the API | https://dotnet.microsoft.com/download/dotnet/8.0 — pick **SDK 8.0.x** for Windows x64 |
| **MySQL 8** | Database | https://dev.mysql.com/downloads/installer/ — choose **Developer Default** or **Server only** |
| **Python 3** *or* **VS Code Live Server** | Serves the website pages | Python: https://www.python.org/downloads/ — tick **Add python.exe to PATH** |

Optional but easier:

- **MySQL Workbench** (comes with the MySQL installer) — create the database with a click
- **Visual Studio 2022 Community** with workload **ASP.NET and web development** — then you can press F5 instead of using the terminal
- **VS Code** + extension **Live Server**

Check they installed. Open **Command Prompt** or **PowerShell** and type:

```bat
dotnet --version
mysql --version
python --version
```

You want something like `8.0.xx`, a MySQL version, and `Python 3.x`.

If `dotnet` is not recognized: close the terminal, open a **new** one. If it still fails, reinstall the .NET 8 SDK and restart the PC.

---

## Step 1 — Create the MySQL database

### Option A: MySQL Workbench (easiest)

1. Open **MySQL Workbench**.
2. Click the local connection (password is whatever you set when you installed MySQL).
3. Open a new SQL tab and run:

```sql
CREATE DATABASE IF NOT EXISTS legacysummitdb
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;
```

4. Click the lightning bolt. You should see “1 row(s) affected” or “OK”.

### Option B: Command line

```bat
mysql -u root -p -e "CREATE DATABASE IF NOT EXISTS legacysummitdb CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;"
```

Type your MySQL root password when asked.

---

## Step 2 — Put your MySQL password into the API

Open this file in Notepad or VS Code:

`EVENTS_AND_TOURS_MANAGEMENT_SYSTEM\LegacySummit.API\appsettings.Development.json`

Find:

```json
"DefaultConnection": "Server=127.0.0.1;Port=3306;Database=legacysummitdb;User ID=root;Password=;SslMode=None;"
```

Change **only** `Password=` to your MySQL root password.

Examples:

- Password is `MySql123` → `Password=MySql123;`
- Password is empty (XAMPP default) → leave `Password=;` as it is

Do **not** remove the other settings. You need:

- `JwtSettings:Secret` — already filled, must stay at least 32 characters
- `Bootstrap:AdminSetupCode` — `LOCAL-SETUP-2026` (you type this once in the website)
- `Database:ApplyMigrationsOnStartup` — `true` so tables are created automatically

Save the file.

---

## Step 3 — Start the API (window 1)

Open **Command Prompt** or **PowerShell**.

```bat
cd path\to\EVENTS_AND_TOURS_MANAGEMENT_SYSTEM\LegacySummit.API
dotnet restore
dotnet run --launch-profile http
```

Replace `path\to\` with the real folder (for example `C:\Users\YourName\Downloads\EVENTS_AND_TOURS_MANAGEMENT_SYSTEM\LegacySummit.API`).

Wait until you see something like:

```text
Now listening on: http://localhost:5146
```

Leave this window **open**. Closing it stops the system.

### First-time check

In a browser open:

http://localhost:5146/swagger

You should see the API page with lists of endpoints.

http://localhost:5146/api/health

You should see `"status":"healthy"` and `"database":"connected"`.

If health says the database is unavailable, the connection string or MySQL password is wrong, or MySQL is not running. Start **MySQL80** in Windows Services.

---

## Step 4 — Start the website (window 2)

Open a **second** Command Prompt. Do not close the API window.

```bat
cd path\to\EVENTS_AND_TOURS_MANAGEMENT_SYSTEM\LegacySummitFrontend
python -m http.server 5500
```

You should see:

```text
Serving HTTP on :: port 5500
```

Leave this window open too.

Open the site:

**http://127.0.0.1:5500**

or

**http://localhost:5500**

You should see **Scenery Events and Tours** with two choices:

- Find events and manage tickets
- Open event operations

### Alternative: VS Code Live Server

1. Open the `LegacySummitFrontend` folder in VS Code.
2. Right-click `index.html` → **Open with Live Server**.
3. If it uses a port other than 5500, that is still OK on your PC (the API allows any `localhost` port in Development).

---

## Step 5 — Create the first administrator

1. Click **Open event operations**.
2. You should see **Initialize administration** (not the normal login), because the database is empty.
3. Fill in:

   - Full name — your name  
   - Username — e.g. `admin`  
   - Email — e.g. `admin@scenery.co.ls`  
   - Phone — optional  
   - Password — at least **10 characters**  
   - One-time setup code — `LOCAL-SETUP-2026`

4. Click **Create administrator**.

You are now signed in as **SystemAdmin**.

After this, the setup form never appears again. Next time use **Sign in** with the username and password you just created.

---

## What to do after you are in

### As admin

- **Events** → **Create event** → add ticket types, a payment method (bank transfer is fine), and an approver role (Finance) → **Publish to client portal**
- **Users & roles** → add a Finance user and a Check-in staff user
- **Payments & approvals** — this is where you approve guest payment proof
- **Check-in** — scan or type a ticket number

### As a guest (second browser or Incognito)

1. Go back to http://127.0.0.1:5500
2. **Find events and manage tickets**
3. **Create account** (password at least 10 characters)
4. Open the published event → **Request ticket**
5. Pay outside the system (real bank / EcoCash / M-Pesa)
6. Upload the proof (JPG, PNG or PDF, max 5 MB) using the payment reference shown
7. Switch to the admin/finance user and **Approve**
8. Guest opens **My tickets** and sees the QR ticket

---

## Visual Studio 2022 instead of the terminal

1. Open `LegacySummit.API\LegacySummit.API.sln`.
2. At the top, choose the profile **http** (not https / IIS Express).
3. Press **F5**.
4. Swagger should open on port **5146**.
5. Still start the frontend separately (Step 4). Visual Studio only runs the API.

If F5 uses https and the browser complains about a certificate, switch the profile to **http**.

---

## Two windows, always

| Window | Command | Address |
|---|---|---|
| 1 — API | `dotnet run --launch-profile http` inside `LegacySummit.API` | http://localhost:5146 |
| 2 — Website | `python -m http.server 5500` inside `LegacySummitFrontend` | http://127.0.0.1:5500 |

The website talks to the API at `http://localhost:5146/api`. If the API is not running, every button will say the service is unreachable.

---

## Common errors

**`Connection string 'DefaultConnection' not found`**  
You are not using `appsettings.Development.json`, or you started in Production mode. Use `--launch-profile http` so `ASPNETCORE_ENVIRONMENT=Development`.

**`JwtSettings:Secret is required` / `must contain at least 32 characters`**  
The Development settings file is missing or the secret is too short.

**`The data service is temporarily unavailable`**  
MySQL is not running, wrong password, or database `legacysummitdb` does not exist.

**Website says “service is currently unreachable”**  
API window is closed, or it is not on port 5146.

**Login works then kicks you back to login**  
Hard-refresh (Ctrl+F5). The site stores the session in the browser. Do not mix `localhost` and `127.0.0.1` in the same visit — pick one and stay on it.

**CORS / blocked by browser**  
Open the site as `http://localhost:5500` or `http://127.0.0.1:5500`, not as a `file:///...` path. Never double-click the HTML file.

**Port 5500 already in use**  
Use another port: `python -m http.server 5501` and open that URL. The API allows any localhost port.

**Port 5146 already in use**  
Something else is using it. Close the other `dotnet` window, or change `applicationUrl` in `Properties\launchSettings.json`.

**Setup form never appears, and you have no password**  
An admin already exists in MySQL. Either log in with that account, or in Workbench run `DELETE FROM Users;` (this wipes all users) and refresh the login page.

**Tables missing / old schema**  
`ApplyMigrationsOnStartup` must be `true` the first time. After a successful start you can leave it true for local use.

---

## Ports cheat sheet

- API: **5146**
- Website: **5500**
- MySQL: **3306**
- First-admin code: **LOCAL-SETUP-2026**

---

## What I cannot start in Arena

This Arena machine cannot download the .NET SDK or MySQL. Here you only get the **preview** (same screens, in-memory data, demo accounts). On your PC, follow the steps above for the real API and database.
