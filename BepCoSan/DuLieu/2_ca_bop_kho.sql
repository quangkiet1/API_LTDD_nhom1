-- MẪU THÊM MỘT MÓN MỚI. Chép file này, đổi tên file rồi sửa phần 1 đến 4 bên dưới, giữ nguyên phần 5.
-- Chạy SAU 1_mon_viet.sql. Chạy lại nhiều lần được.
-- Trong SSMS: chọn đúng database ở ô thả xuống cạnh nút Execute trước khi chạy.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- 1. Nguyên liệu CHƯA có trong danh mục. Ghi cả thứ đã có cũng được, file sẽ tự bỏ qua.
DECLARE @NguyenLieu TABLE (IngredientId nvarchar(64) PRIMARY KEY, Name nvarchar(100), [Group] nvarchar(50), Unit nvarchar(10));
INSERT INTO @NguyenLieu VALUES
(N'ca_bop', N'Cá bớp', N'Cá và hải sản', N'g');

-- 2. Thông tin món
DECLARE @Mon TABLE (RecipeId nvarchar(80) PRIMARY KEY, Name nvarchar(150), Category nvarchar(50), CookTimeMinutes int, Servings int,
    Difficulty nvarchar(20), Description nvarchar(500), ImageAsset nvarchar(100));
INSERT INTO @Mon VALUES
(N'ca_bop_kho', N'Cá bớp kho', N'Món kho', 45, 4, N'Dễ', N'Cá bớp kho đậm vị với tiêu, ớt và hành lá.', N'images/ca_bop_kho.jpg');

-- 3. Định lượng cho đủ 4 người. Mã phải có trong danh mục.
DECLARE @DinhLuong TABLE (RecipeId nvarchar(80), IngredientId nvarchar(64), Quantity decimal(10,2), PRIMARY KEY (RecipeId, IngredientId));
INSERT INTO @DinhLuong VALUES
(N'ca_bop_kho', N'ca_bop', 600),
(N'ca_bop_kho', N'nuoc_mam', 50),
(N'ca_bop_kho', N'duong', 25),
(N'ca_bop_kho', N'hanh_tim', 15),
(N'ca_bop_kho', N'toi', 10),
(N'ca_bop_kho', N'ot', 2),
(N'ca_bop_kho', N'tieu', 2),
(N'ca_bop_kho', N'hanh_la', 15),
(N'ca_bop_kho', N'dau_an', 20);

-- 4. Các bước, đánh số liên tục từ 1
DECLARE @Buoc TABLE (RecipeId nvarchar(80), StepOrder int, Content nvarchar(2000), PRIMARY KEY (RecipeId, StepOrder));
INSERT INTO @Buoc VALUES
(N'ca_bop_kho', 1, N'Rửa sạch cá, để ráo. Băm hành tím và tỏi, cắt lát ớt, thái nhỏ hành lá.'),
(N'ca_bop_kho', 2, N'Ướp cá với nước mắm, đường, tiêu và một nửa hành tím trong 15 phút.'),
(N'ca_bop_kho', 3, N'Đun nóng dầu ăn, phi thơm tỏi và phần hành tím còn lại, xếp cá cùng nước ướp vào nồi.'),
(N'ca_bop_kho', 4, N'Thêm nước xâm xấp mặt cá và ớt, kho lửa nhỏ khoảng 20 phút đến khi cá chín hẳn và nước sánh lại.'),
(N'ca_bop_kho', 5, N'Rắc hành lá rồi tắt bếp.');

-- 5. GHI VÀO DATABASE: chỉ thêm thứ còn thiếu, không sửa và không xóa thứ đã có, nên chạy lại nhiều lần được
-- Cùng mã nguyên liệu mà khác đơn vị thì định lượng sẽ sai, nên dừng lại để người nhập xem
IF EXISTS (SELECT 1 FROM Ingredients i JOIN @NguyenLieu n ON n.IngredientId = i.IngredientId WHERE n.Unit <> i.Unit)
BEGIN
    SELECT i.IngredientId, i.Unit AS DonViTrongDatabase, n.Unit AS DonViTrongFile
    FROM Ingredients i JOIN @NguyenLieu n ON n.IngredientId = i.IngredientId WHERE n.Unit <> i.Unit;
    THROW 50001, N'Có nguyên liệu trùng mã nhưng khác đơn vị, chưa thêm gì. Xem bảng kết quả.', 1;
END

INSERT INTO Ingredients (IngredientId, Name, [Group], Unit)
SELECT * FROM @NguyenLieu n WHERE NOT EXISTS (SELECT 1 FROM Ingredients i WHERE i.IngredientId = n.IngredientId);
DECLARE @ThemNguyenLieu int = @@ROWCOUNT;

INSERT INTO Recipes (RecipeId, Name, Category, CookTimeMinutes, Servings, Difficulty, Description, ImageAsset)
SELECT * FROM @Mon m WHERE NOT EXISTS (SELECT 1 FROM Recipes r WHERE r.RecipeId = m.RecipeId);
DECLARE @ThemMon int = @@ROWCOUNT;

-- Món đã có nguyên liệu hay bước nấu thì để nguyên, tránh trộn hai bản công thức vào nhau
INSERT INTO RecipeIngredients (RecipeId, IngredientId, Quantity)
SELECT * FROM @DinhLuong d WHERE NOT EXISTS (SELECT 1 FROM RecipeIngredients r WHERE r.RecipeId = d.RecipeId);

INSERT INTO RecipeSteps (RecipeId, StepOrder, Content)
SELECT * FROM @Buoc b WHERE NOT EXISTS (SELECT 1 FROM RecipeSteps r WHERE r.RecipeId = b.RecipeId);

COMMIT TRANSACTION;
PRINT CONCAT(N'Đã thêm ', @ThemMon, N' món, ', @ThemNguyenLieu, N' nguyên liệu. Thứ đã có sẵn thì giữ nguyên.');
