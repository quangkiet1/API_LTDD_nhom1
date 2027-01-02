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
(N'canh_chua_ca_loc', 1, N'Sơ chế cá', 8, 12, 0, NULL, 60, NULL, 0),
(N'canh_chua_ca_loc', 2, N'Sơ chế rau củ', 12, 18, 0, NULL, 120, NULL, 1),
(N'canh_chua_ca_loc', 3, N'Phi tỏi', 2, 2, 0, 2, 0, NULL, 0),
(N'canh_chua_ca_loc', 4, N'Đun nước', 1, 2, 8, 3, 10, NULL, 0),
(N'canh_chua_ca_loc', 5, N'Pha nước me', 3, 5, 0, 1, 5, NULL, 0),
(N'canh_chua_ca_loc', 6, N'Thả cá', 1, 2, 3, 2, 2, NULL, 0),
(N'canh_chua_ca_loc', 7, N'Nấu cá chín', 1, 2, 7, 2, 3, NULL, 0),
(N'canh_chua_ca_loc', 8, N'Cho rau củ', 1, 2, 3, 2, 1, NULL, 0),
(N'canh_chua_ca_loc', 9, N'Nêm nếm', 2, 3, 0, 2, 2, NULL, 0),
(N'canh_chua_ca_loc', 10, N'Tắt bếp', 1, 2, 0, 0, 15, NULL, 0),
(N'rau_muong_xao_toi', 1, N'Sơ chế rau và tỏi', 10, 16, 0, NULL, 120, NULL, 0),
(N'rau_muong_xao_toi', 2, N'Đun nước chần rau', 1, 1, 10, 3, 10, NULL, 1),
(N'rau_muong_xao_toi', 3, N'Chần rau', 1, 1, 0, 3, 0, NULL, 0),
(N'rau_muong_xao_toi', 4, N'Làm nguội rau', 1, 2, 0, 0, 60, NULL, 0),
(N'rau_muong_xao_toi', 5, N'Phi tỏi', 2, 2, 0, 2, 0, NULL, 0),
(N'rau_muong_xao_toi', 6, N'Xào rau', 2, 2, 0, 3, 0, NULL, 0),
(N'rau_muong_xao_toi', 7, N'Tắt bếp', 1, 1, 0, 0, 5, NULL, 0);

-- Sửa bước đã có, thêm bước chưa có. Không xóa hết rồi thêm lại, vì buổi nấu cũ còn trỏ tới các bước này
UPDATE s SET Content = b.Content, ActiveFast = b.ActiveFast, ActiveSlow = b.ActiveSlow, WaitMinutes = b.WaitMinutes,
    HeatLevel = b.HeatLevel, HoldMinutes = b.HoldMinutes, DoneSign = b.DoneSign, CanOverlapPrevious = b.CanOverlapPrevious
FROM RecipeSteps s JOIN @Buoc b ON b.RecipeId = s.RecipeId AND b.StepOrder = s.StepOrder;
INSERT INTO RecipeSteps (RecipeId, StepOrder, Content, ActiveFast, ActiveSlow, WaitMinutes, HeatLevel, HoldMinutes, DoneSign, CanOverlapPrevious)
SELECT * FROM @Buoc b WHERE NOT EXISTS (SELECT 1 FROM RecipeSteps s WHERE s.RecipeId = b.RecipeId AND s.StepOrder = b.StepOrder);

-- Việc nhỏ trong từng bước, kèm dấu hiệu để biết đã xong. Content của bước lúc này là tên bước.
-- {ca_chua, thom} là tên nguyên liệu: bỏ cà chua thì chỉ còn thơm, bỏ cả hai thì mất luôn việc đó.
-- Cột cuối: bỏ nguyên liệu này thì việc này cũng mất, dù câu không nhắc tên nó
DELETE FROM RecipeStepActions WHERE RecipeId IN (SELECT RecipeId FROM @Buoc);
INSERT INTO RecipeStepActions (RecipeId, StepOrder, SortOrder, Content, DoneSign, NeedsIngredientId) VALUES
(N'canh_chua_ca_loc', 1, 1, N'Cạo sạch nhớt và màng đen trong bụng {ca_loc}.', N'Sờ vào không còn nhớt', NULL),
(N'canh_chua_ca_loc', 1, 2, N'Chà {muoi} lên khắp {ca_loc} cho bớt tanh.', NULL, N'ca_loc'),
(N'canh_chua_ca_loc', 1, 3, N'Rửa {ca_loc} dưới vòi nước.', N'Nước rửa trong', NULL),
(N'canh_chua_ca_loc', 1, 4, N'Cắt khúc {ca_loc}.', N'Mỗi khúc dày bằng 2 ngón tay khép lại', NULL),
(N'canh_chua_ca_loc', 1, 5, N'Rửa dao, thớt và tay bằng xà phòng trước khi đụng vào rau.', NULL, N'ca_loc'),
(N'canh_chua_ca_loc', 2, 1, N'Rửa {ca_chua, thom, dau_bap, ot} dưới vòi nước.', N'Vỏ sạch, không còn đất', NULL),
(N'canh_chua_ca_loc', 2, 2, N'Rửa {gia_do, rau_ngo} trong chậu, nhấc rau ra rồi mới đổ nước, làm 3 lần.', N'Đáy chậu không còn cát', NULL),
(N'canh_chua_ca_loc', 2, 3, N'Cắt múi {ca_chua}.', NULL, NULL),
(N'canh_chua_ca_loc', 2, 4, N'Cắt bỏ mắt rồi thái lát {thom}.', NULL, NULL),
(N'canh_chua_ca_loc', 2, 5, N'Cắt bỏ cuống rồi cắt xéo {dau_bap}.', NULL, NULL),
(N'canh_chua_ca_loc', 2, 6, N'Cắt nhỏ {rau_ngo}.', NULL, NULL),
(N'canh_chua_ca_loc', 2, 7, N'Thái lát {ot}.', NULL, NULL),
(N'canh_chua_ca_loc', 2, 8, N'Băm {toi}.', NULL, N'dau_an'),
(N'canh_chua_ca_loc', 3, 1, N'Đun nóng {dau_an}.', N'Dầu gợn sóng, chưa bốc khói', N'toi'),
(N'canh_chua_ca_loc', 3, 2, N'Cho {toi} vào, đảo liên tục.', N'Tỏi vàng nhạt và thơm', N'dau_an'),
(N'canh_chua_ca_loc', 4, 1, N'Đổ nước từ từ sát thành nồi, mỗi người hơn 1 chén (300 ml).', NULL, NULL),
(N'canh_chua_ca_loc', 4, 2, N'Vặn lửa lớn, đun sôi.', N'Nước sôi cuộn', NULL),
(N'canh_chua_ca_loc', 5, 1, N'Hạ lửa nhỏ, múc ra một chén nước sôi.', NULL, N'me'),
(N'canh_chua_ca_loc', 5, 2, N'Dầm {me} trong chén nước đó cho tan.', N'Me tan hết', NULL),
(N'canh_chua_ca_loc', 5, 3, N'Lọc bỏ hạt rồi đổ nước me vào nồi.', N'Nước me không còn hạt', N'me'),
(N'canh_chua_ca_loc', 6, 1, N'Vặn lửa vừa, thả {ca_loc} vào nồi. Không khuấy để cá khỏi nát.', N'Nước sôi lại, bọt đục nổi lên', NULL),
(N'canh_chua_ca_loc', 7, 1, N'Hớt bọt cho nước trong.', NULL, N'ca_loc'),
(N'canh_chua_ca_loc', 7, 2, N'Nấu tiếp cho {ca_loc} chín.', N'Chỗ dày nhất trắng đục, dùng đũa tách ra dễ', NULL),
(N'canh_chua_ca_loc', 8, 1, N'Cho {thom} vào nồi.', NULL, NULL),
(N'canh_chua_ca_loc', 8, 2, N'Cho {ca_chua} vào nồi.', N'Cà chua vừa mềm', NULL),
(N'canh_chua_ca_loc', 8, 3, N'Cho {dau_bap} vào nồi.', N'Đậu bắp còn xanh, không nhũn', NULL),
(N'canh_chua_ca_loc', 9, 1, N'Cho trước 2 phần {nuoc_mam, duong}, để lại 1 phần.', NULL, NULL),
(N'canh_chua_ca_loc', 9, 2, N'Khuấy đều, chờ 1 phút rồi nếm.', N'Chua ngọt, vừa miệng', NULL),
(N'canh_chua_ca_loc', 9, 3, N'Nhạt thì thêm mỗi lần nửa muỗng cà phê. Mặn thì thêm nước.', NULL, NULL),
(N'canh_chua_ca_loc', 10, 1, N'Cho {gia_do} vào, đảo nhẹ một lượt.', N'Giá còn giòn', NULL),
(N'canh_chua_ca_loc', 10, 2, N'Tắt bếp.', NULL, NULL),
(N'canh_chua_ca_loc', 10, 3, N'Rắc {rau_ngo, ot} lên trên.', NULL, NULL),
(N'rau_muong_xao_toi', 1, 1, N'Nhặt {rau_muong}, bỏ lá úa và cọng già.', N'Bẻ cọng nghe giòn', NULL),
(N'rau_muong_xao_toi', 1, 2, N'Rửa {rau_muong} trong chậu, nhấc rau ra rồi mới đổ nước, làm 3 lần.', N'Đáy chậu không còn cát', NULL),
(N'rau_muong_xao_toi', 1, 3, N'Cắt khúc {rau_muong}.', NULL, NULL),
(N'rau_muong_xao_toi', 1, 4, N'Đập dập rồi băm {toi}.', N'Tỏi để sẵn trong chén', NULL),
(N'rau_muong_xao_toi', 2, 1, N'Đun sôi khoảng 6 chén nước (1,5 lít).', N'Nước sôi cuộn', N'rau_muong'),
(N'rau_muong_xao_toi', 2, 2, N'Cho {muoi} vào nước.', NULL, N'rau_muong'),
(N'rau_muong_xao_toi', 3, 1, N'Thả {rau_muong} vào nước đang sôi, đếm 30 giây rồi vớt ra.', N'Rau xanh đậm, cọng còn cứng', NULL),
(N'rau_muong_xao_toi', 4, 1, N'Tắt bếp.', NULL, N'rau_muong'),
(N'rau_muong_xao_toi', 4, 2, N'Ngâm {rau_muong} vào nước lạnh rồi vớt ra để ráo.', N'Rau nguội, không còn nhỏ nước', NULL),
(N'rau_muong_xao_toi', 5, 1, N'Lau khô chảo, đun nóng {dau_an}.', N'Dầu gợn sóng, chưa bốc khói', NULL),
(N'rau_muong_xao_toi', 5, 2, N'Phi một nửa {toi}, đảo liên tục.', N'Tỏi vàng nhạt và thơm', NULL),
(N'rau_muong_xao_toi', 6, 1, N'Vặn lửa lớn, cho {rau_muong} vào đảo nhanh tay.', NULL, NULL),
(N'rau_muong_xao_toi', 6, 2, N'Cho {dau_hao, nuoc_mam} vào, đảo đều.', N'Rau xanh bóng, cọng còn giòn', NULL),
(N'rau_muong_xao_toi', 7, 1, N'Cho nửa {toi} còn lại vào, đảo đều.', N'Thơm mùi tỏi', NULL),
(N'rau_muong_xao_toi', 7, 2, N'Tắt bếp ngay.', N'Rau chưa ra nhiều nước', NULL);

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
UPDATE Recipes SET CookTimeMinutes = 53 WHERE RecipeId = N'canh_chua_ca_loc';
UPDATE Recipes SET CookTimeMinutes = 18 WHERE RecipeId = N'rau_muong_xao_toi';

-- Nhiều người ăn thì các bước này lâu hơn: sơ chế, đun nước
UPDATE RecipeSteps SET ScalesWithServings = 1
WHERE (RecipeId = N'canh_chua_ca_loc' AND StepOrder IN (1, 2, 4)) OR (RecipeId = N'rau_muong_xao_toi' AND StepOrder = 1);

-- 4. Đồ phụ của từng món, bỏ ra vẫn nấu được. Không có trong danh sách này là thành phần chính, thiếu thì không nấu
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
(N'ca_bop_kho', N'ot'), (N'ca_bop_kho', N'tieu'), (N'ca_bop_kho', N'hanh_la'), (N'ca_bop_kho', N'hanh_tim'), (N'ca_bop_kho', N'toi'),
-- Gia vị nêm: hết thì bỏ ra vẫn nấu được
(N'thit_kho_trung', N'nuoc_mam'), (N'thit_kho_trung', N'duong'),
(N'ga_kho_sa', N'nuoc_mam'), (N'ga_kho_sa', N'duong'),
(N'canh_chua_ca_loc', N'nuoc_mam'), (N'canh_chua_ca_loc', N'duong'), (N'canh_chua_ca_loc', N'muoi'),
(N'canh_kho_qua_nhoi_thit', N'nuoc_mam'), (N'canh_kho_qua_nhoi_thit', N'muoi'),
(N'rau_muong_xao_toi', N'nuoc_mam'),
(N'bo_luc_lac', N'toi'), (N'bo_luc_lac', N'dau_hao'), (N'bo_luc_lac', N'nuoc_tuong'), (N'bo_luc_lac', N'muoi'),
(N'trung_chien_hanh', N'nuoc_mam'),
(N'com_chien_lap_xuong', N'nuoc_mam'),
(N'dau_hu_sot_ca_chua', N'nuoc_mam'),
(N'goi_cuon', N'tuong_den'), (N'goi_cuon', N'toi'), (N'goi_cuon', N'duong'), (N'goi_cuon', N'muoi'),
(N'ca_bop_kho', N'nuoc_mam'), (N'ca_bop_kho', N'duong');
UPDATE ri SET IsOptional = CASE WHEN p.IngredientId IS NULL THEN 0 ELSE 1 END
FROM RecipeIngredients ri LEFT JOIN @Phu p ON p.RecipeId = ri.RecipeId AND p.IngredientId = ri.IngredientId
WHERE ri.RecipeId IN (SELECT RecipeId FROM @Phu);

-- 5. Nguyên liệu thay thế, chỉ dùng cho thành phần phụ. Ratio: 1 đơn vị gốc đổi ra bao nhiêu đơn vị thay
DELETE FROM IngredientSubstitutes WHERE IngredientId = N'me' AND SubstituteId = N'chanh';   -- me là thành phần chính, bản trước có ghi
DECLARE @Thay TABLE (IngredientId nvarchar(64), SubstituteId nvarchar(64), Ratio decimal(10,4), Note nvarchar(200));
INSERT INTO @Thay VALUES
(N'dau_hao', N'nuoc_mam', 0.5, N'Nước mắm mặn hơn nên chỉ dùng một nửa.'),
(N'hanh_tim', N'toi', 0.5, N'Tỏi nồng hơn nên dùng một nửa.');
INSERT INTO IngredientSubstitutes (IngredientId, SubstituteId, Ratio, Note)
SELECT t.* FROM @Thay t
WHERE NOT EXISTS (SELECT 1 FROM IngredientSubstitutes s WHERE s.IngredientId = t.IngredientId AND s.SubstituteId = t.SubstituteId)
  AND EXISTS (SELECT 1 FROM Ingredients i WHERE i.IngredientId = t.IngredientId)
  AND EXISTS (SELECT 1 FROM Ingredients i WHERE i.IngredientId = t.SubstituteId);

COMMIT TRANSACTION;
PRINT N'Đã nạp dữ liệu demo canh chua và rau muống.';
