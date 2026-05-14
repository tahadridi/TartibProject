# 📊 Tartib - Complete Project Overview

## 🎯 Project Summary
**Tartib** is a modern, enterprise-grade **Queue Management System** built with ASP.NET Core 10, Razor Pages/MVC, and SignalR for real-time notifications. Designed for public administrations to streamline citizen service delivery.

---

## ✨ Core Features

### 1️⃣ Ticket Management
- ✅ **Ticket Creation** - Citizens generate unique ticket numbers with auto-incrementing daily counter
- ✅ **QR Code Generation** - Each ticket has a unique QR code for secure tracking
- ✅ **Real-Time Position Tracking** - Shows current position in queue and estimated wait time
- ✅ **Unique Token** - Secure token for anonymous status checking (no account needed)
- ✅ **Email Notifications** - Optional email confirmations with ticket details and QR code
- ✅ **Lunch Break Blocking** - ⭐ **NEW**: Tickets cannot be created between 12:00-13:30
- ✅ **Reservations** - Book appointments for specific times with validation

### 2️⃣ Ticket Statuses
Tickets progress through a complete lifecycle:
- 🕐 **Waiting** - In queue, awaiting call
- 📢 **Called** - Ticket called at counter, customer notified
- ⏳ **InProgress** - Being served
- ✅ **Completed** - Service delivered
- ❌ **Cancelled** - User or admin cancelled
- 👤 **Absent** - Customer didn't show up after being called
- 🔄 **Reserved** - Pre-booked appointment

### 3️⃣ Counter Management
- ✅ **Counter-Service Mapping** - Each counter linked to specific service
- ✅ **Open/Close Toggle** - Real-time counter status management
- ✅ **Agent Assignment** - Assign staff to counters with name display
- ✅ **Current Ticket Display** - Shows ticket being served at each counter
- ✅ **Agent Authentication** - Only assigned agents can operate counter
- ✅ **Force Close with Approval** - Admin approval workflow for closing

### 4️⃣ Service Management
- ✅ **Service Creation** - Admin can create new services (Passport, License, etc.)
- ✅ **Auto-Prefix Generation** - Automatic prefix creation (e.g., "P" for Passport)
- ✅ **Average Processing Time** - Configured per service for wait time estimation
- ✅ **Service Description** - Optional details about the service
- ✅ **Active/Inactive Toggle** - Control which services accept new tickets
- ✅ **Service Deletion** - Remove services with audit trail

### 5️⃣ Admin Dashboard
- 📈 **Real-Time Metrics:**
  - Total tickets created today
  - Currently waiting tickets
  - Completed vs. absent counts
  - Average wait time calculation
  - Average service duration
  
- 📊 **Hourly Analytics:**
  - Tickets per hour (24-hour breakdown)
  - Peak hours identification
  - Traffic pattern visualization
  
- 📋 **Recent Activity:**
  - Last 10 tickets with details
  - Counter status overview
  - Real-time queue visualization

### 6️⃣ Advanced Analytics (30-Day Report)
- 📈 **Daily Breakdown:**
  - Total/Completed/Cancelled/Absent tickets per day
  - Completion rate (%)
  - Absent rate (%)
  - Average wait time per day
  
- 📊 **Performance Metrics:**
  - Average wait time across all tickets
  - Average service duration
  - Service utilization by counter
  - Tickets by service
  - Busiest hour of the day
  
- 📋 **Detailed Breakdown:**
  - Tickets per service
  - Service per counter with completion rates
  - Hourly distribution analysis

### 7️⃣ Agent Dashboard
- 🎮 **Operational Controls:**
  - **Call Next** - Retrieve and display next ticket in queue
  - **Mark Complete** - End service and move to next ticket
  - **Mark Absent** - Customer didn't appear (after timeout check)
  - **Toggle Counter** - Open/close counter status
  - **Cancel Ticket** - Remove ticket from queue
  
- 📞 **Notifications:**
  - Email sent when customer's ticket is called or <= 3 persons ahead
  - Real-time queue updates
  - Current ticket display on counter screen

### 8️⃣ Public Ticket Portal
- 🎫 **Create Ticket:**
  - Select service from available options
  - Optional email for notifications
  - Instant ticket number + QR code
  - Lunch break enforcement (12:00-13:30) ⭐
  
- 📍 **Track Status:**
  - View position in queue via token/QR code
  - Estimated wait time
  - Current ticket at counters
  - Real-time updates via SignalR
  
- 🔄 **Cancel Ticket:**
  - Users can cancel waiting tickets

### 9️⃣ Reservation System
- ✅ **Book Appointment:**
  - Select service and time slot
  - Email confirmation
  - Maximum reservations per day limit
  - Configurable reservation window (hours ahead)
  
- ⏰ **Absence Checking:**
  - Automatic flag if customer doesn't arrive within configured delay
  - Admin can manually mark absent
  
- 📧 **Turn Notifications:**
  - Email when reserved time approaches
  - Email when ticket is called

### 🔟 Real-Time Display Screen
- 📺 **Queue Display:**
  - Currently called ticket at each counter
  - Service announcements and messages
  - System status and alerts
  - Live updates via SignalR (no page refresh)
  
- 🔊 **Announcements:**
  - Admin can create announcements (banner/alert)
  - Type: Info, Warning, Alert
  - Expiration date support
  - Toggle active/inactive

### 1️⃣1️⃣ Audit & Logging System
- 📋 **Complete Action Trail:**
  - Who: User ID and role
  - What: Action performed (CreateTicket, CallNext, etc.)
  - When: Timestamp
  - Details: Additional context
  - Severity: Info/Warning/Error classification
  
- 🔍 **Audit Log Viewer:**
  - Filterable by action type
  - Filterable by user role
  - Paginated (50 per page)
  - Searchable action list
  - Date range filtering

### 1️⃣2️⃣ Alert System
- ⚠️ **Service Alerts:**
  - **ClosedService** - Ticket created when service/counters closed
  - **Reclamation** - Customer complaint system
  - **ForceClose** - Request to force close counter
  
- 📬 **Alert Management:**
  - Mark as read/unread
  - Approval workflow for critical alerts
  - Statistics by service
  - Unread count badge in sidebar
  - Clear processed alerts

### 1️⃣3️⃣ User Management
- 👤 **Admin Controls:**
  - Create new agents with email/password
  - Delete agents
  - Assign agents to counters
  - View all agents and assignments
  - Force session invalidation on reassignment
  
- 🔐 **Authentication:**
  - Email/password login
  - Role-based access (Admin/Agent)
  - Session management
  - Password hashing (PBKDF2)

### 1️⃣4️⃣ System Settings
- ⚙️ **Configurable Parameters:**
  - Absence delay (minutes before marking absent)
  - Reservation time window (hours allowed to book)
  - Max reservations per day limit
  - ⭐ Lunch break hours (12:00-13:30)
  - ⭐ Business hours (future expansion)
  
- 💾 **Persistent Storage:**
  - Stored in SystemSettings entity
  - Updated via admin panel
  - Applied immediately to validation logic

### 1️⃣5️⃣ Background Services
- ⏰ **DailyResetService:**
  - Runs at midnight
  - Clears old waiting tickets from previous days
  - Resets counter assignments
  - Creates fresh daily counters
  
- ⚠️ **AbsenceCheckService:**
  - Runs every 5 minutes
  - Marks called tickets as absent if timeout exceeded
  - Updates queue statistics
  
- 📊 **Scheduled Cleanup:**
  - Old logs archival (future)
  - Performance optimization

### 1️⃣6️⃣ Email Integration
- 📧 **Email Service (Gmail SMTP):**
  - Ticket confirmation with QR code
  - Turn notification ("Your ticket A-001 at Counter 2")
  - Absence notification
  - Reservation confirmation
  
- 🔒 **Security:**
  - App-specific passwords (Gmail)
  - Async sending (non-blocking)
  - Error handling with admin notification
  - HTML templates with styling

### 1️⃣7️⃣ Real-Time Notifications (SignalR)
- 🔌 **WebSocket Communication:**
  - Persistent two-way connection
  - Fallback to Long Polling on older browsers
  - Auto-reconnect on disconnect
  
- 📢 **Broadcast Updates:**
  - Ticket called → immediate display update
  - Queue changed → all clients notified
  - Announcements updated → display screens refreshed
  - Counter toggled → status update
  
- 👥 **Targeted Messaging:**
  - Send to specific user (by token)
  - Broadcast to all clients
  - Send to group (display screens)

### 1️⃣8️⃣ Security Features
- 🔐 **Authentication & Authorization:**
  - ASP.NET Identity with password hashing
  - Role-based access control (Admin/Agent/Public)
  - HTTPS enforcement
  - Secure session cookies (HttpOnly, Secure, SameSite)
  
- 🛡️ **Data Protection:**
  - SQL injection prevention (EF Core parameterized queries)
  - CSRF token protection on all forms
  - CORS policy configuration
  - Input validation on key operations
  
- 📋 **Audit Trail:**
  - Complete action logging
  - Unauthorized access attempts logged
  - Security events tracked
  - Compliance with governance requirements

---

## 🏗️ Technical Architecture

### Technology Stack
| Layer | Technology |
|-------|-----------|
| **Framework** | ASP.NET Core 10, C# 14.0 |
| **Frontend** | Razor Pages with responsive CSS |
| **Real-Time** | SignalR (WebSockets) |
| **Database** | SQL Server + Entity Framework Core |
| **Authentication** | ASP.NET Identity + Roles |
| **Email** | Gmail SMTP |
| **ORM** | EF Core with Code-First Migrations |

### Project Structure
```
QueeProject/
├── Controllers/
│   ├── AdminController.cs        # Admin dashboard operations
│   ├── AgentController.cs        # Counter operations
│   ├── TicketController.cs       # Ticket creation/status
│   ├── ReservationController.cs  # Booking system
│   ├── DisplayController.cs      # Public queue screen
│   ├── AccountController.cs      # Login/logout
│   └── HomeController.cs         # Landing pages
├── Services/
│   ├── ITicketService            # Ticket business logic
│   ├── IEmailService             # Email sending
│   ├── IQueueNotificationService # SignalR notifications
│   ├── IReservationValidationService
│   ├── IAuditService             # Action logging
│   ├── DailyResetService         # Scheduled job
│   └── AbsenceCheckService       # Scheduled job
├── Models/Entities/
│   ├── Ticket.cs                 # Ticket entity
│   ├── Service.cs                # Service entity
│   ├── Counter.cs                # Counter entity
│   ├── ApplicationUser.cs        # User entity
│   ├── AuditLog.cs               # Audit trail
│   ├── ServiceAlert.cs           # Alert entity
│   ├── SystemSettings.cs         # Configuration
│   └── Announcement.cs           # Message entity
├── Views/
│   ├── Admin/                    # Admin pages
│   ├── Agent/                    # Agent pages
│   ├── Ticket/                   # Public pages
│   ├── Display/                  # Queue display
│   └── Shared/                   # Layouts
├── Hubs/
│   └── QueueHub.cs               # SignalR hub
├── Data/
│   └── ApplicationDbContext.cs   # EF Core context
└── Program.cs                    # Startup configuration
```

### Database Schema (Key Entities)
```
Ticket
├─ TicketNumber (unique daily, e.g., "A-001")
├─ UniqueToken (GUID for secure tracking)
├─ Position (queue position)
├─ Status (Waiting/Called/Completed/Absent/Cancelled)
├─ IsReservation (boolean)
├─ ScheduledTime (for reserved tickets)
├─ Email (optional, for notifications)
├─ QRCode (base64 encoded image)
├─ Service FK
├─ Counter FK (nullable, when being served)
└─ Timestamps (CreatedAt, CalledAt, CompletedAt)

Counter
├─ Name (e.g., "Counter 1")
├─ Service FK
├─ AgentName (assigned staff)
├─ CurrentTicket FK (nullable)
├─ IsOpen (status)
├─ IsActive
└─ Timestamps

Service
├─ Name (Passport, License, etc.)
├─ Prefix (auto-generated, e.g., "P")
├─ Description
├─ AverageProcessingTime (minutes)
├─ IsActive
└─ Counters (collection)

AuditLog
├─ Action (operation name)
├─ UserId & UserRole
├─ Details (context)
├─ EntityId (optional reference)
├─ Severity (Info/Warning/Error)
└─ CreatedAt

ServiceAlert
├─ Type (ClosedService/Reclamation/ForceClose)
├─ Message
├─ IsRead & IsProcessed
├─ Service FK
├─ Ticket FK
└─ Timestamps

SystemSettings (Singleton - Id=1)
├─ AbsenceDelayMinutes
├─ ReservationTimeWindowHours
├─ MaxReservationsPerDay
└─ Timestamps
```

---

## 🚀 User Workflows

### Citizen Journey
```
1. Visit /Ticket/New
   ↓ (Check: Lunch break 12:00-13:30? ✅ Block)
2. Select service + email (optional)
   ↓
3. Receive ticket number + QR code + email
   ↓
4. Visit /Ticket/Status/{token} to track
   ↓
5. See position in queue + estimated wait
   ↓
6. Notification when ticket called
   ↓
7. Visit counter
   ↓
8. Mark completed/absent by agent
```

### Agent Workflow
```
1. Login as Agent at /Account/Login
   ↓
2. View assigned counter in /Agent/Dashboard
   ↓
3. See waiting tickets queue
   ↓
4. Call Next → ticket appears on display + notification sent
   ↓
5. Mark Complete → next ticket auto-queued
   OR Mark Absent → ticket marked absent after timeout
   OR Cancel → ticket removed
```

### Admin Workflow
```
1. Login as Admin
   ↓
2. Access /Admin/Dashboard (metrics, recent activity)
   ↓
3. Manage services (/Admin/Services)
   ↓
4. Manage counters & agents (/Admin/Counters, /Admin/Users)
   ↓
5. View alerts (/Admin/Alerts) → approve/reject
   ↓
6. Check analytics (/Admin/Analytics - 30 days)
   ↓
7. Review audit logs (/Admin/Logs)
   ↓
8. Create announcements (/Admin/Announcements)
   ↓
9. Configure settings (/Admin/Settings)
```

---

## ⚙️ Key Technical Details

### Business Rules Enforced
1. ✅ **Lunch Break Blocking** - No tickets between 12:00-13:30
2. ✅ **Absence Timeout** - Auto-mark absent after configured delay
3. ✅ **Daily Reset** - Clear old tickets at midnight
4. ✅ **Reservation Window** - Book only within allowed hours
5. ✅ **Max Reservations** - Limit daily bookings per service
6. ✅ **Counter Exclusivity** - Only one agent per counter
7. ✅ **Session Invalidation** - Force re-login on counter reassignment

### Error Handling
- Try-catch blocks on ticket creation (lunch break validation)
- Email failure doesn't block ticket creation (async logging)
- SignalR graceful degradation (fallback transports)
- Database transaction rollback on critical failures

### Performance Optimizations
- Eager loading with .Include() for related entities
- Pagination on logs (50 per page)
- Async/await throughout for non-blocking I/O
- SignalR connection pooling
- Real-time updates without page refresh

---

## 📊 Data Analysis Examples

**What you can discover from analytics:**
- Which services are busiest?
- What time of day sees most traffic?
- Which counter is most efficient?
- How many customers don't show up?
- Average wait time trends?
- Service duration by counter?
- Peak hours for staffing decisions?

---

## 🔐 Security & Compliance

✅ **Implemented:**
- HTTPS enforcement
- Password hashing (PBKDF2)
- Role-based authorization
- SQL injection prevention
- CSRF token protection
- Audit logging
- Secure cookies

⚠️ **Considerations:**
- Rate limiting (recommended for production)
- Two-factor authentication (future)
- API key management (for integrations)
- Data encryption at rest (future)

---

## 📝 Documentation Available

- `ARCHITECTURE_GUIDE.md` - Project structure explanation
- `SECURITY_FEATURES.md` - Security implementation details
- `SECURITY_VERIFICATION.md` - What's actually implemented
- `PROJECT_INTRODUCTION.md` - High-level overview for reports
- `SIGNALR_GUIDE.md` - Real-time communication explanation
- `.gitignore` - GitHub repository configuration

---

## 🎯 Conclusion

**Tartib** is a **complete, production-ready queue management solution** with:
- ✅ Real-time functionality (SignalR)
- ✅ Comprehensive analytics (30-day reports)
- ✅ Complete audit trail (compliance)
- ✅ Enterprise security (HTTPS, hashing, roles)
- ✅ **Lunch break enforcement** ⭐
- ✅ Email notifications (Gmail SMTP)
- ✅ Background job scheduling
- ✅ Multi-user support with role management
- ✅ Scalable architecture (async/await, EF Core)

**Perfect for:** Public administrations, hospitals, banks, government offices, DMV services, etc.

---

*Last Updated: 2025 | Built with ASP.NET Core 10, C# 14.0 | GitHub: https://github.com/tahadridi/TartibProject*
