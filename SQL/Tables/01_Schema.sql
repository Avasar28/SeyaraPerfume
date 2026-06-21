-- =============================================
-- SEYARA PERFUME DATABASE DDL SCHEMA
-- Target Database: Microsoft SQL Server
-- Description: Creates 18 tables to support perfume e-commerce features
-- =============================================

-- Enable Constraints & Clean slate (Optional database drop checks can be run manually)
-- CREATE DATABASE SeyaraPerfumeDb;
-- USE SeyaraPerfumeDb;

-- 1. AdminUsers Table
CREATE TABLE AdminUsers (
    AdminId INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(100) NOT NULL UNIQUE,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE()
);

-- 2. Customers Table
CREATE TABLE Customers (
    CustomerId INT IDENTITY(1,1) PRIMARY KEY,
    Email NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    Phone NVARCHAR(20) NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE()
);

-- 3. Categories Table
CREATE TABLE Categories (
    CategoryId INT IDENTITY(1,1) PRIMARY KEY,
    CategoryName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    ImageUrl NVARCHAR(255) NULL,
    DisplayOrder INT NOT NULL DEFAULT 0,
    IsActive BIT NOT NULL DEFAULT 1
);

-- 4. Products Table
CREATE TABLE Products (
    ProductId INT IDENTITY(1,1) PRIMARY KEY,
    ProductName NVARCHAR(150) NOT NULL,
    Slug NVARCHAR(150) NOT NULL UNIQUE,
    InspiredBy NVARCHAR(150) NULL,
    ShortDescription NVARCHAR(500) NULL,
    FullDescription NVARCHAR(MAX) NULL,
    GenderType NVARCHAR(50) NOT NULL, -- Men, Women, Unisex
    ProductBadge NVARCHAR(50) NULL,   -- e.g. "Best Seller", "New Arrival"
    IsFeatured BIT NOT NULL DEFAULT 0,
    IsBestSeller BIT NOT NULL DEFAULT 0,
    IsNewArrival BIT NOT NULL DEFAULT 0,
    OilConcentration NVARCHAR(50) NOT NULL DEFAULT '30%',
    LongevityText NVARCHAR(100) NULL DEFAULT '8-12 Hours',
    IsCrueltyFree BIT NOT NULL DEFAULT 1,
    DisplayOrder INT NOT NULL DEFAULT 0,
    SeoTitle NVARCHAR(150) NULL,
    SeoDescription NVARCHAR(500) NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    IsDeleted BIT NOT NULL DEFAULT 0,
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
    UpdatedDate DATETIME NOT NULL DEFAULT GETDATE()
);

-- 5. ProductImages Table
CREATE TABLE ProductImages (
    ProductImageId INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT NOT NULL,
    ImageUrl NVARCHAR(255) NOT NULL,
    IsPrimary BIT NOT NULL DEFAULT 0,
    DisplayOrder INT NOT NULL DEFAULT 0,
    CONSTRAINT FK_ProductImages_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId) ON DELETE CASCADE
);

-- 6. ProductCategories Table (Junction Table for Products <-> Categories)
CREATE TABLE ProductCategories (
    ProductId INT NOT NULL,
    CategoryId INT NOT NULL,
    PRIMARY KEY (ProductId, CategoryId),
    CONSTRAINT FK_ProductCategories_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId) ON DELETE CASCADE,
    CONSTRAINT FK_ProductCategories_Categories FOREIGN KEY (CategoryId) REFERENCES Categories(CategoryId) ON DELETE CASCADE
);

-- 7. ProductSizes Table
CREATE TABLE ProductSizes (
    ProductSizeId INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT NOT NULL,
    SizeName NVARCHAR(50) NOT NULL, -- e.g. '50ml', '100ml'
    SKU NVARCHAR(100) NOT NULL UNIQUE,
    OriginalPrice DECIMAL(18,2) NOT NULL,
    SalePrice DECIMAL(18,2) NOT NULL,
    DiscountPercentage AS CASE WHEN OriginalPrice > 0 THEN CAST(((OriginalPrice - SalePrice) / OriginalPrice * 100) AS DECIMAL(5,2)) ELSE 0 END,
    StockQuantity INT NOT NULL DEFAULT 0,
    IsActive BIT NOT NULL DEFAULT 1,
    CONSTRAINT FK_ProductSizes_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId) ON DELETE CASCADE,
    CONSTRAINT CK_SalePrice_OriginalPrice CHECK (SalePrice <= OriginalPrice)
);

-- 8. FragranceNotes Table
CREATE TABLE FragranceNotes (
    ProductId INT PRIMARY KEY,
    TopNotes NVARCHAR(250) NOT NULL,
    HeartNotes NVARCHAR(250) NOT NULL,
    BaseNotes NVARCHAR(250) NOT NULL,
    CONSTRAINT FK_FragranceNotes_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId) ON DELETE CASCADE
);

-- 9. Cart Table
CREATE TABLE Cart (
    CartId INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId INT NOT NULL UNIQUE,
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
    UpdatedDate DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Cart_Customers FOREIGN KEY (CustomerId) REFERENCES Customers(CustomerId) ON DELETE CASCADE
);

-- 10. CartItems Table
CREATE TABLE CartItems (
    CartItemId INT IDENTITY(1,1) PRIMARY KEY,
    CartId INT NOT NULL,
    ProductId INT NOT NULL,
    ProductSizeId INT NOT NULL,
    Quantity INT NOT NULL DEFAULT 1,
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_CartItems_Cart FOREIGN KEY (CartId) REFERENCES Cart(CartId) ON DELETE CASCADE,
    CONSTRAINT FK_CartItems_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId) ON DELETE CASCADE,
    CONSTRAINT FK_CartItems_ProductSizes FOREIGN KEY (ProductSizeId) REFERENCES ProductSizes(ProductSizeId) ON DELETE NO ACTION
);

-- 11. Coupons Table
CREATE TABLE Coupons (
    CouponId INT IDENTITY(1,1) PRIMARY KEY,
    CouponCode NVARCHAR(50) NOT NULL UNIQUE,
    DiscountType NVARCHAR(50) NOT NULL, -- 'Percentage' or 'FixedAmount'
    DiscountValue DECIMAL(18,2) NOT NULL,
    MinimumOrderAmount DECIMAL(18,2) NOT NULL DEFAULT 0,
    IsActive BIT NOT NULL DEFAULT 1,
    StartDate DATETIME NOT NULL,
    EndDate DATETIME NOT NULL,
    UsageLimit INT NULL,
    UsageCount INT NOT NULL DEFAULT 0,
    CONSTRAINT CK_CouponDates CHECK (EndDate >= StartDate)
);

-- 12. Orders Table
CREATE TABLE Orders (
    OrderId INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId INT NOT NULL,
    OrderNumber NVARCHAR(100) NOT NULL UNIQUE,
    OrderDate DATETIME NOT NULL DEFAULT GETDATE(),
    SubTotal DECIMAL(18,2) NOT NULL,
    CouponDiscount DECIMAL(18,2) NOT NULL DEFAULT 0,
    ShippingCharge DECIMAL(18,2) NOT NULL DEFAULT 0,
    TaxAmount DECIMAL(18,2) NOT NULL DEFAULT 0,
    TotalAmount DECIMAL(18,2) NOT NULL,
    Status NVARCHAR(50) NOT NULL DEFAULT 'Pending', -- 'Pending', 'Processing', 'Shipped', 'Delivered', 'Cancelled'
    PaymentStatus NVARCHAR(50) NOT NULL DEFAULT 'Pending', -- 'Pending', 'Paid', 'Failed', 'Refunded'
    ShippingMethod NVARCHAR(100) NULL,
    TrackingNumber NVARCHAR(100) NULL,
    ShippingAddress NVARCHAR(255) NOT NULL,
    City NVARCHAR(100) NOT NULL,
    PostalCode NVARCHAR(20) NOT NULL,
    Country NVARCHAR(100) NOT NULL DEFAULT 'India',
    PaymentMethod NVARCHAR(100) NOT NULL DEFAULT 'COD',
    TransactionId NVARCHAR(150) NULL,
    RazorpayOrderId NVARCHAR(100) NULL,
    RazorpayPaymentId NVARCHAR(100) NULL,
    RazorpaySignature NVARCHAR(255) NULL,
    PaymentDate DATETIME NULL,
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE(),
    UpdatedDate DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_Orders_Customers FOREIGN KEY (CustomerId) REFERENCES Customers(CustomerId) ON DELETE NO ACTION
);

-- 13. OrderItems Table
CREATE TABLE OrderItems (
    OrderItemId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    ProductSizeId INT NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL,
    TotalPrice DECIMAL(18,2) NOT NULL,
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES Orders(OrderId) ON DELETE CASCADE,
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId) REFERENCES Products(ProductId) ON DELETE NO ACTION,
    CONSTRAINT FK_OrderItems_ProductSizes FOREIGN KEY (ProductSizeId) REFERENCES ProductSizes(ProductSizeId) ON DELETE NO ACTION
);

-- 14. Banners Table
CREATE TABLE Banners (
    BannerId INT IDENTITY(1,1) PRIMARY KEY,
    Title NVARCHAR(150) NULL,
    Subtitle NVARCHAR(250) NULL,
    ImageUrl NVARCHAR(255) NOT NULL,
    LinkUrl NVARCHAR(255) NULL,
    Position NVARCHAR(50) NOT NULL, -- e.g. 'HomeHero', 'CollectionPromo'
    DisplayOrder INT NOT NULL DEFAULT 0,
    IsActive BIT NOT NULL DEFAULT 1
);

-- 15. FAQs Table
CREATE TABLE FAQs (
    FaqId INT IDENTITY(1,1) PRIMARY KEY,
    Question NVARCHAR(300) NOT NULL,
    Answer NVARCHAR(MAX) NOT NULL,
    DisplayOrder INT NOT NULL DEFAULT 0,
    IsActive BIT NOT NULL DEFAULT 1
);

-- 16. ContactInquiries Table
CREATE TABLE ContactInquiries (
    InquiryId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(150) NOT NULL,
    Email NVARCHAR(150) NOT NULL,
    Phone NVARCHAR(20) NULL,
    Subject NVARCHAR(150) NOT NULL,
    Message NVARCHAR(MAX) NOT NULL,
    IsReplied BIT NOT NULL DEFAULT 0,
    CreatedDate DATETIME NOT NULL DEFAULT GETDATE()
);

-- 17. Payments Table
CREATE TABLE Payments (
    PaymentId INT IDENTITY(1,1) PRIMARY KEY,
    OrderId INT NOT NULL UNIQUE,
    PaymentMethod NVARCHAR(100) NOT NULL, -- 'Razorpay', 'COD', 'UPI', 'Stripe'
    TransactionId NVARCHAR(150) NULL,
    Amount DECIMAL(18,2) NOT NULL,
    Status NVARCHAR(50) NOT NULL DEFAULT 'Pending', -- 'Pending', 'Success', 'Failed'
    PaymentDate DATETIME NULL,
    CONSTRAINT FK_Payments_Orders FOREIGN KEY (OrderId) REFERENCES Orders(OrderId) ON DELETE CASCADE
);

-- 18. ShippingAddresses Table
CREATE TABLE ShippingAddresses (
    ShippingAddressId INT IDENTITY(1,1) PRIMARY KEY,
    CustomerId INT NOT NULL,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    AddressLine1 NVARCHAR(255) NOT NULL,
    AddressLine2 NVARCHAR(255) NULL,
    City NVARCHAR(100) NOT NULL,
    State NVARCHAR(100) NOT NULL,
    PostalCode NVARCHAR(20) NOT NULL,
    Country NVARCHAR(100) NOT NULL DEFAULT 'India',
    Phone NVARCHAR(20) NOT NULL,
    IsDefault BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_ShippingAddresses_Customers FOREIGN KEY (CustomerId) REFERENCES Customers(CustomerId) ON DELETE CASCADE
);

-- =============================================
-- INDEX CREATION FOR PERFORMANCE OPTIMIZATION
-- =============================================
CREATE INDEX IX_Products_IsActive ON Products (IsActive) WHERE IsDeleted = 0;
CREATE INDEX IX_ProductSizes_ProductId ON ProductSizes (ProductId);
CREATE INDEX IX_ProductImages_ProductId ON ProductImages (ProductId);
CREATE INDEX IX_CartItems_CartId ON CartItems (CartId);
CREATE INDEX IX_OrderItems_OrderId ON OrderItems (OrderId);
CREATE INDEX IX_Orders_CustomerId ON Orders (CustomerId);
CREATE INDEX IX_ShippingAddresses_CustomerId ON ShippingAddresses (CustomerId);

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = 'CK_ProductSizes_StockQuantity'
)
BEGIN
    ALTER TABLE ProductSizes
    ADD CONSTRAINT CK_ProductSizes_StockQuantity
    CHECK (StockQuantity >= 0);
END
GO

-- =============================================
-- 19. SiteSettings Table (Admin-configurable key-value store)
-- =============================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'SiteSettings') AND type = N'U')
BEGIN
    CREATE TABLE SiteSettings (
        SettingId    INT IDENTITY(1,1) PRIMARY KEY,
        SettingKey   NVARCHAR(100) NOT NULL UNIQUE,
        SettingValue NVARCHAR(MAX) NULL,
        SettingGroup NVARCHAR(50)  NOT NULL DEFAULT 'General',
        UpdatedDate  DATETIME      NOT NULL DEFAULT GETDATE()
    );

    -- Seed default values
    INSERT INTO SiteSettings (SettingKey, SettingValue, SettingGroup) VALUES
    -- Branding
    ('BrandName',               'Seyara',                                          'Branding'),
    ('LogoUrl',                 '',                                                 'Branding'),
    ('FaviconUrl',              '',                                                 'Branding'),
    -- Contact & Social
    ('ContactEmail',            'support@seyaraperfume.com',                        'Contact'),
    ('ContactPhone',            '+91 70216 64088',                                  'Contact'),
    ('WhatsAppNumber',          '+91 70216 64088',                                  'Contact'),
    ('BusinessAddress',         'Plot No 40, Omkar Society, Surat, Gujarat 395004', 'Contact'),
    ('InstagramUrl',            'https://instagram.com',                            'Contact'),
    ('FacebookUrl',             'https://facebook.com',                             'Contact'),
    ('TwitterUrl',              'https://twitter.com',                              'Contact'),
    ('YouTubeUrl',              '',                                                 'Contact'),
    -- Payment
    ('RazorpayKeyId',           '',                                                 'Payment'),
    ('RazorpayKeySecret',       '',                                                 'Payment'),
    ('IsCodEnabled',            'true',                                             'Payment'),
    -- Email / SMTP
    ('SmtpHost',                'smtp.gmail.com',                                   'Email'),
    ('SmtpPort',                '587',                                              'Email'),
    ('SmtpUsername',            '',                                                 'Email'),
    ('SmtpPassword',            '',                                                 'Email'),
    ('SmtpFromEmail',           'noreply@seyaraperfume.com',                        'Email'),
    ('SmtpFromName',            'Seyara Perfume',                                   'Email'),
    ('AdminEmail',              'admin@seyaraperfume.com',                          'Email'),
    ('SmtpEnableSsl',           'true',                                             'Email'),
    -- Shipping & Tax
    ('ShippingCharge',          '100.00',                                           'Shipping'),
    ('FreeShippingMinAmount',   '1000.00',                                          'Shipping'),
    ('TaxPercentage',           '18.00',                                            'Shipping'),
    ('DeliveryEstimateMessage', 'Delivery in 3-5 business days',                    'Shipping'),
    ('LowStockThreshold',       '20',                                               'Shipping'),
    -- Content
    ('HomeBannerTitle',         'The Art of Luxury Scent',                          'Content'),
    ('HomeBannerSubtitle',      'Complimentary Shipping & Samples on All Orders | 30% Extrait de Parfum Concentration', 'Content'),
    ('FooterTagline',           'Seyara crafts luxury-inspired extrait de parfum with 30% concentration of natural perfume oils.', 'Content');
END
GO
