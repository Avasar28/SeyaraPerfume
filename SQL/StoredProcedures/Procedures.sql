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

-- sp_AddProduct: requires QUOTED_IDENTIFIER ON for ProductSizes computed column (DiscountPercentage)
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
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

-- sp_UpdateProduct: requires QUOTED_IDENTIFIER ON for ProductSizes computed column (DiscountPercentage)
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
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
           p.ProductName AS ProductName, ps.SalePrice AS Price, ISNULL(pi.ImageUrl, '') AS ImageUrl
    FROM CartItems ci
    INNER JOIN Cart c ON ci.CartId = c.CartId
    INNER JOIN Products p ON ci.ProductId = p.ProductId
    INNER JOIN ProductSizes ps ON ci.ProductSizeId = ps.ProductSizeId
    LEFT JOIN ProductImages pi ON p.ProductId = pi.ProductId AND pi.IsPrimary = 1
    WHERE c.CustomerId = @UserId
    ORDER BY ci.CreatedDate DESC;
END;
GO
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
    SELECT OrderId AS Id, CustomerId AS UserId, OrderNumber, OrderDate, SubTotal, CouponDiscount, ShippingCharge, TaxAmount, TotalAmount, Status, PaymentStatus, PaymentMethod, ShippingAddress, City, PostalCode, Country, ShippingMethod, TrackingNumber, TransactionId, RazorpayOrderId, RazorpayPaymentId, RazorpaySignature, PaymentDate
    FROM Orders WHERE OrderId = @Id;
END;
GO

CREATE OR ALTER PROCEDURE sp_GetOrdersByUserId
    @UserId INT
AS
BEGIN
    SELECT OrderId AS Id, CustomerId AS UserId, OrderNumber, OrderDate, SubTotal, CouponDiscount, ShippingCharge, TaxAmount, TotalAmount, Status, PaymentStatus, PaymentMethod, ShippingAddress, City, PostalCode, Country, ShippingMethod, TrackingNumber, TransactionId, RazorpayOrderId, RazorpayPaymentId, RazorpaySignature, PaymentDate
    FROM Orders WHERE CustomerId = @UserId ORDER BY OrderDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_GetAllOrders
AS
BEGIN
    SELECT OrderId AS Id, CustomerId AS UserId, OrderNumber, OrderDate, SubTotal, CouponDiscount, ShippingCharge, TaxAmount, TotalAmount, Status, PaymentStatus, PaymentMethod, ShippingAddress, City, PostalCode, Country, ShippingMethod, TrackingNumber, TransactionId, RazorpayOrderId, RazorpayPaymentId, RazorpaySignature, PaymentDate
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

    -- Stock availability guard: raise a descriptive error before the CHECK constraint fires
    DECLARE @CurrentStock INT;
    SELECT @CurrentStock = StockQuantity FROM ProductSizes WHERE ProductSizeId = @ProductSizeId;
    IF @CurrentStock IS NULL OR @CurrentStock < @Quantity
    BEGIN
        RAISERROR('Insufficient stock for ProductSizeId %d. Available: %d, Requested: %d.', 16, 1,
            @ProductSizeId, ISNULL(@CurrentStock, 0), @Quantity);
        RETURN;
    END

    INSERT INTO OrderItems (OrderId, ProductId, ProductSizeId, Quantity, UnitPrice, TotalPrice)
    VALUES (@OrderId, @ProductId, ISNULL(@ProductSizeId, 0), @Quantity, @UnitPrice, @Quantity * @UnitPrice);

    -- Decrement stock (CHECK constraint CK_ProductSizes_StockQuantity ensures >= 0)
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
    DECLARE @CurrentStatus NVARCHAR(50);

    SELECT @CurrentStatus = Status
    FROM Orders
    WHERE OrderId = @OrderId;

    IF @CurrentStatus IS NULL
    BEGIN
        RAISERROR('Order not found.', 16, 1);
        RETURN;
    END

    -- Prevent reopening a cancelled order
    IF @CurrentStatus = 'Cancelled' AND @Status <> 'Cancelled'
    BEGIN
        RAISERROR('Cancelled orders cannot be reopened.', 16, 1);
        RETURN;
    END

    BEGIN TRANSACTION;
    BEGIN TRY
        -- If transitioning to Cancelled and was not already Cancelled, restore stock
        IF @Status = 'Cancelled' AND @CurrentStatus <> 'Cancelled'
        BEGIN
            UPDATE ps
            SET ps.StockQuantity = ps.StockQuantity + item_totals.TotalQuantity
            FROM ProductSizes ps
            INNER JOIN (
                SELECT ProductSizeId, SUM(Quantity) AS TotalQuantity
                FROM OrderItems
                WHERE OrderId = @OrderId
                GROUP BY ProductSizeId
            ) item_totals ON ps.ProductSizeId = item_totals.ProductSizeId;
        END

        UPDATE Orders
        SET Status = @Status
        WHERE OrderId = @OrderId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        
        DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
        DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
        DECLARE @ErrorState INT = ERROR_STATE();
        
        RAISERROR(@ErrorMessage, @ErrorSeverity, @ErrorState);
    END CATCH
END;
GO

CREATE OR ALTER PROCEDURE sp_UpdatePaymentStatus
    @OrderId INT,
    @PaymentStatus NVARCHAR(50)
AS
BEGIN
    UPDATE Orders
    SET PaymentStatus = @PaymentStatus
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
           p.ProductName AS Name, ISNULL(pi.ImageUrl, '') AS ImageUrl
    FROM OrderItems od
    INNER JOIN Products p ON od.ProductId = p.ProductId
    INNER JOIN ProductSizes ps ON od.ProductSizeId = ps.ProductSizeId
    LEFT JOIN ProductImages pi ON p.ProductId = pi.ProductId AND pi.IsPrimary = 1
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
    WITH Deduped AS (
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
            ISNULL(pi.ImageUrl, '') AS ImageUrl,
            -- ROW_NUMBER deduplicates when a product belongs to multiple categories
            ROW_NUMBER() OVER (PARTITION BY p.ProductId ORDER BY p.ProductId) AS RowNum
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
    )
    SELECT
        ProductId, ProductName, Slug, InspiredBy, ShortDescription, FullDescription,
        GenderType, ProductBadge, IsFeatured, IsBestSeller, IsNewArrival, OilConcentration,
        LongevityText, IsCrueltyFree, DisplayOrder, SeoTitle, SeoDescription, IsActive, IsDeleted,
        CreatedDate, UpdatedDate,
        NotesTop, NotesHeart, NotesBase,
        Price, Volume, StockQuantity, ImageUrl
    FROM Deduped
    WHERE RowNum = 1
    ORDER BY 
        CASE WHEN @SortBy = 'PriceLowHigh' THEN Price END ASC,
        CASE WHEN @SortBy = 'PriceHighLow' THEN Price END DESC,
        CASE WHEN @SortBy = 'BestSellers' AND IsBestSeller = 1 THEN 0 ELSE 1 END ASC,
        CASE WHEN @SortBy = 'Latest' THEN CreatedDate END DESC;
END;
GO

CREATE OR ALTER PROCEDURE sp_GetAllCustomers
AS
BEGIN
    SELECT CustomerId AS Id, Email, PasswordHash, FirstName, LastName, Phone, 'Customer' AS Role, CreatedDate AS CreatedAt
    FROM Customers
    ORDER BY CreatedDate DESC;
END;
GO
