-- DỮ LIỆU DEMO để xếp lịch: canh chua cá lóc + rau muống xào tỏi. Chạy sau 3_quy_chuan.sql. Chạy lại nhiều lần được.
-- Số phút là ƯỚC LƯỢNG cho khẩu phần gốc (canh 4 người, rau 3 người), bấm giờ thật rồi sửa ở mục 1.
-- Mục 4 (thành phần chính, phụ) áp dụng cho cả 11 món.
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
(N'canh_chua_ca_loc', 4, N'Đổ nước vào nồi, mỗi người hơn 1 chén (300 ml), vặn lửa lớn và đun sôi.', 1, 2, 8, 3, 10, N'Nước sôi cuộn', 0),
(N'canh_chua_ca_loc', 5, N'Hạ lửa nhỏ. Múc một chén nước sôi dầm me, lọc bỏ hạt rồi đổ nước me lại vào nồi.', 3, 5, 0, 1, 5, N'Me tan hết, nước me không còn hạt', 0),
(N'canh_chua_ca_loc', 6, N'Vặn lửa vừa, thả cá vào nồi.', 1, 2, 3, 2, 2, N'Nước sôi lại, bọt đục nổi lên', 0),
(N'canh_chua_ca_loc', 7, N'Hớt bọt cho nước trong, rồi nấu tiếp cho cá chín.', 1, 2, 7, 2, 3, N'Thịt cá trắng đục, dùng đũa tách ra dễ', 0),
(N'canh_chua_ca_loc', 8, N'Cho thơm, cà chua và đậu bắp vào nấu.', 1, 2, 3, 2, 1, N'Đậu bắp xanh tươi, cà chua vừa mềm', 0),
(N'canh_chua_ca_loc', 9, N'Cho trước 2 phần nước mắm và đường, để lại 1 phần. Khuấy đều rồi nếm, nhạt thì thêm từng chút.', 2, 3, 0, 2, 2, N'Nếm thấy chua ngọt, vừa miệng', 0),
(N'canh_chua_ca_loc', 10, N'Cho giá đỗ vào, tắt bếp, rắc ngò om và ớt lên trên.', 1, 2, 0, 0, 15, N'Giá còn giòn, ngò om còn xanh', 0),
(N'rau_muong_xao_toi', 1, N'Nhặt rau muống, rửa sạch, cắt khúc. Đập dập và băm tỏi.', 8, 14, 0, NULL, 120, N'Không còn cọng già, lá úa; tỏi băm để sẵn trong chén', 0),
(N'rau_muong_xao_toi', 2, N'Đun sôi khoảng 6 chén nước (1,5 lít) với muối.', 1, 1, 10, 3, 10, N'Nước sôi cuộn', 1),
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

-- 2. Kỹ thuật của từng bước, đúng thứ tự làm. Size để trống thì lấy cỡ chuẩn trong từ điển
DELETE FROM RecipeStepTechniques WHERE RecipeId IN (SELECT RecipeId FROM @Buoc);
INSERT INTO RecipeStepTechniques (RecipeId, StepOrder, SortOrder, TechniqueId, IngredientId, Size) VALUES
(N'canh_chua_ca_loc', 1, 1, N'lam_sach_ca', N'ca_loc', NULL),
(N'canh_chua_ca_loc', 1, 2, N'cat_khuc', N'ca_loc', N'dày 3 cm'),
(N'canh_chua_ca_loc', 2, 1, N'cat_mui', N'ca_chua', NULL),
(N'canh_chua_ca_loc', 2, 2, N'thai_lat', N'thom', N'dày 1 cm'),
(N'canh_chua_ca_loc', 2, 3, N'cat_xeo', N'dau_bap', NULL),
(N'canh_chua_ca_loc', 2, 4, N'cat_nho', N'rau_ngo', NULL),
(N'canh_chua_ca_loc', 2, 5, N'thai_lat', N'ot', NULL),
(N'canh_chua_ca_loc', 2, 6, N'bam', N'toi', NULL),
(N'canh_chua_ca_loc', 3, 1, N'phi_thom', N'toi', NULL),
(N'canh_chua_ca_loc', 5, 1, N'dam', N'me', NULL),
(N'canh_chua_ca_loc', 7, 1, N'hot_bot', NULL, NULL),
(N'canh_chua_ca_loc', 9, 1, N'nem_nem', NULL, NULL),
(N'rau_muong_xao_toi', 1, 1, N'nhat_rau', N'rau_muong', NULL),
(N'rau_muong_xao_toi', 1, 2, N'cat_khuc', N'rau_muong', NULL),
(N'rau_muong_xao_toi', 1, 3, N'dap_dap', N'toi', NULL),
(N'rau_muong_xao_toi', 1, 4, N'bam', N'toi', NULL),
(N'rau_muong_xao_toi', 3, 1, N'chan', N'rau_muong', NULL),
(N'rau_muong_xao_toi', 4, 1, N'ngam_lanh', N'rau_muong', NULL),
(N'rau_muong_xao_toi', 5, 1, N'phi_thom', N'toi', NULL),
(N'rau_muong_xao_toi', 6, 1, N'xao', N'rau_muong', NULL);

-- Cỡ cắt riêng thì có cách so sánh và hình riêng, để số đo trong hình luôn đúng với món
UPDATE RecipeStepTechniques SET EasySize = N'2 ngón tay khép lại', ImageAsset = N'images/techniques/cat_khuc_ca.png'
WHERE RecipeId = N'canh_chua_ca_loc' AND TechniqueId = N'cat_khuc' AND IngredientId = N'ca_loc';
UPDATE RecipeStepTechniques SET EasySize = N'bề ngang móng tay út', ImageAsset = N'images/techniques/thai_lat_day.png'
WHERE RecipeId = N'canh_chua_ca_loc' AND TechniqueId = N'thai_lat' AND IngredientId = N'thom';

-- Nguyên liệu dùng ở từng bước. Percent: bước này dùng bao nhiêu % định lượng của món
DELETE FROM RecipeStepIngredients WHERE RecipeId IN (SELECT RecipeId FROM @Buoc);
INSERT INTO RecipeStepIngredients (RecipeId, StepOrder, IngredientId, [Percent]) VALUES
(N'canh_chua_ca_loc', 1, N'ca_loc', 100),
(N'canh_chua_ca_loc', 1, N'muoi', 100),
(N'canh_chua_ca_loc', 2, N'ca_chua', 100),
(N'canh_chua_ca_loc', 2, N'thom', 100),
(N'canh_chua_ca_loc', 2, N'dau_bap', 100),
(N'canh_chua_ca_loc', 2, N'gia_do', 100),
(N'canh_chua_ca_loc', 2, N'rau_ngo', 100),
(N'canh_chua_ca_loc', 2, N'ot', 100),
(N'canh_chua_ca_loc', 2, N'toi', 100),
(N'canh_chua_ca_loc', 3, N'dau_an', 100),
(N'canh_chua_ca_loc', 3, N'toi', 100),
(N'canh_chua_ca_loc', 5, N'me', 100),
(N'canh_chua_ca_loc', 6, N'ca_loc', 100),
(N'canh_chua_ca_loc', 8, N'thom', 100),
(N'canh_chua_ca_loc', 8, N'ca_chua', 100),
(N'canh_chua_ca_loc', 8, N'dau_bap', 100),
(N'canh_chua_ca_loc', 9, N'nuoc_mam', 67),
(N'canh_chua_ca_loc', 9, N'duong', 67),
(N'canh_chua_ca_loc', 10, N'gia_do', 100),
(N'canh_chua_ca_loc', 10, N'rau_ngo', 100),
(N'canh_chua_ca_loc', 10, N'ot', 100),
(N'rau_muong_xao_toi', 1, N'rau_muong', 100),
(N'rau_muong_xao_toi', 1, N'toi', 100),
(N'rau_muong_xao_toi', 2, N'muoi', 100),
(N'rau_muong_xao_toi', 3, N'rau_muong', 100),
(N'rau_muong_xao_toi', 4, N'rau_muong', 100),
(N'rau_muong_xao_toi', 5, N'dau_an', 100),
(N'rau_muong_xao_toi', 5, N'toi', 50),
(N'rau_muong_xao_toi', 6, N'rau_muong', 100),
(N'rau_muong_xao_toi', 6, N'dau_hao', 100),
(N'rau_muong_xao_toi', 6, N'nuoc_mam', 100),
(N'rau_muong_xao_toi', 7, N'toi', 50);

-- 3. Thời gian chung của món = nấu nhanh, một mình món đó
UPDATE Recipes SET CookTimeMinutes = 51 WHERE RecipeId = N'canh_chua_ca_loc';
UPDATE Recipes SET CookTimeMinutes = 18 WHERE RecipeId = N'rau_muong_xao_toi';

-- Nhiều người ăn thì các bước này lâu hơn: sơ chế, đun nước
UPDATE RecipeSteps SET ScalesWithServings = 1
WHERE (RecipeId = N'canh_chua_ca_loc' AND StepOrder IN (1, 2, 4)) OR (RecipeId = N'rau_muong_xao_toi' AND StepOrder = 1);

-- 4. Thành phần phụ (bỏ được, món vẫn ra món) của từng món. Không có trong danh sách này là thành phần chính
DECLARE @Phu TABLE (RecipeId nvarchar(80), IngredientId nvarchar(64));
INSERT INTO @Phu VALUES
(N'thit_kho_trung', N'ot'), (N'thit_kho_trung', N'tieu'), (N'thit_kho_trung', N'hanh_tim'), (N'thit_kho_trung', N'toi'),
(N'ga_kho_sa', N'ot'), (N'ga_kho_sa', N'tieu'), (N'ga_kho_sa', N'hanh_tim'), (N'ga_kho_sa', N'toi'), (N'ga_kho_sa', N'bot_nghe'),
(N'canh_chua_ca_loc', N'ca_chua'), (N'canh_chua_ca_loc', N'thom'), (N'canh_chua_ca_loc', N'dau_bap'), (N'canh_chua_ca_loc', N'gia_do'), (N'canh_chua_ca_loc', N'rau_ngo'), (N'canh_chua_ca_loc', N'toi'), (N'canh_chua_ca_loc', N'ot'), (N'canh_chua_ca_loc', N'dau_an'),
(N'canh_kho_qua_nhoi_thit', N'moc_nhi'), (N'canh_kho_qua_nhoi_thit', N'hanh_tim'), (N'canh_kho_qua_nhoi_thit', N'hanh_la'), (N'canh_kho_qua_nhoi_thit', N'tieu'), (N'canh_kho_qua_nhoi_thit', N'duong'),
(N'rau_muong_xao_toi', N'dau_hao'), (N'rau_muong_xao_toi', N'muoi'),
(N'bo_luc_lac', N'hanh_tay'), (N'bo_luc_lac', N'xa_lach'), (N'bo_luc_lac', N'ca_chua'), (N'bo_luc_lac', N'dua_leo'), (N'bo_luc_lac', N'tieu'), (N'bo_luc_lac', N'chanh'), (N'bo_luc_lac', N'duong'),
(N'trung_chien_hanh', N'hanh_la'), (N'trung_chien_hanh', N'tieu'),
(N'com_chien_lap_xuong', N'trung_ga'), (N'com_chien_lap_xuong', N'hanh_tim'), (N'com_chien_lap_xuong', N'hanh_la'), (N'com_chien_lap_xuong', N'tieu'),
(N'dau_hu_sot_ca_chua', N'hanh_tim'), (N'dau_hu_sot_ca_chua', N'hanh_la'), (N'dau_hu_sot_ca_chua', N'tieu'), (N'dau_hu_sot_ca_chua', N'duong'),
(N'goi_cuon', N'rau_thom'), (N'goi_cuon', N'dau_phong'),
(N'ca_bop_kho', N'ot'), (N'ca_bop_kho', N'tieu'), (N'ca_bop_kho', N'hanh_la'), (N'ca_bop_kho', N'hanh_tim'), (N'ca_bop_kho', N'toi');
UPDATE ri SET IsOptional = CASE WHEN p.IngredientId IS NULL THEN 0 ELSE 1 END
FROM RecipeIngredients ri LEFT JOIN @Phu p ON p.RecipeId = ri.RecipeId AND p.IngredientId = ri.IngredientId
WHERE ri.RecipeId IN (SELECT RecipeId FROM @Phu);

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
