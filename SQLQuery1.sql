SELECT 
    name,
    database_id,
    create_date
FROM sys.databases
ORDER BY create_date DESC;

SELECT 
    name,
    physical_name
FROM sys.master_files
ORDER BY create_lsn DESC;

SELECT name 
FROM sys.databases
ORDER BY name;

CREATE DATABASE SeyaraPerfumeDb;
GO

USE SeyaraPerfumeDb;
GO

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

USE SeyaraPerfumeDb;
GO
-- =============================================
-- SEYARA PERFUME DATABASE SEED DATA
-- Target Database: Microsoft SQL Server
-- Description: Seeds initial data including admin accounts, categories, FAQs, banners, and Seyara perfumes
-- =============================================

-- 1. Seed Admin Users
INSERT INTO AdminUsers (Username, Email, PasswordHash, IsActive)
VALUES 
('admin_seyara', 'admin@seyara.com', 'AdminPass123Hash', 1);

-- 2. Seed Categories
DECLARE @CatMenId INT, @CatWomenId INT, @CatUnisexId INT;
DECLARE @CatDailyWearId INT, @CatDateNightId INT, @CatFestiveWearId INT, @CatOfficeWearId INT, @CatPartyWearId INT;

INSERT INTO Categories (CategoryName, Description, ImageUrl, DisplayOrder, IsActive)
VALUES ('Men', 'Refined fragrances crafted for the modern man.', '/images/categories/men.jpg', 1, 1);
SET @CatMenId = SCOPE_IDENTITY();

INSERT INTO Categories (CategoryName, Description, ImageUrl, DisplayOrder, IsActive)
VALUES ('Women', 'Captivating, elegant bouquets designed for women.', '/images/categories/women.jpg', 2, 1);
SET @CatWomenId = SCOPE_IDENTITY();

INSERT INTO Categories (CategoryName, Description, ImageUrl, DisplayOrder, IsActive)
VALUES ('Unisex', 'Universal olfactory collections transcending gender.', '/images/categories/unisex.jpg', 3, 1);
SET @CatUnisexId = SCOPE_IDENTITY();

INSERT INTO Categories (CategoryName, Description, ImageUrl, DisplayOrder, IsActive)
VALUES ('Daily Wear', 'Fresh, uplifting scents perfect for everyday wear.', '/images/categories/daily.jpg', 4, 1);
SET @CatDailyWearId = SCOPE_IDENTITY();

INSERT INTO Categories (CategoryName, Description, ImageUrl, DisplayOrder, IsActive)
VALUES ('Date Night', 'Romantic, seductive notes that leave a lasting impression.', '/images/categories/date.jpg', 5, 1);
SET @CatDateNightId = SCOPE_IDENTITY();

INSERT INTO Categories (CategoryName, Description, ImageUrl, DisplayOrder, IsActive)
VALUES ('Festive Wear', 'Grand, luxurious fragrances for festivals and celebrations.', '/images/categories/festive.jpg', 6, 1);
SET @CatFestiveWearId = SCOPE_IDENTITY();

INSERT INTO Categories (CategoryName, Description, ImageUrl, DisplayOrder, IsActive)
VALUES ('Office Wear', 'Subtle, crisp scents ideal for the workplace.', '/images/categories/office.jpg', 7, 1);
SET @CatOfficeWearId = SCOPE_IDENTITY();

INSERT INTO Categories (CategoryName, Description, ImageUrl, DisplayOrder, IsActive)
VALUES ('Party Wear', 'Bold, high-sillage projection for high energy evenings.', '/images/categories/party.jpg', 8, 1);
SET @CatPartyWearId = SCOPE_IDENTITY();


-- 3. Seed Products, ProductSizes, FragranceNotes & Junction Mapping

-- =============================================
-- Product 1: Seyara Azure Oud (Unisex)
-- =============================================
DECLARE @P1Id INT;
INSERT INTO Products (ProductName, Slug, InspiredBy, ShortDescription, FullDescription, GenderType, ProductBadge, IsFeatured, IsBestSeller, IsNewArrival, OilConcentration, LongevityText, IsCrueltyFree, DisplayOrder, SeoTitle, SeoDescription)
VALUES (
    'Seyara Azure Oud', 
    'seyara-azure-oud', 
    'Inspired by deep oriental oud & warm amberwood', 
    'A rich, hypnotic blend of blue saffron, warm amber, and precious agarwood.', 
    'Seyara Azure Oud is a masterclass in oriental perfumery. It opens with an energetic splash of bergamot and spicy cardamom, quickly revealing a deep heart of Turkish rose and rich saffron. The dry down is a mesmerizing combination of natural agarwood (oud), warm amberwood, and clean cedarwood, projecting premium luxury that lingers for up to 12 hours.', 
    'Unisex', 
    'Best Seller', 
    1, 1, 0, 
    '30% Extrait', 
    '8-12 Hours', 
    1, 1, 
    'Azure Oud Extrait de Parfum | Seyara', 
    'Explore Seyara Azure Oud, a premium unisex extrait de parfum featuring saffron, rose, and amberwood notes.'
);
SET @P1Id = SCOPE_IDENTITY();

INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity)
VALUES (@P1Id, '50ml', 'SEY-AZO-50', 1499.00, 1199.00, 120),
       (@P1Id, '100ml', 'SEY-AZO-100', 2499.00, 1999.00, 85);

INSERT INTO FragranceNotes (ProductId, TopNotes, HeartNotes, BaseNotes)
VALUES (@P1Id, 'Bergamot, Cardamom', 'Turkish Rose, Saffron', 'Oud, Amberwood, Cedarwood');

INSERT INTO ProductImages (ProductId, ImageUrl, IsPrimary, DisplayOrder)
VALUES (@P1Id, '/images/products/azure-oud-1.jpg', 1, 1),
       (@P1Id, '/images/products/azure-oud-2.jpg', 0, 2);

INSERT INTO ProductCategories (ProductId, CategoryId)
VALUES (@P1Id, @CatUnisexId), (@P1Id, @CatDateNightId), (@P1Id, @CatFestiveWearId);


-- =============================================
-- Product 2: Seyara Santal Breeze (Unisex)
-- =============================================
DECLARE @P2Id INT;
INSERT INTO Products (ProductName, Slug, InspiredBy, ShortDescription, FullDescription, GenderType, ProductBadge, IsFeatured, IsBestSeller, IsNewArrival, OilConcentration, LongevityText, IsCrueltyFree, DisplayOrder, SeoTitle, SeoDescription)
VALUES (
    'Seyara Santal Breeze', 
    'seyara-santal-breeze', 
    'Inspired by creamy sandalwood and green cardamoms', 
    'A soft, woodsy signature fragrance combining violet leaves, papyrus, and leather.', 
    'Seyara Santal Breeze is an iconic dry woody fragrance designed for those who appreciate subtle sophistication. Featuring green cardamoms and crisp violet leaves in the opening, it transitions into a rich middle section of papyrus and amber, finishing with a creamy sandalwood and leather combination.', 
    'Unisex', 
    'Signature', 
    1, 0, 0, 
    '30% Extrait', 
    '8-10 Hours', 
    1, 2, 
    'Santal Breeze Woodsy Extrait | Seyara', 
    'Indulge in Seyara Santal Breeze, a smooth sandalwood and cardamom perfume suitable for daily office wear.'
);
SET @P2Id = SCOPE_IDENTITY();

INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity)
VALUES (@P2Id, '50ml', 'SEY-STB-50', 1399.00, 1099.00, 150),
       (@P2Id, '100ml', 'SEY-STB-100', 2299.00, 1799.00, 100);

INSERT INTO FragranceNotes (ProductId, TopNotes, HeartNotes, BaseNotes)
VALUES (@P2Id, 'Cardamom, Violet Leaves', 'Iris, Papyrus, Amber', 'Sandalwood, Leather, Cedarwood');

INSERT INTO ProductImages (ProductId, ImageUrl, IsPrimary, DisplayOrder)
VALUES (@P2Id, '/images/products/santal-breeze-1.jpg', 1, 1);

INSERT INTO ProductCategories (ProductId, CategoryId)
VALUES (@P2Id, @CatUnisexId), (@P2Id, @CatOfficeWearId), (@P2Id, @CatDailyWearId);


-- =============================================
-- Product 3: Seyara Rose Nectar (Women)
-- =============================================
DECLARE @P3Id INT;
INSERT INTO Products (ProductName, Slug, InspiredBy, ShortDescription, FullDescription, GenderType, ProductBadge, IsFeatured, IsBestSeller, IsNewArrival, OilConcentration, LongevityText, IsCrueltyFree, DisplayOrder, SeoTitle, SeoDescription)
VALUES (
    'Seyara Rose Nectar', 
    'seyara-rose-nectar', 
    'Inspired by Turkish rose, litchi & sweet vanilla', 
    'A sweet, powdery floral experience with peony, rose petals, and cashmere.', 
    'Seyara Rose Nectar is a tribute to pure femininity. The fragrance leads with juicy litchi, rhubarb, and fresh bergamot, before cascading into a lavish heart of Turkish rose, peony, and soft musk. A rich base of vanilla, warm cashmeran, and vetiver leaves a dreamy sillage path.', 
    'Women', 
    'New Arrival', 
    1, 0, 1, 
    '30% Extrait', 
    '6-10 Hours', 
    1, 3, 
    'Rose Nectar Luxury Floral Perfume | Seyara', 
    'Discover Seyara Rose Nectar, a powdery floral women''s fragrance with notes of peony, Turkish rose, and sweet vanilla.'
);
SET @P3Id = SCOPE_IDENTITY();

INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity)
VALUES (@P3Id, '50ml', 'SEY-RSN-50', 1299.00, 999.00, 90),
       (@P3Id, '100ml', 'SEY-RSN-100', 2099.00, 1599.00, 60);

INSERT INTO FragranceNotes (ProductId, TopNotes, HeartNotes, BaseNotes)
VALUES (@P3Id, 'Litchi, Rhubarb, Bergamot', 'Turkish Rose, Peony, Musk', 'Vanilla, Cashmeran, Vetiver');

INSERT INTO ProductImages (ProductId, ImageUrl, IsPrimary, DisplayOrder)
VALUES (@P3Id, '/images/products/rose-nectar-1.jpg', 1, 1);

INSERT INTO ProductCategories (ProductId, CategoryId)
VALUES (@P3Id, @CatWomenId), (@P3Id, @CatDailyWearId), (@P3Id, @CatDateNightId);


-- =============================================
-- Product 4: Seyara Saffron Dusk (Men)
-- =============================================
DECLARE @P4Id INT;
INSERT INTO Products (ProductName, Slug, InspiredBy, ShortDescription, FullDescription, GenderType, ProductBadge, IsFeatured, IsBestSeller, IsNewArrival, OilConcentration, LongevityText, IsCrueltyFree, DisplayOrder, SeoTitle, SeoDescription)
VALUES (
    'Seyara Saffron Dusk', 
    'seyara-saffron-dusk', 
    'Inspired by black violet, saffron, and rich leather', 
    'An intense, masculine signature displaying pomelo, leather, and dark violet.', 
    'Seyara Saffron Dusk is a bold, high-character formulation. It immediately captures attention with top notes of saffron, juniper berries, and pomelo. Deep accents of leather and black violet command the heart, settling down on raspberry and cashmere musk.', 
    'Men', 
    'Intense', 
    1, 1, 0, 
    '30% Extrait', 
    '10-12 Hours', 
    1, 4, 
    'Saffron Dusk Intense Men''s Perfume | Seyara', 
    'Explore Saffron Dusk by Seyara. A deep, masculine leather and saffron perfume designed for parties and celebrations.'
);
SET @P4Id = SCOPE_IDENTITY();

INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity)
VALUES (@P4Id, '50ml', 'SEY-SFD-50', 1599.00, 1299.00, 80),
       (@P4Id, '100ml', 'SEY-SFD-100', 2699.00, 2199.00, 50);

INSERT INTO FragranceNotes (ProductId, TopNotes, HeartNotes, BaseNotes)
VALUES (@P4Id, 'Saffron, Juniper Berries, Pomelo', 'Black Violet, Leather, Rose', 'Cashmeran, Vetiver, Raspberry');

INSERT INTO ProductImages (ProductId, ImageUrl, IsPrimary, DisplayOrder)
VALUES (@P4Id, '/images/products/saffron-dusk-1.jpg', 1, 1);

INSERT INTO ProductCategories (ProductId, CategoryId)
VALUES (@P4Id, @CatMenId), (@P4Id, @CatPartyWearId), (@P4Id, @CatFestiveWearId);


-- =============================================
-- Product 5: Seyara Citrus Bloom (Unisex)
-- =============================================
DECLARE @P5Id INT;
INSERT INTO Products (ProductName, Slug, InspiredBy, ShortDescription, FullDescription, GenderType, ProductBadge, IsFeatured, IsBestSeller, IsNewArrival, OilConcentration, LongevityText, IsCrueltyFree, DisplayOrder, SeoTitle, SeoDescription)
VALUES (
    'Seyara Citrus Bloom', 
    'seyara-citrus-bloom', 
    'Inspired by Italian bergamot, neroli, and white musk', 
    'A sparkling citrus splash of mandarin, orange blossoms, and cooling ambergris.', 
    'Seyara Citrus Bloom is the ultimate summer refresher. Inspired by the Mediterranean coast, it opens with Italian bergamot, neroli, and sweet mandarin. The heart presents jasmines and orange blossoms, finishing on a soft bed of white musk and marine ambergris.', 
    'Unisex', 
    'Fresh', 
    0, 0, 1, 
    '30% Extrait', 
    '6-8 Hours', 
    1, 5, 
    'Citrus Bloom Summer Fragrance | Seyara', 
    'Savor Seyara Citrus Bloom. A fresh summer unisex blend with Italian bergamot, orange blossom, and white musk.'
);
SET @P5Id = SCOPE_IDENTITY();

INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity)
VALUES (@P5Id, '50ml', 'SEY-CTB-50', 1199.00, 899.00, 200),
       (@P5Id, '100ml', 'SEY-CTB-100', 1899.00, 1399.00, 120);

INSERT INTO FragranceNotes (ProductId, TopNotes, HeartNotes, BaseNotes)
VALUES (@P5Id, 'Italian Bergamot, Mandarin, Neroli', 'Orange Blossom, Jasmine', 'White Musk, Ambergris');

INSERT INTO ProductImages (ProductId, ImageUrl, IsPrimary, DisplayOrder)
VALUES (@P5Id, '/images/products/citrus-bloom-1.jpg', 1, 1);

INSERT INTO ProductCategories (ProductId, CategoryId)
VALUES (@P5Id, @CatUnisexId), (@P5Id, @CatDailyWearId), (@P5Id, @CatOfficeWearId);


-- 4. Seed Coupons
INSERT INTO Coupons (CouponCode, DiscountType, DiscountValue, MinimumOrderAmount, IsActive, StartDate, EndDate, UsageLimit)
VALUES 
('SEYARA10', 'Percentage', 10.00, 1000.00, 1, GETDATE(), DATEADD(year, 1, GETDATE()), 500),
('WELCOME150', 'FixedAmount', 150.00, 1500.00, 1, GETDATE(), DATEADD(year, 1, GETDATE()), 1000);

-- 5. Seed Banners
INSERT INTO Banners (Title, Subtitle, ImageUrl, LinkUrl, Position, DisplayOrder, IsActive)
VALUES 
('The Art of Scent', 'Complimentary shipping on all luxury extrait orders', '/images/banners/hero-1.jpg', '/Product', 'HomeHero', 1, 1),
('Signature Collection', '30% perfume concentration designed for extreme sillage', '/images/banners/hero-2.jpg', '/Product', 'HomeHero', 2, 1);

-- 6. Seed FAQs
INSERT INTO FAQs (Question, Answer, DisplayOrder, IsActive)
VALUES 
('What is the oil concentration of Seyara Perfumes?', 'All Seyara perfumes are formulated as Extrait de Parfum with a 30% concentration of premium fragrance oils, ensuring exceptional sillage and longevity.', 1, 1),
('How long do Seyara fragrances last?', 'Due to the 30% oil concentration, our fragrances typically project for 8 to 12 hours depending on skin type and environment.', 2, 1),
('Are Seyara perfumes cruelty-free?', 'Yes, Seyara is committed to cruelty-free standards. None of our ingredients or products are tested on animals.', 3, 1);


USE SeyaraPerfumeDb;
GO
-- SEYARA PERFUME STORED PROCEDURES --
-- TARGET: SQL SERVER --
-- DESCRIPTION: Reconciled to support the 18-table database structure --

-- =============================================
-- CATEGORIES PROCEDURES
-- =============================================
GO
CREATE OR ALTER PROCEDURE sp_GetAllCategories
AS
BEGIN
    SELECT CategoryId AS Id, CategoryName AS Name, Description, ImageUrl 
    FROM Categories 
    WHERE IsActive = 1
    ORDER BY DisplayOrder, CategoryName;
END;
GO

CREATE OR ALTER PROCEDURE sp_GetCategoryById
    @Id INT
AS
BEGIN
    SELECT CategoryId AS Id, CategoryName AS Name, Description, ImageUrl 
    FROM Categories 
    WHERE CategoryId = @Id;
END;
GO

CREATE OR ALTER PROCEDURE sp_AddCategory
    @Name NVARCHAR(100),
    @Description NVARCHAR(500),
    @ImageUrl NVARCHAR(255)
AS
BEGIN
    INSERT INTO Categories (CategoryName, Description, ImageUrl, DisplayOrder, IsActive)
    VALUES (@Name, @Description, @ImageUrl, 0, 1);
    SELECT SCOPE_IDENTITY() AS NewId;
END;
GO

CREATE OR ALTER PROCEDURE sp_UpdateCategory
    @Id INT,
    @Name NVARCHAR(100),
    @Description NVARCHAR(500),
    @ImageUrl NVARCHAR(255)
AS
BEGIN
    UPDATE Categories
    SET CategoryName = @Name, Description = @Description, ImageUrl = @ImageUrl
    WHERE CategoryId = @Id;
END;
GO

CREATE OR ALTER PROCEDURE sp_DeleteCategory
    @Id INT
AS
BEGIN
    DELETE FROM Categories WHERE CategoryId = @Id;
END;
GO

-- =============================================
-- PRODUCTS PROCEDURES
-- =============================================
CREATE OR ALTER PROCEDURE sp_GetAllProducts
AS
BEGIN
    SELECT p.ProductId, p.ProductName, p.Slug, p.InspiredBy, p.ShortDescription, p.FullDescription,
           p.GenderType, p.ProductBadge, p.IsFeatured, p.IsBestSeller, p.IsNewArrival, p.OilConcentration,
           p.LongevityText, p.IsCrueltyFree, p.DisplayOrder, p.SeoTitle, p.SeoDescription, p.IsActive, p.IsDeleted,
           p.CreatedDate, p.UpdatedDate,
           fn.TopNotes AS NotesTop, fn.HeartNotes AS NotesHeart, fn.BaseNotes AS NotesBase,
           ps.SalePrice AS Price, ps.SizeName AS Volume, ps.StockQuantity
    FROM Products p
    LEFT JOIN FragranceNotes fn ON p.ProductId = fn.ProductId
    OUTER APPLY (
        SELECT TOP 1 SalePrice, SizeName, StockQuantity 
        FROM ProductSizes 
        WHERE ProductId = p.ProductId AND IsActive = 1
        ORDER BY SalePrice ASC
    ) ps
    WHERE p.IsDeleted = 0
    ORDER BY p.CreatedDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_GetFeaturedProducts
AS
BEGIN
    SELECT p.ProductId, p.ProductName, p.Slug, p.InspiredBy, p.ShortDescription, p.FullDescription,
           p.GenderType, p.ProductBadge, p.IsFeatured, p.IsBestSeller, p.IsNewArrival, p.OilConcentration,
           p.LongevityText, p.IsCrueltyFree, p.DisplayOrder, p.SeoTitle, p.SeoDescription, p.IsActive, p.IsDeleted,
           p.CreatedDate, p.UpdatedDate,
           fn.TopNotes AS NotesTop, fn.HeartNotes AS NotesHeart, fn.BaseNotes AS NotesBase,
           ps.SalePrice AS Price, ps.SizeName AS Volume, ps.StockQuantity
    FROM Products p
    LEFT JOIN FragranceNotes fn ON p.ProductId = fn.ProductId
    OUTER APPLY (
        SELECT TOP 1 SalePrice, SizeName, StockQuantity 
        FROM ProductSizes 
        WHERE ProductId = p.ProductId AND IsActive = 1
        ORDER BY SalePrice ASC
    ) ps
    WHERE p.IsFeatured = 1 AND p.IsDeleted = 0
    ORDER BY p.CreatedDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_GetProductById
    @Id INT
AS
BEGIN
    SELECT p.ProductId, p.ProductName, p.Slug, p.InspiredBy, p.ShortDescription, p.FullDescription,
           p.GenderType, p.ProductBadge, p.IsFeatured, p.IsBestSeller, p.IsNewArrival, p.OilConcentration,
           p.LongevityText, p.IsCrueltyFree, p.DisplayOrder, p.SeoTitle, p.SeoDescription, p.IsActive, p.IsDeleted,
           p.CreatedDate, p.UpdatedDate,
           fn.TopNotes AS NotesTop, fn.HeartNotes AS NotesHeart, fn.BaseNotes AS NotesBase,
           ps.SalePrice AS Price, ps.SizeName AS Volume, ps.StockQuantity
    FROM Products p
    LEFT JOIN FragranceNotes fn ON p.ProductId = fn.ProductId
    OUTER APPLY (
        SELECT TOP 1 SalePrice, SizeName, StockQuantity 
        FROM ProductSizes 
        WHERE ProductId = p.ProductId AND IsActive = 1
        ORDER BY SalePrice ASC
    ) ps
    WHERE p.ProductId = @Id AND p.IsDeleted = 0;
END;
GO

CREATE OR ALTER PROCEDURE sp_GetProductsByCategoryId
    @CategoryId INT
AS
BEGIN
    SELECT p.ProductId, p.ProductName, p.Slug, p.InspiredBy, p.ShortDescription, p.FullDescription,
           p.GenderType, p.ProductBadge, p.IsFeatured, p.IsBestSeller, p.IsNewArrival, p.OilConcentration,
           p.LongevityText, p.IsCrueltyFree, p.DisplayOrder, p.SeoTitle, p.SeoDescription, p.IsActive, p.IsDeleted,
           p.CreatedDate, p.UpdatedDate,
           fn.TopNotes AS NotesTop, fn.HeartNotes AS NotesHeart, fn.BaseNotes AS NotesBase,
           ps.SalePrice AS Price, ps.SizeName AS Volume, ps.StockQuantity
    FROM Products p
    INNER JOIN ProductCategories pc ON p.ProductId = pc.ProductId
    LEFT JOIN FragranceNotes fn ON p.ProductId = fn.ProductId
    OUTER APPLY (
        SELECT TOP 1 SalePrice, SizeName, StockQuantity 
        FROM ProductSizes 
        WHERE ProductId = p.ProductId AND IsActive = 1
        ORDER BY SalePrice ASC
    ) ps
    WHERE pc.CategoryId = @CategoryId AND p.IsDeleted = 0
    ORDER BY p.ProductName;
END;
GO

CREATE OR ALTER PROCEDURE sp_AddProduct
    @Name NVARCHAR(150),
    @Description NVARCHAR(MAX),
    @Price DECIMAL(18,2),
    @ImageUrl NVARCHAR(255),
    @CategoryId INT,
    @Volume NVARCHAR(50),
    @NotesTop NVARCHAR(200),
    @NotesHeart NVARCHAR(200),
    @NotesBase NVARCHAR(200),
    @LongevityRating FLOAT,
    @SillageRating FLOAT,
    @StockQuantity INT,
    @IsFeatured BIT
AS
BEGIN
    DECLARE @ProductId INT;
    DECLARE @Slug NVARCHAR(150);
    SET @Slug = LOWER(REPLACE(REPLACE(@Name, ' ', '-'), '''', ''));

    INSERT INTO Products (ProductName, Slug, ShortDescription, FullDescription, GenderType, ProductBadge, IsFeatured, OilConcentration, LongevityText, IsCrueltyFree, DisplayOrder, IsActive, IsDeleted, CreatedDate, UpdatedDate)
    VALUES (@Name, @Slug, SUBSTRING(@Description, 1, 300), @Description, 'Unisex', NULL, @IsFeatured, '30%', '8-12 Hours', 1, 0, 1, 0, GETDATE(), GETDATE());
    SET @ProductId = SCOPE_IDENTITY();

    -- Insert into ProductSizes
    INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity, IsActive)
    VALUES (@ProductId, @Volume, 'SKU-' + CAST(@ProductId AS VARCHAR(10)) + '-' + @Volume, @Price * 1.25, @Price, @StockQuantity, 1);

    -- Insert into FragranceNotes
    INSERT INTO FragranceNotes (ProductId, TopNotes, HeartNotes, BaseNotes)
    VALUES (@ProductId, @NotesTop, @NotesHeart, @NotesBase);

    -- Insert into ProductCategories
    INSERT INTO ProductCategories (ProductId, CategoryId)
    VALUES (@ProductId, @CategoryId);

    -- Insert into ProductImages
    INSERT INTO ProductImages (ProductId, ImageUrl, IsPrimary, DisplayOrder)
    VALUES (@ProductId, @ImageUrl, 1, 1);

    SELECT @ProductId AS NewId;
END;
GO

CREATE OR ALTER PROCEDURE sp_UpdateProduct
    @Id INT,
    @Name NVARCHAR(150),
    @Description NVARCHAR(MAX),
    @Price DECIMAL(18,2),
    @ImageUrl NVARCHAR(255),
    @CategoryId INT,
    @Volume NVARCHAR(50),
    @NotesTop NVARCHAR(200),
    @NotesHeart NVARCHAR(200),
    @NotesBase NVARCHAR(200),
    @LongevityRating FLOAT,
    @SillageRating FLOAT,
    @StockQuantity INT,
    @IsFeatured BIT
AS
BEGIN
    UPDATE Products
    SET ProductName = @Name, FullDescription = @Description, IsFeatured = @IsFeatured, UpdatedDate = GETDATE()
    WHERE ProductId = @Id;

    -- Update or Insert ProductSizes
    IF EXISTS(SELECT 1 FROM ProductSizes WHERE ProductId = @Id AND SizeName = @Volume)
    BEGIN
        UPDATE ProductSizes
        SET SalePrice = @Price, StockQuantity = @StockQuantity
        WHERE ProductId = @Id AND SizeName = @Volume;
    END
    ELSE
    BEGIN
        INSERT INTO ProductSizes (ProductId, SizeName, SKU, OriginalPrice, SalePrice, StockQuantity, IsActive)
        VALUES (@Id, @Volume, 'SKU-' + CAST(@Id AS VARCHAR(10)) + '-' + @Volume, @Price * 1.25, @Price, @StockQuantity, 1);
    END;

    -- Update or Insert FragranceNotes
    IF EXISTS(SELECT 1 FROM FragranceNotes WHERE ProductId = @Id)
    BEGIN
        UPDATE FragranceNotes
        SET TopNotes = @NotesTop, HeartNotes = @NotesHeart, BaseNotes = @NotesBase
        WHERE ProductId = @Id;
    END
    ELSE
    BEGIN
        INSERT INTO FragranceNotes (ProductId, TopNotes, HeartNotes, BaseNotes)
        VALUES (@Id, @NotesTop, @NotesHeart, @NotesBase);
    END;

    -- Update ProductCategories
    DELETE FROM ProductCategories WHERE ProductId = @Id;
    INSERT INTO ProductCategories (ProductId, CategoryId) VALUES (@Id, @CategoryId);
END;
GO

CREATE OR ALTER PROCEDURE sp_DeleteProduct
    @Id INT
AS
BEGIN
    UPDATE Products SET IsDeleted = 1 WHERE ProductId = @Id;
END;
GO

-- =============================================
-- USERS / CUSTOMERS PROCEDURES
-- =============================================
CREATE OR ALTER PROCEDURE sp_GetUserById
    @Id INT
AS
BEGIN
    IF EXISTS(SELECT 1 FROM Customers WHERE CustomerId = @Id)
    BEGIN
        SELECT CustomerId AS Id, Email, PasswordHash, FirstName, LastName, Phone, 'Customer' AS Role, CreatedDate AS CreatedAt
        FROM Customers WHERE CustomerId = @Id;
    END
    ELSE
    BEGIN
        SELECT AdminId AS Id, Email, PasswordHash, Username AS FirstName, 'Admin' AS LastName, '' AS Phone, 'Admin' AS Role, CreatedDate AS CreatedAt
        FROM AdminUsers WHERE AdminId = @Id;
    END
END;
GO

CREATE OR ALTER PROCEDURE sp_GetUserByEmail
    @Email NVARCHAR(150)
AS
BEGIN
    IF EXISTS(SELECT 1 FROM Customers WHERE Email = @Email)
    BEGIN
        SELECT CustomerId AS Id, Email, PasswordHash, FirstName, LastName, Phone, 'Customer' AS Role, CreatedDate AS CreatedAt
        FROM Customers WHERE Email = @Email;
    END
    ELSE
    BEGIN
        SELECT AdminId AS Id, Email, PasswordHash, Username AS FirstName, 'Admin' AS LastName, '' AS Phone, 'Admin' AS Role, CreatedDate AS CreatedAt
        FROM AdminUsers WHERE Email = @Email;
    END
END;
GO

CREATE OR ALTER PROCEDURE sp_RegisterUser
    @Email NVARCHAR(150),
    @PasswordHash NVARCHAR(255),
    @FirstName NVARCHAR(100),
    @LastName NVARCHAR(100),
    @Phone NVARCHAR(20),
    @Role NVARCHAR(50)
AS
BEGIN
    IF @Role = 'Admin'
    BEGIN
        INSERT INTO AdminUsers (Username, Email, PasswordHash, IsActive, CreatedDate)
        VALUES (@FirstName, @Email, @PasswordHash, 1, GETDATE());
        SELECT SCOPE_IDENTITY() AS NewId;
    END
    ELSE
    BEGIN
        INSERT INTO Customers (Email, PasswordHash, FirstName, LastName, Phone, IsActive, CreatedDate)
        VALUES (@Email, @PasswordHash, @FirstName, @LastName, @Phone, 1, GETDATE());
        SELECT SCOPE_IDENTITY() AS NewId;
    END
END;
GO

CREATE OR ALTER PROCEDURE sp_ValidateUser
    @Email NVARCHAR(150),
    @PasswordHash NVARCHAR(255)
AS
BEGIN
    IF EXISTS(SELECT 1 FROM Customers WHERE Email = @Email AND PasswordHash = @PasswordHash)
    BEGIN
        SELECT CustomerId AS Id, Email, PasswordHash, FirstName, LastName, Phone, 'Customer' AS Role, CreatedDate AS CreatedAt
        FROM Customers WHERE Email = @Email AND PasswordHash = @PasswordHash;
    END
    ELSE
    BEGIN
        SELECT AdminId AS Id, Email, PasswordHash, Username AS FirstName, 'Admin' AS LastName, '' AS Phone, 'Admin' AS Role, CreatedDate AS CreatedAt
        FROM AdminUsers WHERE Email = @Email AND PasswordHash = @PasswordHash;
    END
END;
GO

-- =============================================
-- CART PROCEDURES
-- =============================================
CREATE OR ALTER PROCEDURE sp_GetCartByUserId
    @UserId INT
AS
BEGIN
    DECLARE @CartId INT;
    SELECT @CartId = CartId FROM Cart WHERE CustomerId = @UserId;
    IF @CartId IS NULL
    BEGIN
        INSERT INTO Cart (CustomerId, CreatedDate, UpdatedDate) VALUES (@UserId, GETDATE(), GETDATE());
        SET @CartId = SCOPE_IDENTITY();
    END

    SELECT ci.CartItemId AS Id, c.CustomerId AS UserId, ci.ProductId, ci.Quantity, ps.SizeName AS SelectedVolume, ci.CreatedDate AS AddedAt,
           p.ProductName AS ProductName, ps.SalePrice AS Price, p.ImageUrl
    FROM CartItems ci
    INNER JOIN Cart c ON ci.CartId = c.CartId
    INNER JOIN Products p ON ci.ProductId = p.ProductId
    INNER JOIN ProductSizes ps ON ci.ProductSizeId = ps.ProductSizeId
    WHERE c.CustomerId = @UserId
    ORDER BY ci.CreatedDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_AddCartItem
    @UserId INT,
    @ProductId INT,
    @Quantity INT,
    @SelectedVolume NVARCHAR(50)
AS
BEGIN
    DECLARE @CartId INT;
    SELECT @CartId = CartId FROM Cart WHERE CustomerId = @UserId;
    IF @CartId IS NULL
    BEGIN
        INSERT INTO Cart (CustomerId, CreatedDate, UpdatedDate) VALUES (@UserId, GETDATE(), GETDATE());
        SET @CartId = SCOPE_IDENTITY();
    END

    DECLARE @ProductSizeId INT;
    SELECT @ProductSizeId = ProductSizeId FROM ProductSizes WHERE ProductId = @ProductId AND SizeName = @SelectedVolume;
    IF @ProductSizeId IS NULL
    BEGIN
        SELECT TOP 1 @ProductSizeId = ProductSizeId FROM ProductSizes WHERE ProductId = @ProductId;
    END

    IF EXISTS(SELECT 1 FROM CartItems WHERE CartId = @CartId AND ProductId = @ProductId AND ProductSizeId = @ProductSizeId)
    BEGIN
        UPDATE CartItems
        SET Quantity = Quantity + @Quantity
        WHERE CartId = @CartId AND ProductId = @ProductId AND ProductSizeId = @ProductSizeId;
    END
    ELSE
    BEGIN
        INSERT INTO CartItems (CartId, ProductId, ProductSizeId, Quantity, CreatedDate)
        VALUES (@CartId, @ProductId, @ProductSizeId, @Quantity, GETDATE());
    END;
END;
GO

CREATE OR ALTER PROCEDURE sp_UpdateCartItemQuantity
    @CartItemId INT,
    @Quantity INT
AS
BEGIN
    UPDATE CartItems
    SET Quantity = @Quantity
    WHERE CartItemId = @CartItemId;
END;
GO

CREATE OR ALTER PROCEDURE sp_RemoveCartItem
    @CartItemId INT
AS
BEGIN
    DELETE FROM CartItems WHERE CartItemId = @CartItemId;
END;
GO

CREATE OR ALTER PROCEDURE sp_ClearCart
    @UserId INT
AS
BEGIN
    DECLARE @CartId INT;
    SELECT @CartId = CartId FROM Cart WHERE CustomerId = @UserId;
    IF @CartId IS NOT NULL
    BEGIN
        DELETE FROM CartItems WHERE CartId = @CartId;
    END;
END;
GO

-- =============================================
-- ORDERS PROCEDURES
-- =============================================
CREATE OR ALTER PROCEDURE sp_GetOrderById
    @Id INT
AS
BEGIN
    SELECT OrderId AS Id, CustomerId AS UserId, OrderNumber, OrderDate, SubTotal, CouponDiscount, ShippingCharge, TaxAmount, TotalAmount, Status, PaymentStatus, PaymentMethod, ShippingAddress, City, PostalCode, Country, TransactionId, RazorpayOrderId, RazorpayPaymentId, RazorpaySignature, PaymentDate
    FROM Orders WHERE OrderId = @Id;
END;
GO

CREATE OR ALTER PROCEDURE sp_GetOrdersByUserId
    @UserId INT
AS
BEGIN
    SELECT OrderId AS Id, CustomerId AS UserId, OrderNumber, OrderDate, SubTotal, CouponDiscount, ShippingCharge, TaxAmount, TotalAmount, Status, PaymentStatus, PaymentMethod, ShippingAddress, City, PostalCode, Country, TransactionId, RazorpayOrderId, RazorpayPaymentId, RazorpaySignature, PaymentDate
    FROM Orders WHERE CustomerId = @UserId ORDER BY OrderDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_GetAllOrders
AS
BEGIN
    SELECT OrderId AS Id, CustomerId AS UserId, OrderNumber, OrderDate, SubTotal, CouponDiscount, ShippingCharge, TaxAmount, TotalAmount, Status, PaymentStatus, PaymentMethod, ShippingAddress, City, PostalCode, Country, TransactionId, RazorpayOrderId, RazorpayPaymentId, RazorpaySignature, PaymentDate
    FROM Orders ORDER BY OrderDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_CreateOrder
    @UserId INT,
    @SubTotal DECIMAL(18,2),
    @CouponDiscount DECIMAL(18,2),
    @ShippingCharge DECIMAL(18,2),
    @TaxAmount DECIMAL(18,2),
    @TotalAmount DECIMAL(18,2),
    @ShippingAddress NVARCHAR(255),
    @City NVARCHAR(100),
    @PostalCode NVARCHAR(20),
    @Country NVARCHAR(100),
    @PaymentMethod NVARCHAR(100),
    @Status NVARCHAR(50),
    @PaymentStatus NVARCHAR(50)
AS
BEGIN
    DECLARE @Today NVARCHAR(8) = CONVERT(NVARCHAR(8), GETDATE(), 112);
    DECLARE @Prefix NVARCHAR(50) = 'SEYARA-' + @Today + '-';
    DECLARE @NextNo INT;
    DECLARE @OrderNumber NVARCHAR(100);

    -- Find the max sequential order number for today
    SELECT @NextNo = ISNULL(MAX(CAST(RIGHT(OrderNumber, 4) AS INT)), 0) + 1
    FROM Orders WITH (UPDLOCK, HOLDLOCK)
    WHERE OrderNumber LIKE @Prefix + '%';

    SET @OrderNumber = @Prefix + RIGHT('0000' + CAST(@NextNo AS NVARCHAR(10)), 4);

    INSERT INTO Orders (CustomerId, OrderNumber, OrderDate, SubTotal, CouponDiscount, ShippingCharge, TaxAmount, TotalAmount, Status, PaymentStatus, ShippingAddress, City, PostalCode, Country, PaymentMethod)
    VALUES (@UserId, @OrderNumber, GETDATE(), @SubTotal, @CouponDiscount, @ShippingCharge, @TaxAmount, @TotalAmount, @Status, @PaymentStatus, @ShippingAddress, @City, @PostalCode, @Country, @PaymentMethod);
    
    DECLARE @OrderId INT = SCOPE_IDENTITY();

    SELECT @OrderId AS NewId, @OrderNumber AS OrderNumber;
END;
GO

CREATE OR ALTER PROCEDURE sp_CreateOrderDetail
    @OrderId INT,
    @ProductId INT,
    @Quantity INT,
    @UnitPrice DECIMAL(18,2),
    @SelectedVolume NVARCHAR(50)
AS
BEGIN
    DECLARE @ProductSizeId INT;
    SELECT @ProductSizeId = ProductSizeId FROM ProductSizes WHERE ProductId = @ProductId AND SizeName = @SelectedVolume;
    IF @ProductSizeId IS NULL
    BEGIN
        SELECT TOP 1 @ProductSizeId = ProductSizeId FROM ProductSizes WHERE ProductId = @ProductId;
    END

    INSERT INTO OrderItems (OrderId, ProductId, ProductSizeId, Quantity, UnitPrice, TotalPrice)
    VALUES (@OrderId, @ProductId, ISNULL(@ProductSizeId, 0), @Quantity, @UnitPrice, @Quantity * @UnitPrice);
    
    -- Update product stock quantity
    UPDATE ProductSizes
    SET StockQuantity = StockQuantity - @Quantity
    WHERE ProductSizeId = @ProductSizeId;
END;
GO

CREATE OR ALTER PROCEDURE sp_UpdateOrderStatus
    @OrderId INT,
    @Status NVARCHAR(50)
AS
BEGIN
    UPDATE Orders
    SET Status = @Status
    WHERE OrderId = @OrderId;
END;
GO

-- =============================================
-- ORDER DETAILS LOADER (NEWLY ADDED FOR COMPATIBILITY)
-- =============================================
CREATE OR ALTER PROCEDURE sp_GetOrderDetailsByOrderId
    @OrderId INT
AS
BEGIN
    SELECT od.OrderItemId AS Id, od.OrderId, od.ProductId, od.Quantity, od.UnitPrice, ps.SizeName AS SelectedVolume,
           p.ProductName AS Name, p.ImageUrl
    FROM OrderItems od
    INNER JOIN Products p ON od.ProductId = p.ProductId
    INNER JOIN ProductSizes ps ON od.ProductSizeId = ps.ProductSizeId
    WHERE od.OrderId = @OrderId;
END;
GO

-- =============================================
-- FILTERED SEARCH PROCEDURES (CATALOG FILTER ENGINE)
-- =============================================
CREATE OR ALTER PROCEDURE sp_GetFilteredProducts
    @SearchName NVARCHAR(100) = NULL,
    @CategoryId INT = NULL,
    @GenderType NVARCHAR(50) = NULL,
    @MinPrice DECIMAL(18,2) = NULL,
    @MaxPrice DECIMAL(18,2) = NULL,
    @SizeName NVARCHAR(50) = NULL,
    @SortBy NVARCHAR(50) = 'Latest'
AS
BEGIN
    SELECT DISTINCT p.ProductId, p.ProductName, p.Slug, p.InspiredBy, p.ShortDescription, p.FullDescription,
           p.GenderType, p.ProductBadge, p.IsFeatured, p.IsBestSeller, p.IsNewArrival, p.OilConcentration,
           p.LongevityText, p.IsCrueltyFree, p.DisplayOrder, p.SeoTitle, p.SeoDescription, p.IsActive, p.IsDeleted,
           p.CreatedDate, p.UpdatedDate,
           fn.TopNotes AS NotesTop, fn.HeartNotes AS NotesHeart, fn.BaseNotes AS NotesBase,
           ps.SalePrice AS Price, ps.SizeName AS Volume, ps.StockQuantity
    FROM Products p
    INNER JOIN ProductSizes ps ON p.ProductId = ps.ProductId
    LEFT JOIN ProductCategories pc ON p.ProductId = pc.ProductId
    LEFT JOIN FragranceNotes fn ON p.ProductId = fn.ProductId
    WHERE p.IsDeleted = 0
      AND p.IsActive = 1
      AND (@SearchName IS NULL OR p.ProductName LIKE '%' + @SearchName + '%')
      AND (@CategoryId IS NULL OR pc.CategoryId = @CategoryId)
      AND (@GenderType IS NULL OR p.GenderType = @GenderType)
      AND (@SizeName IS NULL OR ps.SizeName = @SizeName)
      AND (@MinPrice IS NULL OR ps.SalePrice >= @MinPrice)
      AND (@MaxPrice IS NULL OR ps.SalePrice <= @MaxPrice)
    ORDER BY 
        CASE WHEN @SortBy = 'PriceLowHigh' THEN ps.SalePrice END ASC,
        CASE WHEN @SortBy = 'PriceHighLow' THEN ps.SalePrice END DESC,
        CASE WHEN @SortBy = 'BestSellers' AND p.IsBestSeller = 1 THEN 0 ELSE 1 END ASC,
        CASE WHEN @SortBy = 'Latest' THEN p.CreatedDate END DESC;
END;
GO


USE SeyaraPerfumeDb;
GO

SELECT COLUMN_NAME
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'Products'
ORDER BY ORDINAL_POSITION;

USE SeyaraPerfumeDb;
GO

SELECT COLUMN_NAME
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'ProductImages'
ORDER BY ORDINAL_POSITION;

SELECT 
    p.ProductId,
    p.ProductName,
    p.ImageUrl
FROM Products p

SELECT 
    p.ProductId,
    p.ProductName,
    ISNULL(pi.ImageUrl, '') AS ImageUrl
FROM Products p
LEFT JOIN ProductImages pi 
    ON p.ProductId = pi.ProductId 
   AND pi.IsPrimary = 1

USE SeyaraPerfumeDb;
GO

CREATE OR ALTER PROCEDURE sp_GetCartByUserId
    @UserId INT
AS
BEGIN
    DECLARE @CartId INT;

    SELECT @CartId = CartId 
    FROM Cart 
    WHERE CustomerId = @UserId;

    IF @CartId IS NULL
    BEGIN
        INSERT INTO Cart (CustomerId, CreatedDate, UpdatedDate) 
        VALUES (@UserId, GETDATE(), GETDATE());

        SET @CartId = SCOPE_IDENTITY();
    END

    SELECT 
        ci.CartItemId AS Id, 
        c.CustomerId AS UserId, 
        ci.ProductId, 
        ci.Quantity, 
        ps.SizeName AS SelectedVolume, 
        ci.CreatedDate AS AddedAt,
        p.ProductName AS ProductName, 
        ps.SalePrice AS Price, 
        ISNULL(pi.ImageUrl, '') AS ImageUrl
    FROM CartItems ci
    INNER JOIN Cart c 
        ON ci.CartId = c.CartId
    INNER JOIN Products p 
        ON ci.ProductId = p.ProductId
    INNER JOIN ProductSizes ps 
        ON ci.ProductSizeId = ps.ProductSizeId
    LEFT JOIN ProductImages pi
        ON p.ProductId = pi.ProductId
       AND pi.IsPrimary = 1
    WHERE c.CustomerId = @UserId
    ORDER BY ci.CreatedDate DESC;
END;
GO

USE SeyaraPerfumeDb;
GO

CREATE OR ALTER PROCEDURE sp_GetOrderDetailsByOrderId
    @OrderId INT
AS
BEGIN
    SELECT 
        od.OrderItemId AS Id, 
        od.OrderId, 
        od.ProductId, 
        od.Quantity, 
        od.UnitPrice, 
        ps.SizeName AS SelectedVolume,
        p.ProductName AS Name, 
        ISNULL(pi.ImageUrl, '') AS ImageUrl
    FROM OrderItems od
    INNER JOIN Products p 
        ON od.ProductId = p.ProductId
    INNER JOIN ProductSizes ps 
        ON od.ProductSizeId = ps.ProductSizeId
    LEFT JOIN ProductImages pi
        ON p.ProductId = pi.ProductId
       AND pi.IsPrimary = 1
    WHERE od.OrderId = @OrderId;
END;
GO

USE SeyaraPerfumeDb;
GO

CREATE OR ALTER PROCEDURE sp_GetFilteredProducts
    @SearchName NVARCHAR(100) = NULL,
    @CategoryId INT = NULL,
    @GenderType NVARCHAR(50) = NULL,
    @MinPrice DECIMAL(18,2) = NULL,
    @MaxPrice DECIMAL(18,2) = NULL,
    @SizeName NVARCHAR(50) = NULL,
    @SortBy NVARCHAR(50) = 'Latest'
AS
BEGIN
    SELECT 
        p.ProductId, 
        p.ProductName, 
        p.Slug, 
        p.InspiredBy, 
        p.ShortDescription, 
        p.FullDescription,
        p.GenderType, 
        p.ProductBadge, 
        p.IsFeatured, 
        p.IsBestSeller, 
        p.IsNewArrival, 
        p.OilConcentration,
        p.LongevityText, 
        p.IsCrueltyFree, 
        p.DisplayOrder, 
        p.SeoTitle, 
        p.SeoDescription, 
        p.IsActive, 
        p.IsDeleted,
        p.CreatedDate, 
        p.UpdatedDate,
        fn.TopNotes AS NotesTop, 
        fn.HeartNotes AS NotesHeart, 
        fn.BaseNotes AS NotesBase,
        ps.SalePrice AS Price, 
        ps.SizeName AS Volume, 
        ps.StockQuantity,
        ISNULL(pi.ImageUrl, '') AS ImageUrl
    FROM Products p
    OUTER APPLY
    (
        SELECT TOP 1 
            ProductSizeId,
            SalePrice,
            SizeName,
            StockQuantity
        FROM ProductSizes
        WHERE ProductId = p.ProductId
          AND IsActive = 1
          AND (@SizeName IS NULL OR SizeName = @SizeName)
        ORDER BY SalePrice ASC
    ) ps
    LEFT JOIN ProductCategories pc 
        ON p.ProductId = pc.ProductId
    LEFT JOIN FragranceNotes fn 
        ON p.ProductId = fn.ProductId
    LEFT JOIN ProductImages pi
        ON p.ProductId = pi.ProductId
       AND pi.IsPrimary = 1
    WHERE p.IsDeleted = 0
      AND p.IsActive = 1
      AND (@SearchName IS NULL OR p.ProductName LIKE '%' + @SearchName + '%')
      AND (@CategoryId IS NULL OR pc.CategoryId = @CategoryId)
      AND (@GenderType IS NULL OR p.GenderType = @GenderType)
      AND (@MinPrice IS NULL OR ps.SalePrice >= @MinPrice)
      AND (@MaxPrice IS NULL OR ps.SalePrice <= @MaxPrice)
    ORDER BY 
        CASE WHEN @SortBy = 'PriceLowHigh' THEN ps.SalePrice END ASC,
        CASE WHEN @SortBy = 'PriceHighLow' THEN ps.SalePrice END DESC,
        CASE WHEN @SortBy = 'BestSellers' AND p.IsBestSeller = 1 THEN 0 ELSE 1 END ASC,
        CASE WHEN @SortBy = 'Latest' THEN p.CreatedDate END DESC;
END;
GO

USE SeyaraPerfumeDb;
GO

EXEC sp_GetCartByUserId @UserId = 1;
EXEC sp_GetFilteredProducts 
    @SearchName = NULL,
    @CategoryId = NULL,
    @GenderType = NULL,
    @MinPrice = NULL,
    @MaxPrice = NULL,
    @SizeName = NULL,
    @SortBy = 'Latest';

USE SeyaraPerfumeDb;
GO

SELECT CustomerId, FirstName, LastName, Email
FROM Customers
ORDER BY CustomerId;


USE SeyaraPerfumeDb;
GO

INSERT INTO Customers
(
    FirstName,
    LastName,
    Email,
    Phone,
    PasswordHash,
    IsActive,
    CreatedDate
)
VALUES
(
    'Test',
    'Customer',
    'testcustomer@seyara.com',
    '9999999999',
    'test123',
    1,
    GETDATE()
);
GO

SELECT CustomerId, FirstName, LastName, Email
FROM Customers
ORDER BY CustomerId;

EXEC sp_GetCartByUserId @UserId = 1;

USE SeyaraPerfumeDb;
GO

SELECT CustomerId, FirstName, LastName, Email
FROM Customers
ORDER BY CustomerId;

SELECT CartId, CustomerId, CreatedDate
FROM Cart
ORDER BY CartId;

USE SeyaraPerfumeDb;
GO

EXEC sp_AddCartItem 
    @UserId = 1,
    @ProductId = 1,
    @Quantity = 1,
    @SelectedVolume = '50ml';
GO

EXEC sp_GetCartByUserId 
    @UserId = 1;
GO

USE SeyaraPerfumeDb;
GO

SELECT CategoryId, CategoryName
FROM Categories
ORDER BY CategoryId;


SELECT 
    pc.ProductId,
    p.ProductName,
    pc.CategoryId,
    c.CategoryName
FROM ProductCategories pc
LEFT JOIN Products p ON pc.ProductId = p.ProductId
LEFT JOIN Categories c ON pc.CategoryId = c.CategoryId
ORDER BY pc.ProductId;