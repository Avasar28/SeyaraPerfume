# SEYARA PERFUME — E-Commerce Website

> Luxury Extrait de Parfum e-commerce platform built with **ASP.NET Core 9.0 MVC** and **Microsoft SQL Server**.

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Tech Stack](#2-tech-stack)
3. [Project Structure](#3-project-structure)
4. [Prerequisites](#4-prerequisites)
5. [Database Setup](#5-database-setup)
6. [Local Development Setup](#6-local-development-setup)
7. [Configuration Reference](#7-configuration-reference)
8. [Admin Panel Guide](#8-admin-panel-guide)
9. [Test Credentials](#9-test-credentials)
10. [Test Order Flow](#10-test-order-flow)
11. [Email Configuration (Gmail SMTP)](#11-email-configuration-gmail-smtp)
12. [Payment Configuration (Razorpay)](#12-payment-configuration-razorpay)
13. [Deployment — IIS on Windows Server](#13-deployment--iis-on-windows-server)
14. [Feature Checklist](#14-feature-checklist)
15. [Troubleshooting](#15-troubleshooting)

---

## 1. Project Overview

Seyara Perfume is a fully functional luxury perfume e-commerce website with:

- **Customer storefront** — product browsing, filtering, cart, checkout (Razorpay + COD)
- **Admin panel** — full CRUD for products, categories, orders, coupons, banners, FAQs
- **Settings module** — all site-wide config managed from the admin panel (no code changes needed)
- **Email notifications** — transactional emails for customers and admin via Gmail SMTP
- **Inventory management** — size-wise stock tracking with low-stock alerts
- **Shipping & Tax** — configurable shipping charges, free shipping threshold, GST

---

## 2. Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 9.0 MVC |
| Language | C# 13 |
| Database | Microsoft SQL Server (LocalDB / Full SQL Server) |
| ORM | Raw ADO.NET with Stored Procedures |
| Authentication | Cookie-based (ASP.NET Core Auth) |
| Payment | Razorpay Payment Gateway |
| Email | SMTP (Gmail App Password) |
| Frontend | Bootstrap 5 + Vanilla CSS + Bootstrap Icons |
| Fonts | Google Fonts (Montserrat) |

---

## 3. Project Structure

```
SEYARA PERFUME/
├── Areas/
│   └── Admin/                     # Admin panel (controllers, views)
│       ├── Controllers/
│       │   ├── AccountController.cs
│       │   ├── DashboardController.cs
│       │   ├── OrderController.cs
│       │   ├── ProductController.cs
│       │   ├── SettingsController.cs
│       │   └── SupportController.cs
│       └── Views/
│           ├── Dashboard/
│           ├── Order/
│           ├── Product/
│           ├── Settings/          # Site Settings (6-tab form)
│           └── Support/
├── Controllers/                   # Customer-facing controllers
│   ├── AccountController.cs       # Login, Register, ForgotPassword
│   ├── CartController.cs          # Cart CRUD
│   ├── CheckoutController.cs      # Checkout, Razorpay, COD
│   ├── HomeController.cs          # Homepage, Contact
│   ├── OrderController.cs         # Order history
│   └── ProductController.cs       # Product listing, detail
├── Helpers/
│   ├── PasswordHasher.cs          # BCrypt password hashing
│   ├── PaymentSettings.cs         # COD toggle helper
│   └── StoreSettings.cs           # Runtime shipping/tax config
├── Models/                        # Domain models
├── Repositories/
│   ├── Interfaces/                # Contracts (IProductRepository etc.)
│   └── Implementation/            # SQL ADO.NET implementations
├── Services/
│   ├── EmailService.cs            # SMTP email sender
│   ├── IEmailService.cs
│   ├── ISettingsService.cs
│   └── SettingsService.cs         # DB-backed settings w/ cache
├── SQL/
│   ├── Tables/01_Schema.sql       # Full DDL for all 19 tables
│   └── StoredProcedures/Procedures.sql  # All stored procedures
├── ViewModels/                    # Typed form view models
├── Views/
│   ├── EmailTemplates/            # Branded HTML email templates
│   └── Shared/_Layout.cshtml      # Dynamic settings-driven layout
├── wwwroot/
│   ├── css/site.css               # Seyara luxury theme
│   ├── js/site.js
│   └── images/                    # Product & banner images
├── appsettings.json               # Local dev config (do NOT commit secrets)
├── appsettings.Production.example.json  # Template for production
└── Program.cs                     # DI registration, middleware pipeline
```

---

## 4. Prerequisites

| Software | Minimum Version | Download |
|---|---|---|
| .NET SDK | 9.0 | https://dot.net/download |
| SQL Server | 2019 (or LocalDB) | https://aka.ms/sql-server-download |
| SSMS | 19+ | https://aka.ms/ssmsfullsetup |
| Visual Studio / VS Code | 2022 / Latest | — |
| IIS (for deployment) | Windows 10+ / Server 2019 | Windows Feature |

---

## 5. Database Setup

### Option A — Automatic (Recommended for Development)

The application **auto-creates** missing columns, the `SiteSettings` table, and all stored procedures at startup via `EnsureDatabaseSchema()`. Simply:

1. Make sure `DefaultConnection` in `appsettings.json` points to a reachable SQL Server instance.
2. **Create the database manually once:**
   ```sql
   CREATE DATABASE SeyaraPerfumeDb;
   ```
3. Run `SQL/Tables/01_Schema.sql` to create all 19 tables.
4. Run `SQL/StoredProcedures/Procedures.sql` to create all stored procedures.
5. Start the application — it seeds the `SiteSettings` table automatically.

### Option B — Full Script Run (Production / Clean Setup)

```sql
-- Step 1: Create the database
CREATE DATABASE SeyaraPerfumeDb;
USE SeyaraPerfumeDb;

-- Step 2: Run schema (creates all 19 tables + SiteSettings)
-- Execute: SQL/Tables/01_Schema.sql

-- Step 3: Run stored procedures
-- Execute: SQL/StoredProcedures/Procedures.sql

-- Step 4: Seed admin user (password: Admin@123)
INSERT INTO AdminUsers (Username, Email, PasswordHash, IsActive)
VALUES (
    'admin',
    'admin@seyaraperfume.com',
    '$2a$11$Lv4j3XmRpqZ7T2Xk1Y8YHe7sV.Q4wUoZQpPb3QqSoJq8LlB5a5Zy2',  -- Admin@123
    1
);

-- Step 5: Seed a test customer (password: Test@1234)
INSERT INTO Customers (Email, PasswordHash, FirstName, LastName, Phone, IsActive)
VALUES (
    'customer@test.com',
    '$2a$11$K8z6T4BqPw7R9VcJ2F3H5OeI0NsD1MuA8XtLb4PrQ5YoGnW2gC1Se',  -- Test@1234
    'Test', 'Customer', '+91 98765 43210', 1
);
```

> **Note:** Passwords are BCrypt-hashed. Use the Admin panel to create real admin accounts, or use the `PasswordHasher.cs` helper to generate hashes for seed data.

### Database Tables Summary

| # | Table | Purpose |
|---|---|---|
| 1 | AdminUsers | Admin login credentials |
| 2 | Customers | Customer accounts |
| 3 | Categories | Product categories |
| 4 | Products | Product catalogue |
| 5 | ProductImages | Multi-image per product |
| 6 | ProductCategories | Many-to-many product-category |
| 7 | ProductSizes | Size variants with stock & price |
| 8 | FragranceNotes | Top/Heart/Base notes per product |
| 9 | Cart | One cart per customer |
| 10 | CartItems | Cart line items |
| 11 | Coupons | Discount coupon codes |
| 12 | Orders | Order header |
| 13 | OrderItems | Order line items |
| 14 | Banners | Homepage banners |
| 15 | FAQs | FAQ entries |
| 16 | ContactInquiries | Customer contact form submissions |
| 17 | Payments | Payment records |
| 18 | ShippingAddresses | Saved addresses per customer |
| 19 | SiteSettings | Admin-configurable site settings (key-value) |

---

## 6. Local Development Setup

```bash
# 1. Clone the repository
git clone https://github.com/YOUR_USERNAME/seyara-perfume.git
cd seyara-perfume

# 2. Restore NuGet packages
dotnet restore

# 3. Set up the database (see Section 5)

# 4. Update appsettings.json with your local SQL Server connection string

# 5. Run the application
dotnet run --project SeyaraPerfume.csproj

# Or in Visual Studio: Press F5
```

The app will start at:
- **HTTPS:** `https://localhost:7xxx`
- **HTTP:** `http://localhost:5xxx`

(Port numbers shown in the console output)

---

## 7. Configuration Reference

### appsettings.json — Key Sections

```jsonc
{
  "ConnectionStrings": {
    // LocalDB (development):
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SeyaraPerfumeDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
    
    // Full SQL Server (production):
    // "DefaultConnection": "Server=MY_SERVER;Database=SeyaraPerfumeDb;User Id=sa;Password=MyPassword;TrustServerCertificate=True"
  },
  
  "Razorpay": {
    "KeyId": "rzp_test_XXXXXXXXXX",      // From Razorpay dashboard
    "KeySecret": "XXXXXXXXXXXXXXXXXX"    // Never commit live keys to git
  },
  
  "Smtp": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "Username": "your@gmail.com",
    "Password": "xxxx xxxx xxxx xxxx",  // 16-char Gmail App Password (not login password)
    "EnableSsl": true,
    "FromEmail": "noreply@seyaraperfume.com",
    "FromName": "Seyara Perfume",
    "AdminEmail": "admin@seyaraperfume.com"
  }
}
```

> **Security Note:** All sensitive settings (Razorpay secrets, SMTP passwords) can also be managed through the Admin Panel → **Site Settings → Payment/Email** tabs. Values saved there are stored in the database and take priority over `appsettings.json` at runtime.

---

## 8. Admin Panel Guide

Access the admin panel at: `https://yourdomain.com/Admin/`

| Section | URL | Description |
|---|---|---|
| Dashboard | `/Admin/Dashboard` | Revenue, orders, low stock overview |
| Products | `/Admin/Product` | Add/Edit/Delete products with images |
| Orders | `/Admin/Order` | View all orders, update status |
| Customers | `/Admin/Customer` | View registered customers |
| Support & Settings | `/Admin/Support` | Coupons, Banners, FAQs, Inquiries |
| **Site Settings** | `/Admin/Settings` | All website configuration |

### Site Settings Tabs

| Tab | Settings Managed |
|---|---|
| 🎨 Branding | Logo URL, Favicon, Brand Name |
| 📞 Contact & Social | Email, Phone, WhatsApp, Address, Instagram, Facebook, Twitter, YouTube |
| 💳 Payment | Razorpay Key ID/Secret, COD enable/disable |
| 📧 SMTP / Email | SMTP host, port, credentials, from name/email, admin email |
| 🚚 Shipping & Tax | Flat shipping charge, free shipping threshold, GST %, delivery estimate, low stock threshold |
| 📝 Content | Announcement bar text, homepage banner title, footer tagline |

---

## 9. Test Credentials

### Admin Login
- **URL:** `/Admin/Account/Login`
- **Email:** `admin@seyaraperfume.com`
- **Password:** `Admin@123`

> Create admin via SQL seed in Section 5, or via SSMS insert with a BCrypt-hashed password.

### Customer Login
- **URL:** `/Account/Login`
- **Email:** `customer@test.com`
- **Password:** `Test@1234`

> Or register a new account at `/Account/Register` — a welcome email will be sent.

### Test Razorpay Cards (Test Mode)

| Card Type | Number | Expiry | CVV |
|---|---|---|---|
| Visa (Success) | `4111 1111 1111 1111` | Any future | Any 3 digits |
| Visa (Failure) | `4000 0000 0000 0002` | Any future | Any 3 digits |
| Mastercard | `5200 8282 8282 8210` | Any future | Any 3 digits |

> Make sure your `Razorpay.KeyId` is a `rzp_test_` key for test mode.

---

## 10. Test Order Flow

Follow these steps to test the complete purchase journey:

### Step 1 — Browse Products
1. Navigate to `/Product`
2. Filter by gender (Men / Women / Unisex) or browse all
3. Click a product card to view the detail page
4. Verify size options, stock availability, pricing, and fragrance notes are shown

### Step 2 — Add to Cart
1. On the product detail page, select a size
2. Click **Add to Cart**
3. The cart icon in the navbar should update its count
4. Navigate to `/Cart` — verify items, quantities, and subtotal

### Step 3 — Apply Coupon (Optional)
1. On the cart page, enter coupon code `SEYARA10` (10% off above ₹1,000)
2. Verify the discount is applied to the subtotal

### Step 4 — Checkout
1. Click **Proceed to Checkout** from cart
2. Fill in shipping address details
3. Verify shipping charge, tax calculation, and free shipping threshold
4. Choose payment method:
   - **COD** — place order directly
   - **Razorpay** — opens payment popup

### Step 5 — Razorpay Payment
1. Click **Pay with Razorpay**
2. Use test card: `4111 1111 1111 1111`
3. After success, you should be redirected to order confirmation
4. Check email inbox — order confirmation email should arrive

### Step 6 — Order Confirmation
1. Verify the order confirmation page shows order number, items, and totals
2. Navigate to `/Account/Orders` — order should appear with status "Pending"

### Step 7 — Admin Order Management
1. Login to `/Admin/Order`
2. Find the test order — click Invoice/Details
3. Update order status: Pending → Confirmed → Packed → Shipped → Delivered
4. Verify customer receives "Order Shipped" email when status is set to Shipped
5. Verify status updates appear in the customer's order history

### Step 8 — COD Order Test
1. Repeat Steps 1–4 but select **Cash on Delivery**
2. Click **Place Order**
3. Verify COD order is created with PaymentStatus = "Pending"

---

## 11. Email Configuration (Gmail SMTP)

To enable real email sending:

1. Go to your Gmail account → **Security** → Enable **2-Step Verification**
2. Search for **"App Passwords"** → Select **Mail** and your device
3. Generate and copy the 16-character password
4. In `appsettings.json` (or Admin → Settings → SMTP tab):
   - **Host:** `smtp.gmail.com`
   - **Port:** `587`
   - **Username:** `your@gmail.com`
   - **Password:** the 16-character App Password (with spaces)
   - **FromEmail:** Can be different from Username (shown in customer inbox)

### Email Templates Location
All branded HTML email templates are in:
```
Views/EmailTemplates/
├── Welcome.html           — Registration welcome
├── OrderPlaced.html       — Order confirmation (customer)
├── PaymentSuccess.html    — Payment success (customer)
├── PaymentFailed.html     — Payment failure (customer)
├── OrderShipped.html      — Shipped notification (customer)
├── OrderDelivered.html    — Delivered notification (customer)
├── PasswordReset.html     — Password reset link
├── NewOrderAdmin.html     — New order alert (admin)
├── ContactInquiryAdmin.html — Contact form alert (admin)
└── LowStockAdmin.html     — Low stock warning (admin)
```

---

## 12. Payment Configuration (Razorpay)

1. Sign up at [razorpay.com](https://razorpay.com)
2. Go to **Settings → API Keys** → Generate Key
3. Copy the **Key ID** and **Key Secret**
4. For testing: use `rzp_test_` keys
5. For production: use `rzp_live_` keys and complete KYC
6. Enter keys in Admin → Site Settings → Payment tab (or `appsettings.json`)

---

## 13. Deployment — IIS on Windows Server

### Prerequisites on Server
- Windows Server 2019/2022 or Windows 10/11
- IIS with **ASP.NET Core Module v2** (ANCM)
- .NET 9.0 **Hosting Bundle** installed
- SQL Server 2019+ accessible from the server

### Step-by-Step IIS Deployment

#### 1. Install the .NET 9 Hosting Bundle
```
https://dot.net/download → Download "ASP.NET Core Runtime 9.x Hosting Bundle"
Run the installer → Restart IIS
```

#### 2. Publish the Application
```bash
# On your development machine:
dotnet publish "SeyaraPerfume.csproj" -c Release -o ./publish

# Or in Visual Studio:
# Build → Publish → Folder → Release mode
```

#### 3. Set Up IIS Site
1. Open **IIS Manager**
2. Right-click **Sites** → **Add Website**
3. Configure:
   - **Site name:** `SeyaraPerfume`
   - **Physical path:** Path to your `./publish` folder
   - **Binding:** Your domain / IP, port 80 (and 443 for HTTPS)
4. **Application Pool:** Set CLR version to **No Managed Code**

#### 4. Configure Application Pool Identity
```
IIS Manager → Application Pools → SeyaraPerfume pool
→ Advanced Settings → Identity → ApplicationPoolIdentity
→ OR set to a specific service account with DB access
```

#### 5. Set Folder Permissions
```
Right-click publish folder → Properties → Security
→ Add: IIS AppPool\SeyaraPerfume → Full Control
→ Also add: IUSR → Read & Execute
```

#### 6. Set Up HTTPS (SSL)
1. Obtain an SSL certificate (Let's Encrypt / commercial CA)
2. In IIS → Site Bindings → Add HTTPS binding → Select certificate
3. Redirect HTTP to HTTPS via URL Rewrite module

#### 7. Configure `web.config` (Auto-generated)
The publish step generates a `web.config`. Verify it contains:
```xml
<aspNetCore processPath="dotnet" arguments=".\SeyaraPerfume.dll"
            stdoutLogEnabled="false" stdoutLogFile=".\logs\stdout"
            hostingModel="inprocess" />
```

#### 8. Set Production appsettings
Create `appsettings.Production.json` in the publish folder with your production values.
Reference: `appsettings.Production.example.json` in this repo.

> **Important:** Set `ASPNETCORE_ENVIRONMENT=Production` in IIS site's environment variables.

#### 9. Set Up Image Upload Folder
```
Create: D:\Sites\SeyaraPerfume\wwwroot\images\products\
Grant: IIS AppPool\SeyaraPerfume → Modify permission on images folder
```

#### 10. Test Deployment
- Browse to your domain → homepage loads
- Test product listing, cart, checkout
- Login to `/Admin/` → Dashboard loads
- Place a test order end-to-end

---

## 14. Feature Checklist

### Customer Storefront ✅
- [x] Homepage with hero banner, featured products, new arrivals
- [x] Product listing with gender filter and search
- [x] Product detail with size selector, stock status, fragrance notes
- [x] Out of Stock badge and Add to Cart disabling
- [x] Shopping cart with quantity update and coupon application
- [x] Checkout with shipping address form and validation
- [x] Shipping charge calculation (flat + free shipping threshold)
- [x] GST / Tax calculation display
- [x] Delivery estimate message
- [x] Razorpay payment gateway integration
- [x] Cash on Delivery (admin-toggleable)
- [x] Order confirmation page
- [x] Customer order history page
- [x] Customer profile page
- [x] Login / Register with BCrypt password hashing
- [x] Forgot password / Reset password flow
- [x] Contact form

### Admin Panel ✅
- [x] Secure admin login (separate from customer auth)
- [x] Dashboard with revenue, order count, customer count, low stock
- [x] Product CRUD (add/edit/delete with multi-size stock)
- [x] Category CRUD
- [x] Order management (view all orders, update status)
- [x] Order invoice / detail view
- [x] Customer list
- [x] Coupon management
- [x] Banner management
- [x] FAQ management
- [x] Contact inquiry management
- [x] **Site Settings** — all configuration from admin panel

### Email Notifications ✅
- [x] Welcome email on registration
- [x] Order placed confirmation (customer)
- [x] Payment success notification (customer)
- [x] Payment failed alert (customer)
- [x] Order shipped notification with tracking info (customer)
- [x] Order delivered notification (customer)
- [x] Password reset email
- [x] New order alert (admin)
- [x] Contact inquiry notification (admin)
- [x] Low stock alert (admin)

### Inventory & Stock ✅
- [x] Size-wise stock quantity (50ml, 100ml etc.)
- [x] Stock reduction on successful order placement
- [x] Stock restoration on order cancellation
- [x] Out of Stock badge on product listing
- [x] Add to Cart disabled for out-of-stock sizes
- [x] Checkout validation against available stock
- [x] Low stock dashboard widget
- [x] Configurable low stock threshold

### Settings ✅
- [x] Branding (Logo, Favicon, Brand Name)
- [x] Contact & Social Media links
- [x] Razorpay API keys
- [x] SMTP / Email configuration
- [x] Shipping charge, free shipping threshold
- [x] Tax / GST percentage
- [x] COD enable/disable
- [x] Delivery estimate message
- [x] Homepage banner text
- [x] Footer tagline

---

## 15. Troubleshooting

### Application won't start
```
Error: Connection string not found
→ Check appsettings.json DefaultConnection
→ Ensure SQL Server is running
→ For LocalDB: run "sqllocaldb start MSSQLLocalDB"
```

### "Too many arguments" SQL error on order placement
```
→ The stored procedure in the database is outdated.
→ The app auto-fixes this on startup via EnsureDatabaseSchema().
→ Restart the application once to trigger the schema update.
→ Or manually run: SQL/StoredProcedures/Procedures.sql
```

### Emails not sending
```
→ Check Smtp.Username and Smtp.Password in appsettings.json
→ For Gmail: must use App Password (16 chars), NOT your login password
→ Enable 2FA in Gmail first, then generate an App Password
→ Test: Admin → Settings → SMTP tab → save and trigger a test order
```

### Images not uploading
```
→ Check IIS App Pool identity has Write permission on wwwroot/images/products/
→ Ensure the folder exists: wwwroot/images/products/
→ Check max request size in web.config if large images fail
```

### Razorpay payment fails
```
→ Verify KeyId and KeySecret are correct in settings
→ For testing use rzp_test_ keys and test card numbers (see Section 9)
→ Check browser console for JavaScript errors in the payment popup
```

### Admin redirect goes to wrong URL
```
→ All email template links now point to seyaraperfume.com
→ Update appsettings or DB SiteSettings if your domain is different
→ The reset password link is generated dynamically via Request.Scheme
```

### Password reset not working
```
→ The reset token is stored in the Customers table (ResetToken column)
→ EnsureDatabaseSchema() adds this column automatically on startup
→ Restart the app once, then try Forgot Password again
```

---

## License

&copy; 2026 Seyara Perfume. All rights reserved. Proprietary software — not for redistribution.
