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
