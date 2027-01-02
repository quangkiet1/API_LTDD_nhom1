-- DỮ LIỆU DEMO để xếp lịch: canh chua cá lóc + rau muống xào tỏi. Chạy sau 3_quy_chuan.sql. Chạy lại nhiều lần được.
-- Số phút là ƯỚC LƯỢNG cho khẩu phần gốc (canh 4 người, rau 3 người), bấm giờ thật rồi sửa ở mục 1.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- 1. Các bước. Đổi lửa hoặc có việc sau khi chờ thì tách thành bước mới.
-- Thứ tự số: tay nhanh, tay chậm, chờ, mức lửa, để thêm được. Số cuối: 1 = làm chồng bước trước được
DECLARE @Buoc TABLE (RecipeId nvarchar(80), StepOrder int, Content nvarchar(2000), ActiveFast int, ActiveSlow int, WaitMinutes int,
    HeatLevel int, HoldMinutes int, DoneSign nvarchar(200), CanOverlapPrevious bit);
INSERT INTO @Buoc VALUES
(N'canh_chua_ca_loc', 1, N'Làm sạch cá, chà muối cho bớt tanh, rửa lại và cắt khúc.', 8, 12, 0, NULL, 60, N'Cá hết nhớt, nước rửa trong', 0),
(N'canh_chua_ca_loc', 2, N'Cắt múi cà chua, thái lát thơm, cắt xéo đậu bắp, rửa giá đỗ. Cắt nhỏ ngò om, thái lát ớt, băm tỏi.', 10, 15, 0, NULL, 120, N'Mỗi thứ để riêng một chén, không còn gì phải cắt', 0),
(N'canh_chua_ca_loc', 3, N'Đun nóng dầu ăn, cho tỏi vào phi thơm.', 2, 2, 0, 2, 0, N'Tỏi vàng nhạt và thơm', 0),
(N'canh_chua_ca_loc', 4, N'Thêm khoảng 300 ml nước cho mỗi khẩu phần, vặn lửa lớn và đun sôi.', 1, 2, 8, 3, 10, N'Nước sôi cuộn', 0),
(N'canh_chua_ca_loc', 5, N'Hạ lửa nhỏ. Múc một chén nước sôi dầm me, lọc bỏ hạt rồi đổ nước me lại vào nồi.', 3, 5, 0, 1, 5, N'Me tan hết, nước me không còn hạt', 0),
(N'canh_chua_ca_loc', 6, N'Vặn lửa vừa, thả cá vào nồi.', 1, 2, 3, 2, 2, N'Nước sôi lại, bọt đục nổi lên', 0),
(N'canh_chua_ca_loc', 7, N'Hớt bọt cho nước trong, rồi nấu tiếp cho cá chín.', 1, 2, 7, 2, 3, N'Thịt cá trắng đục, dùng đũa tách ra dễ', 0),
(N'canh_chua_ca_loc', 8, N'Cho thơm, cà chua và đậu bắp vào nấu.', 1, 2, 3, 2, 1, N'Đậu bắp xanh tươi, cà chua vừa mềm', 0),
(N'canh_chua_ca_loc', 9, N'Cho trước 2/3 nước mắm và đường, khuấy đều rồi nếm. Nhạt thì thêm từng chút.', 2, 3, 0, 2, 2, N'Nếm thấy chua ngọt, vừa miệng', 0),
(N'canh_chua_ca_loc', 10, N'Cho giá đỗ vào, tắt bếp, rắc ngò om và ớt lên trên.', 1, 2, 0, 0, 15, N'Giá còn giòn, ngò om còn xanh', 0),
(N'rau_muong_xao_toi', 1, N'Nhặt rau muống, rửa sạch, cắt khúc. Đập dập và băm tỏi.', 8, 14, 0, NULL, 120, N'Không còn cọng già, lá úa; tỏi băm để sẵn trong chén', 0),
(N'rau_muong_xao_toi', 2, N'Đun sôi khoảng 1,5 lít nước với muối.', 1, 1, 10, 3, 10, N'Nước sôi cuộn', 1),
(N'rau_muong_xao_toi', 3, N'Thả rau vào chần 30 giây rồi vớt ra.', 1, 1, 0, 3, 0, N'Rau chuyển xanh đậm, cọng còn cứng', 0),
(N'rau_muong_xao_toi', 4, N'Tắt bếp. Ngâm rau vào nước lạnh rồi để ráo.', 1, 2, 0, 0, 60, N'Rau nguội, không còn nhỏ nước', 0),
(N'rau_muong_xao_toi', 5, N'Đun nóng dầu ăn, phi một nửa tỏi.', 2, 2, 0, 2, 0, N'Tỏi vàng nhạt và thơm', 0),
(N'rau_muong_xao_toi', 6, N'Vặn lửa lớn, cho rau vào xào cùng dầu hào và nước mắm.', 2, 2, 0, 3, 0, N'Rau xanh bóng, thấm gia vị, cọng còn giòn', 0),
(N'rau_muong_xao_toi', 7, N'Cho phần tỏi còn lại vào, đảo đều rồi tắt bếp.', 1, 1, 0, 0, 5, N'Thơm mùi tỏi, rau chưa ra nhiều nước', 0);

-- Sửa bước đã có, thêm bước chưa có. Không xóa hết rồi thêm lại, vì buổi nấu cũ còn trỏ tới các bước này
UPDATE s SET Content = b.Content, ActiveFast = b.ActiveFast, ActiveSlow = b.ActiveSlow, WaitMinutes = b.WaitMinutes,
    HeatLevel = b.HeatLevel, HoldMinutes = b.HoldMinutes, DoneSign = b.DoneSign, CanOverlapPrevious = b.CanOverlapPrevious
FROM RecipeSteps s JOIN @Buoc b ON b.RecipeId = s.RecipeId AND b.StepOrder = s.StepOrder;
INSERT INTO RecipeSteps (RecipeId, StepOrder, Content, ActiveFast, ActiveSlow, WaitMinutes, HeatLevel, HoldMinutes, DoneSign, CanOverlapPrevious)
SELECT * FROM @Buoc b WHERE NOT EXISTS (SELECT 1 FROM RecipeSteps s WHERE s.RecipeId = b.RecipeId AND s.StepOrder = b.StepOrder);

-- 2. Bước nào dùng kỹ thuật nào
DELETE FROM RecipeStepTechniques WHERE RecipeId IN (SELECT RecipeId FROM @Buoc);
INSERT INTO RecipeStepTechniques (RecipeId, StepOrder, TechniqueId) VALUES
(N'canh_chua_ca_loc', 1, N'lam_sach_ca'),
(N'canh_chua_ca_loc', 1, N'cat_khuc'),
(N'canh_chua_ca_loc', 2, N'cat_mui'),
(N'canh_chua_ca_loc', 2, N'thai_lat'),
(N'canh_chua_ca_loc', 2, N'cat_xeo'),
(N'canh_chua_ca_loc', 2, N'cat_nho'),
(N'canh_chua_ca_loc', 2, N'bam'),
(N'canh_chua_ca_loc', 3, N'phi_thom'),
(N'canh_chua_ca_loc', 5, N'dam'),
(N'canh_chua_ca_loc', 7, N'hot_bot'),
(N'canh_chua_ca_loc', 9, N'nem_nem'),
(N'rau_muong_xao_toi', 1, N'nhat_rau'),
(N'rau_muong_xao_toi', 1, N'cat_khuc'),
(N'rau_muong_xao_toi', 1, N'dap_dap'),
(N'rau_muong_xao_toi', 1, N'bam'),
(N'rau_muong_xao_toi', 3, N'chan'),
(N'rau_muong_xao_toi', 4, N'ngam_lanh'),
(N'rau_muong_xao_toi', 5, N'phi_thom'),
(N'rau_muong_xao_toi', 6, N'xao');

-- 3. Thời gian chung của món = nấu nhanh, một mình món đó
UPDATE Recipes SET CookTimeMinutes = 51 WHERE RecipeId = N'canh_chua_ca_loc';
UPDATE Recipes SET CookTimeMinutes = 18 WHERE RecipeId = N'rau_muong_xao_toi';

-- 4. Nguyên liệu thiếu vẫn nấu được, áp dụng cho mọi món
UPDATE RecipeIngredients SET IsOptional = 1 WHERE IngredientId IN (N'ot', N'hanh_la', N'rau_ngo', N'tieu');

-- 5. Nguyên liệu thay thế. Ratio: 1 đơn vị gốc đổi ra bao nhiêu đơn vị thay
DECLARE @Thay TABLE (IngredientId nvarchar(64), SubstituteId nvarchar(64), Ratio decimal(10,4), Note nvarchar(200));
INSERT INTO @Thay VALUES
(N'me', N'chanh', 0.05, N'40 g me đổi thành 2 quả chanh. Vắt chanh sau khi tắt bếp để không bị đắng.'),
(N'dau_hao', N'nuoc_mam', 0.5, N'Nước mắm mặn hơn nên chỉ dùng một nửa.'),
(N'hanh_tim', N'toi', 0.5, N'Tỏi nồng hơn nên dùng một nửa.');
INSERT INTO IngredientSubstitutes (IngredientId, SubstituteId, Ratio, Note)
SELECT t.* FROM @Thay t
WHERE NOT EXISTS (SELECT 1 FROM IngredientSubstitutes s WHERE s.IngredientId = t.IngredientId AND s.SubstituteId = t.SubstituteId)
  AND EXISTS (SELECT 1 FROM Ingredients i WHERE i.IngredientId = t.IngredientId)
  AND EXISTS (SELECT 1 FROM Ingredients i WHERE i.IngredientId = t.SubstituteId);

COMMIT TRANSACTION;
PRINT N'Đã nạp dữ liệu demo canh chua và rau muống.';
