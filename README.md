# 🏖️ Vacanture - Resort Booking System

A modern full-stack web application for booking resort accommodations. Built with Angular and .NET, Vacanture provides a seamless experience for customers to discover and book resorts, while giving administrators powerful tools to manage properties and reservations.

## 📖 Overview

Vacanture is a resort booking platform that connects travelers with vacation destinations. Customers can browse available resorts, check availability, make reservations, and share reviews. Resort administrators can manage properties, track bookings, and monitor customer feedback.

## ✨ Key Features

### For Customers
- 🔍 Browse and search available resorts
- 📅 Book resorts with real-time availability checking
- 💳 Secure booking with automated pricing calculation
- ⭐ Write and view resort reviews
- 📋 Manage personal bookings and reservations
- 🔐 Secure account registration and login

### For Administrators
- 🏨 Add, edit, and remove resort listings
- 📊 View and manage all bookings across the platform
- 👥 Monitor customer reviews and feedback
- 📈 Track resort capacity and availability
- 🛡️ Protected admin dashboard with role-based access

## 🛠️ Technology Stack

**Backend:**
- .NET 10 Web API
- Entity Framework Core
- SQL Server
- JWT Authentication

**Frontend:**
- Angular 15
- Bootstrap 5
- TypeScript
- RxJS

**Security:**
- BCrypt password hashing
- JWT token-based authentication
- Role-based authorization (Admin/Customer)

## 🚀 Getting Started

### Prerequisites
- Node.js (v16 or higher)
- .NET SDK 10.0
- SQL Server or SQL Server Express
- Visual Studio Code or Visual Studio (recommended)

### Installation

1. **Clone the repository**
   ```bash
   git clone <repository-url>
   cd vacanture
   ```

2. **Setup Backend**
   ```bash
   cd dotnetapp
   dotnet restore
   dotnet ef database update
   dotnet run
   ```
   Backend will run on `http://localhost:8080`

3. **Setup Frontend**
   ```bash
   cd angularapp
   npm install
   npm start
   ```
   Frontend will run on `http://localhost:8081`

4. **Configure Application**
   - Update `appsettings.json` with your database connection string
   - Set JWT secret key for authentication
   - Configure CORS allowed origins

### Default Access
- **Admin Login:** Create via database or registration
- **Customer Login:** Register through the app

## 📱 Application Flow

1. **Registration/Login** - Users create accounts or sign in
2. **Browse Resorts** - View available vacation properties
3. **Select & Book** - Choose dates and make reservations
4. **Payment Simulation** - Complete booking process
5. **Manage Bookings** - View, modify, or cancel reservations
6. **Leave Reviews** - Share experiences with other travelers

## 🏗️ Project Structure

```
vacanture/
├── angularapp/          # Angular frontend application
│   ├── src/
│   │   ├── app/
│   │   │   ├── components/    # UI components
│   │   │   ├── services/      # API services
│   │   │   ├── models/        # TypeScript interfaces
│   │   │   └── auth.guard.ts  # Route protection
│   └── package.json
│
├── dotnetapp/           # .NET backend API
│   ├── Controllers/     # API endpoints
│   ├── Services/        # Business logic
│   ├── Models/          # Database entities
│   ├── Dtos/            # Data transfer objects
│   ├── Data/            # Database context
│   └── Program.cs       # Application startup
│
└── README.md
```

## 🎯 Core Functionality

### Booking System
- Real-time availability checking
- Automatic capacity management
- Conflict detection for overlapping bookings
- Dynamic price calculation based on duration and occupancy
- Booking status tracking (Confirmed/Cancelled)

### Security Features
- Encrypted password storage
- Secure JWT token authentication
- Protected API endpoints
- Role-based access control
- Session management

### Data Management
- SQL Server database with Entity Framework
- Transaction support for booking operations
- Relationship management (Users, Resorts, Bookings, Reviews)
- Automated capacity updates

## 🔌 API Endpoints

**Authentication**
- `POST /api/v1/Users/register` - Register new user
- `POST /api/v1/Users/login` - User login

**Resorts**
- `GET /api/v1/Resorts` - List all resorts
- `POST /api/v1/Resorts` - Create resort (Admin)
- `PUT /api/v1/Resorts/{id}` - Update resort (Admin)
- `DELETE /api/v1/Resorts/{id}` - Delete resort (Admin)

**Bookings**
- `GET /api/v1/Bookings` - List all bookings
- `POST /api/v1/Bookings` - Create booking (Customer)
- `PUT /api/v1/Bookings/{id}/status` - Update status
- `DELETE /api/v1/Bookings/{id}` - Cancel booking

**Reviews**
- `GET /api/v1/Reviews` - List all reviews
- `POST /api/v1/Reviews` - Create review (Customer)

## 🧪 Testing the Application

1. Register a new customer account
2. Login and browse available resorts
3. Select a resort and choose booking dates
4. Complete the booking process
5. View your bookings in the customer dashboard
6. Leave a review for your experience

## 📝 Environment Configuration

**Development:**
- Frontend: `http://localhost:8081`
- Backend: `http://localhost:8080`
- Database: Local SQL Server

**Production:**
- Configure environment variables for sensitive data
- Update CORS settings for production domain
- Use secure connection strings
- Enable HTTPS

## 🤝 Contributing

This is a portfolio project demonstrating full-stack development skills. Suggestions and feedback are welcome!

## 📄 License

This project is created for educational and portfolio purposes.

## 🌟 Highlights

- **Secure Authentication:** Industry-standard JWT with BCrypt encryption
- **Real-time Validation:** Prevents booking conflicts and capacity issues
- **Responsive Design:** Mobile-friendly interface with Bootstrap
- **Role-Based Access:** Separate experiences for customers and administrators
- **Transaction Safety:** Database transactions ensure data consistency
- **API Documentation:** Integrated Swagger/OpenAPI documentation

---

**Built with ❤️ using Angular, .NET, and SQL Server**
