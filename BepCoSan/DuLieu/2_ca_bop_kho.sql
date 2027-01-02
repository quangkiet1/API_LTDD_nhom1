-- MẪU THÊM MỘT MÓN MỚI. Chép file này, đổi tên file rồi sửa 4 phần bên dưới.
-- Chạy SAU du_lieu_mon_viet.sql.
-- Trong SSMS: chọn đúng database ở ô thả xuống cạnh nút Execute trước khi chạy.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- 1. Chỉ thêm nguyên liệu CHƯA có trong danh mục. Có đủ rồi thì xóa phần này.
INSERT INTO Ingredients (IngredientId, Name, [Group], Unit) VALUES
(N'ca_bop', N'Cá bớp', N'Cá và hải sản', N'g');

-- 2. Thông tin món
INSERT INTO Recipes (RecipeId, Name, Category, CookTimeMinutes, Servings, Difficulty, Description, ImageAsset) VALUES
(N'ca_bop_kho', N'Cá bớp kho', N'Món kho', 45, 4, N'Dễ', N'Cá bớp kho đậm vị với tiêu, ớt và hành lá.', N'images/ca_bop_kho.jpg');

-- 3. Định lượng cho đủ 4 người. Mã phải có trong danh mục.
INSERT INTO RecipeIngredients (RecipeId, IngredientId, Quantity) VALUES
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
INSERT INTO RecipeSteps (RecipeId, StepOrder, Content) VALUES
(N'ca_bop_kho', 1, N'Rửa sạch cá, để ráo. Băm hành tím và tỏi, cắt lát ớt, thái nhỏ hành lá.'),
(N'ca_bop_kho', 2, N'Ướp cá với nước mắm, đường, tiêu và một nửa hành tím trong 15 phút.'),
(N'ca_bop_kho', 3, N'Đun nóng dầu ăn, phi thơm tỏi và phần hành tím còn lại, xếp cá cùng nước ướp vào nồi.'),
(N'ca_bop_kho', 4, N'Thêm nước xâm xấp mặt cá và ớt, kho lửa nhỏ khoảng 20 phút đến khi cá chín hẳn và nước sánh lại.'),
(N'ca_bop_kho', 5, N'Rắc hành lá rồi tắt bếp.');

COMMIT TRANSACTION;
PRINT N'Đã thêm món Cá bớp kho.';
