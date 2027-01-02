-- N1-9: Dữ liệu món Việt cho ứng dụng Bếp Có Sẵn
-- Chạy SAU khi đã Update-Database (đã có đủ 4 bảng).
-- Chạy lại nhiều lần được. Database đã có sẵn một phần thì chỉ thêm phần còn thiếu.
-- Trong SSMS: chọn đúng database ở ô thả xuống cạnh nút Execute trước khi chạy.
SET NOCOUNT ON;
SET XACT_ABORT ON; -- gặp lỗi ở bất kỳ dòng nào thì hủy toàn bộ
BEGIN TRANSACTION;

-- 1. DANH MỤC NGUYÊN LIỆU: thêm trước vì bảng RecipeIngredients tham chiếu tới đây
-- Đơn vị: g (cân), ml (chất lỏng), quả (thứ thường đếm từng quả)
DECLARE @NguyenLieu TABLE (IngredientId nvarchar(64) PRIMARY KEY, Name nvarchar(100), [Group] nvarchar(50), Unit nvarchar(10));
INSERT INTO @NguyenLieu VALUES
(N'thit_ba_chi',  N'Thịt ba chỉ heo',      N'Thịt',           N'g'),
(N'thit_heo_xay', N'Thịt heo xay',         N'Thịt',           N'g'),
(N'thit_bo',      N'Thịt bò thăn',         N'Thịt',           N'g'),
(N'thit_ga',      N'Thịt gà chặt miếng',   N'Thịt',           N'g'),
(N'lap_xuong',    N'Lạp xưởng',            N'Thịt',           N'g'),
(N'ca_loc',       N'Cá lóc',               N'Cá và hải sản',  N'g'),
(N'tom',          N'Tôm tươi',             N'Cá và hải sản',  N'g'),
(N'trung_ga',     N'Trứng gà',             N'Trứng và đậu',   N'quả'),
(N'dau_hu',       N'Đậu hũ',               N'Trứng và đậu',   N'g'),
(N'dau_phong',    N'Đậu phộng rang',       N'Trứng và đậu',   N'g'),
(N'rau_muong',    N'Rau muống',            N'Rau củ quả',     N'g'),
(N'xa_lach',      N'Xà lách',              N'Rau củ quả',     N'g'),
(N'rau_thom',     N'Rau thơm các loại',    N'Rau củ quả',     N'g'),
(N'rau_ngo',      N'Rau ngò om',           N'Rau củ quả',     N'g'),
(N'gia_do',       N'Giá đỗ',               N'Rau củ quả',     N'g'),
(N'dau_bap',      N'Đậu bắp',              N'Rau củ quả',     N'g'),
(N'kho_qua',      N'Khổ qua',              N'Rau củ quả',     N'g'),
(N'thom',         N'Thơm (dứa)',           N'Rau củ quả',     N'g'),
(N'moc_nhi',      N'Nấm mèo khô',          N'Rau củ quả',     N'g'),
(N'hanh_tay',     N'Hành tây',             N'Rau củ quả',     N'g'),
(N'hanh_la',      N'Hành lá',              N'Rau củ quả',     N'g'),
(N'hanh_tim',     N'Hành tím',             N'Rau củ quả',     N'g'),
(N'toi',          N'Tỏi',                  N'Rau củ quả',     N'g'),
(N'sa',           N'Sả',                   N'Rau củ quả',     N'g'),
(N'ca_chua',      N'Cà chua',              N'Rau củ quả',     N'quả'),
(N'dua_leo',      N'Dưa leo',              N'Rau củ quả',     N'quả'),
(N'ot',           N'Ớt',                   N'Rau củ quả',     N'quả'),
(N'chanh',        N'Chanh',                N'Rau củ quả',     N'quả'),
(N'com_nguoi',    N'Cơm nguội',            N'Tinh bột',       N'g'),
(N'bun_tuoi',     N'Bún tươi',             N'Tinh bột',       N'g'),
(N'banh_trang',   N'Bánh tráng cuốn',      N'Tinh bột',       N'g'),
(N'nuoc_mam',     N'Nước mắm',             N'Gia vị',         N'ml'),
(N'nuoc_tuong',   N'Nước tương',           N'Gia vị',         N'ml'),
(N'dau_hao',      N'Dầu hào',              N'Gia vị',         N'ml'),
(N'dau_an',       N'Dầu ăn',               N'Gia vị',         N'ml'),
(N'nuoc_dua',     N'Nước dừa tươi',        N'Gia vị',         N'ml'),
(N'duong',        N'Đường',                N'Gia vị',         N'g'),
(N'muoi',         N'Muối',                 N'Gia vị',         N'g'),
(N'tieu',         N'Tiêu xay',             N'Gia vị',         N'g'),
(N'bot_nghe',     N'Bột nghệ',             N'Gia vị',         N'g'),
(N'me',           N'Me chua',              N'Gia vị',         N'g'),
(N'tuong_den',    N'Tương đen',            N'Gia vị',         N'g');

-- 2. CÔNG THỨC: ImageAsset là đường dẫn ảnh, trùng tên với RecipeId
DECLARE @Mon TABLE (RecipeId nvarchar(80) PRIMARY KEY, Name nvarchar(150), Category nvarchar(50), CookTimeMinutes int, Servings int,
    Difficulty nvarchar(20), Description nvarchar(500), ImageAsset nvarchar(100));
INSERT INTO @Mon VALUES
(N'thit_kho_trung',         N'Thịt kho trứng',          N'Món kho',   105, 4, N'Trung bình', N'Thịt ba chỉ kho mềm với trứng và nước dừa, món quen thuộc ngày Tết miền Nam.', N'images/thit_kho_trung.jpg'),
(N'ga_kho_sa',              N'Gà kho sả',               N'Món kho',   55, 4, N'Dễ',         N'Gà kho đậm vị với sả, ớt và nghệ, ăn cùng cơm trắng.',                        N'images/ga_kho_sa.jpg'),
(N'canh_chua_ca_loc',       N'Canh chua cá lóc',        N'Món canh',  40, 4, N'Trung bình', N'Canh vị chua của me, ngọt của thơm và cá, thơm mùi ngò om.',                  N'images/canh_chua_ca_loc.jpg'),
(N'canh_kho_qua_nhoi_thit', N'Canh khổ qua nhồi thịt',  N'Món canh',  60, 4, N'Trung bình', N'Khổ qua nhồi thịt heo và nấm mèo, nấu mềm trong nước trong.',                 N'images/canh_kho_qua_nhoi_thit.jpg'),
(N'rau_muong_xao_toi',      N'Rau muống xào tỏi',       N'Món xào',   15, 3, N'Dễ',         N'Rau muống xào lửa lớn, giữ màu xanh và độ giòn.',                             N'images/rau_muong_xao_toi.jpg'),
(N'bo_luc_lac',             N'Bò lúc lắc',              N'Món xào',   35, 3, N'Trung bình', N'Thịt bò cắt vuông xào nhanh, ăn kèm xà lách, cà chua và dưa leo.',            N'images/bo_luc_lac.jpg'),
(N'trung_chien_hanh',       N'Trứng chiên hành',        N'Món chiên', 10, 2, N'Dễ',         N'Trứng đánh tan với hành lá, chiên vàng hai mặt.',                             N'images/trung_chien_hanh.jpg'),
(N'com_chien_lap_xuong',    N'Cơm chiên lạp xưởng',     N'Món chiên', 20, 2, N'Dễ',         N'Tận dụng cơm nguội chiên với trứng và lạp xưởng.',                            N'images/com_chien_lap_xuong.jpg'),
(N'dau_hu_sot_ca_chua',     N'Đậu hũ sốt cà chua',      N'Món sốt',   25, 3, N'Dễ',         N'Đậu hũ chiên vàng, rim trong sốt cà chua.',                                   N'images/dau_hu_sot_ca_chua.jpg'),
(N'goi_cuon',               N'Gỏi cuốn tôm thịt',       N'Món cuốn',  60, 4, N'Trung bình', N'Tôm, thịt luộc, bún và rau cuốn bánh tráng, chấm tương đen.',                 N'images/goi_cuon.jpg');

-- 3. ĐỊNH LƯỢNG: mỗi dòng là "món này cần bao nhiêu nguyên liệu này", tính cho đủ số Servings
-- Không ghi đơn vị ở đây vì đơn vị đã nằm trong bảng Ingredients
DECLARE @DinhLuong TABLE (RecipeId nvarchar(80), IngredientId nvarchar(64), Quantity decimal(10,2), PRIMARY KEY (RecipeId, IngredientId));
INSERT INTO @DinhLuong VALUES
(N'thit_kho_trung', N'thit_ba_chi', 600), (N'thit_kho_trung', N'trung_ga', 6),
(N'thit_kho_trung', N'nuoc_dua', 700),    (N'thit_kho_trung', N'nuoc_mam', 60),
(N'thit_kho_trung', N'duong', 30),        (N'thit_kho_trung', N'hanh_tim', 20),
(N'thit_kho_trung', N'toi', 15),          (N'thit_kho_trung', N'ot', 2),
(N'thit_kho_trung', N'tieu', 2),

(N'ga_kho_sa', N'thit_ga', 800), (N'ga_kho_sa', N'sa', 60),
(N'ga_kho_sa', N'ot', 2),        (N'ga_kho_sa', N'toi', 15),
(N'ga_kho_sa', N'hanh_tim', 15), (N'ga_kho_sa', N'nuoc_mam', 50),
(N'ga_kho_sa', N'duong', 20),    (N'ga_kho_sa', N'bot_nghe', 3),
(N'ga_kho_sa', N'tieu', 2),      (N'ga_kho_sa', N'dau_an', 30),

(N'canh_chua_ca_loc', N'ca_loc', 600),  (N'canh_chua_ca_loc', N'ca_chua', 2),
(N'canh_chua_ca_loc', N'thom', 200),    (N'canh_chua_ca_loc', N'dau_bap', 100),
(N'canh_chua_ca_loc', N'gia_do', 100),  (N'canh_chua_ca_loc', N'me', 40),
(N'canh_chua_ca_loc', N'rau_ngo', 20),  (N'canh_chua_ca_loc', N'toi', 10),
(N'canh_chua_ca_loc', N'ot', 1),        (N'canh_chua_ca_loc', N'nuoc_mam', 45),
(N'canh_chua_ca_loc', N'duong', 30),    (N'canh_chua_ca_loc', N'muoi', 5),
(N'canh_chua_ca_loc', N'dau_an', 15),

(N'canh_kho_qua_nhoi_thit', N'kho_qua', 600), (N'canh_kho_qua_nhoi_thit', N'thit_heo_xay', 300),
(N'canh_kho_qua_nhoi_thit', N'moc_nhi', 10),  (N'canh_kho_qua_nhoi_thit', N'hanh_tim', 10),
(N'canh_kho_qua_nhoi_thit', N'hanh_la', 15),  (N'canh_kho_qua_nhoi_thit', N'nuoc_mam', 30),
(N'canh_kho_qua_nhoi_thit', N'muoi', 5),      (N'canh_kho_qua_nhoi_thit', N'duong', 5),
(N'canh_kho_qua_nhoi_thit', N'tieu', 2),

(N'rau_muong_xao_toi', N'rau_muong', 500), (N'rau_muong_xao_toi', N'toi', 25),
(N'rau_muong_xao_toi', N'dau_an', 30),     (N'rau_muong_xao_toi', N'dau_hao', 15),
(N'rau_muong_xao_toi', N'nuoc_mam', 10),   (N'rau_muong_xao_toi', N'muoi', 3),

(N'bo_luc_lac', N'thit_bo', 400),   (N'bo_luc_lac', N'hanh_tay', 100),
(N'bo_luc_lac', N'xa_lach', 100),   (N'bo_luc_lac', N'ca_chua', 1),
(N'bo_luc_lac', N'dua_leo', 1),     (N'bo_luc_lac', N'toi', 15),
(N'bo_luc_lac', N'dau_hao', 20),    (N'bo_luc_lac', N'nuoc_tuong', 15),
(N'bo_luc_lac', N'duong', 5),       (N'bo_luc_lac', N'tieu', 2),
(N'bo_luc_lac', N'muoi', 3),        (N'bo_luc_lac', N'chanh', 1),
(N'bo_luc_lac', N'dau_an', 30),

(N'trung_chien_hanh', N'trung_ga', 4),  (N'trung_chien_hanh', N'hanh_la', 20),
(N'trung_chien_hanh', N'nuoc_mam', 10), (N'trung_chien_hanh', N'tieu', 1),
(N'trung_chien_hanh', N'dau_an', 20),

(N'com_chien_lap_xuong', N'com_nguoi', 400), (N'com_chien_lap_xuong', N'lap_xuong', 100),
(N'com_chien_lap_xuong', N'trung_ga', 2),    (N'com_chien_lap_xuong', N'hanh_tim', 10),
(N'com_chien_lap_xuong', N'hanh_la', 15),    (N'com_chien_lap_xuong', N'nuoc_mam', 10),
(N'com_chien_lap_xuong', N'tieu', 1),        (N'com_chien_lap_xuong', N'dau_an', 30),

(N'dau_hu_sot_ca_chua', N'dau_hu', 400),  (N'dau_hu_sot_ca_chua', N'ca_chua', 3),
(N'dau_hu_sot_ca_chua', N'hanh_tim', 10), (N'dau_hu_sot_ca_chua', N'hanh_la', 15),
(N'dau_hu_sot_ca_chua', N'nuoc_mam', 20), (N'dau_hu_sot_ca_chua', N'duong', 8),
(N'dau_hu_sot_ca_chua', N'tieu', 1),      (N'dau_hu_sot_ca_chua', N'dau_an', 60),

(N'goi_cuon', N'tom', 300),        (N'goi_cuon', N'thit_ba_chi', 300),
(N'goi_cuon', N'banh_trang', 120), (N'goi_cuon', N'bun_tuoi', 300),
(N'goi_cuon', N'xa_lach', 100),    (N'goi_cuon', N'rau_thom', 50),
(N'goi_cuon', N'tuong_den', 80),   (N'goi_cuon', N'dau_phong', 30),
(N'goi_cuon', N'toi', 10),         (N'goi_cuon', N'duong', 10),
(N'goi_cuon', N'muoi', 5),         (N'goi_cuon', N'dau_an', 10);

-- 4. CÁC BƯỚC NẤU: StepOrder chạy 1, 2, 3... trong từng món
-- Không lặp lại định lượng trong lời văn, để đổi khẩu phần không bị lệch với bảng trên
DECLARE @Buoc TABLE (RecipeId nvarchar(80), StepOrder int, Content nvarchar(2000), PRIMARY KEY (RecipeId, StepOrder));
INSERT INTO @Buoc VALUES
(N'thit_kho_trung', 1, N'Rửa sạch thịt, cắt miếng vuông khoảng 4 cm. Băm hành tím và tỏi.'),
(N'thit_kho_trung', 2, N'Ướp thịt với nước mắm, một nửa đường, hành tím, tỏi và tiêu trong 20 phút.'),
(N'thit_kho_trung', 3, N'Luộc trứng 10 phút, ngâm nước lạnh rồi bóc vỏ.'),
(N'thit_kho_trung', 4, N'Cho phần đường còn lại vào nồi, đun lửa nhỏ đến khi có màu cánh gián, cho thịt vào đảo săn.'),
(N'thit_kho_trung', 5, N'Đổ nước dừa vào, đun sôi rồi hớt bọt, hạ lửa nhỏ kho 40 phút.'),
(N'thit_kho_trung', 6, N'Cho trứng và ớt vào, kho thêm 15 phút đến khi thịt mềm và nước sánh lại.'),

(N'ga_kho_sa', 1, N'Rửa sạch gà, để ráo. Băm sả, ớt, tỏi và hành tím.'),
(N'ga_kho_sa', 2, N'Ướp gà với nước mắm, đường, bột nghệ, tiêu và một nửa phần sả trong 15 phút.'),
(N'ga_kho_sa', 3, N'Đun nóng dầu ăn, phi thơm hành tím, tỏi, ớt và phần sả còn lại.'),
(N'ga_kho_sa', 4, N'Cho gà vào đảo trên lửa lớn đến khi thịt săn lại.'),
(N'ga_kho_sa', 5, N'Thêm nước xâm xấp mặt gà, đậy nắp kho lửa nhỏ khoảng 20 phút đến khi gà chín hẳn và nước cạn sệt.'),

(N'canh_chua_ca_loc', 1, N'Làm sạch cá, chà muối cho bớt tanh, rửa lại và cắt khúc.'),
(N'canh_chua_ca_loc', 2, N'Cắt múi cà chua, thái lát thơm, cắt xéo đậu bắp, rửa giá đỗ. Cắt nhỏ ngò om, thái lát ớt, băm tỏi.'),
(N'canh_chua_ca_loc', 3, N'Đun nóng dầu ăn, phi thơm tỏi, sau đó thêm khoảng 300 ml nước cho mỗi khẩu phần và đun sôi.'),
(N'canh_chua_ca_loc', 4, N'Múc một chén nước sôi dầm me, lọc bỏ hạt rồi đổ nước me lại vào nồi.'),
(N'canh_chua_ca_loc', 5, N'Cho cá vào nấu khoảng 10 phút đến khi chín, hớt bọt cho nước trong.'),
(N'canh_chua_ca_loc', 6, N'Cho thơm, cà chua và đậu bắp vào nấu 3 phút, nêm nước mắm và đường.'),
(N'canh_chua_ca_loc', 7, N'Cho giá đỗ vào, tắt bếp, rắc ngò om và ớt lên trên.'),

(N'canh_kho_qua_nhoi_thit', 1, N'Cắt khổ qua thành khúc khoảng 4 cm, bỏ ruột và rửa sạch.'),
(N'canh_kho_qua_nhoi_thit', 2, N'Ngâm nấm mèo cho nở rồi băm nhỏ. Băm hành tím, thái nhỏ hành lá.'),
(N'canh_kho_qua_nhoi_thit', 3, N'Trộn thịt heo xay với nấm mèo, hành tím, tiêu và một nửa nước mắm.'),
(N'canh_kho_qua_nhoi_thit', 4, N'Nhồi thịt vào từng khúc khổ qua, nén vừa tay.'),
(N'canh_kho_qua_nhoi_thit', 5, N'Đun sôi khoảng 350 ml nước cho mỗi khẩu phần, cho khổ qua vào nấu lửa nhỏ 30 phút, hớt bọt thường xuyên.'),
(N'canh_kho_qua_nhoi_thit', 6, N'Nêm muối, đường và phần nước mắm còn lại, rắc hành lá rồi tắt bếp.'),

(N'rau_muong_xao_toi', 1, N'Nhặt rau muống, rửa sạch, cắt khúc. Đập dập và băm tỏi.'),
(N'rau_muong_xao_toi', 2, N'Đun sôi nồi nước với muối, chần rau 30 giây rồi vớt ra ngâm nước lạnh, để ráo.'),
(N'rau_muong_xao_toi', 3, N'Đun nóng dầu ăn, phi một nửa tỏi đến khi vàng thơm.'),
(N'rau_muong_xao_toi', 4, N'Cho rau vào xào lửa lớn 2 phút cùng dầu hào và nước mắm.'),
(N'rau_muong_xao_toi', 5, N'Cho phần tỏi còn lại vào, đảo đều rồi tắt bếp.'),

(N'bo_luc_lac', 1, N'Cắt thịt bò thành khối vuông khoảng 2 cm. Băm tỏi, cắt múi hành tây.'),
(N'bo_luc_lac', 2, N'Ướp thịt bò với dầu hào, nước tương, đường, một nửa tiêu và một nửa tỏi trong 15 phút.'),
(N'bo_luc_lac', 3, N'Rửa xà lách, thái lát cà chua và dưa leo rồi xếp ra đĩa.'),
(N'bo_luc_lac', 4, N'Đun thật nóng dầu ăn, phi thơm phần tỏi còn lại, cho thịt vào xào nhanh trên lửa lớn 3 phút, lắc chảo cho đều.'),
(N'bo_luc_lac', 5, N'Cho hành tây vào xào thêm 1 phút, tắt bếp rồi bày thịt lên đĩa rau.'),
(N'bo_luc_lac', 6, N'Trộn muối, phần tiêu còn lại và nước cốt chanh làm nước chấm.'),

(N'trung_chien_hanh', 1, N'Thái nhỏ hành lá.'),
(N'trung_chien_hanh', 2, N'Đập trứng vào tô, thêm hành lá, nước mắm và tiêu rồi đánh tan.'),
(N'trung_chien_hanh', 3, N'Đun nóng dầu ăn, đổ trứng vào tráng đều, chiên lửa vừa khoảng 2 phút.'),
(N'trung_chien_hanh', 4, N'Lật mặt, chiên thêm 1 đến 2 phút đến khi trứng chín vàng.'),

(N'com_chien_lap_xuong', 1, N'Bóp tơi cơm nguội. Thái lát lạp xưởng, băm hành tím, thái nhỏ hành lá, đánh tan trứng.'),
(N'com_chien_lap_xuong', 2, N'Chiên lạp xưởng với một ít dầu ăn đến khi chín và hơi xém cạnh, vớt ra.'),
(N'com_chien_lap_xuong', 3, N'Cho phần dầu còn lại vào chảo, phi thơm hành tím, đổ trứng vào đảo tơi.'),
(N'com_chien_lap_xuong', 4, N'Cho cơm vào đảo lửa lớn khoảng 5 phút đến khi hạt cơm săn lại.'),
(N'com_chien_lap_xuong', 5, N'Cho lạp xưởng vào, nêm nước mắm và tiêu, rắc hành lá, đảo đều rồi tắt bếp.'),

(N'dau_hu_sot_ca_chua', 1, N'Cắt đậu hũ thành miếng vuông, thấm khô. Băm nhỏ cà chua và hành tím, thái nhỏ hành lá.'),
(N'dau_hu_sot_ca_chua', 2, N'Đun nóng dầu ăn, chiên đậu hũ vàng các mặt rồi vớt ra, chừa lại một ít dầu trong chảo.'),
(N'dau_hu_sot_ca_chua', 3, N'Phi thơm hành tím, cho cà chua vào xào đến khi nhuyễn thành sốt.'),
(N'dau_hu_sot_ca_chua', 4, N'Nêm nước mắm và đường, thêm vài muỗng nước nếu sốt quá đặc.'),
(N'dau_hu_sot_ca_chua', 5, N'Cho đậu hũ vào rim lửa nhỏ 5 phút, rắc hành lá và tiêu.'),

(N'goi_cuon', 1, N'Luộc thịt ba chỉ với muối khoảng 25 phút đến khi chín hẳn, để nguội rồi thái lát mỏng.'),
(N'goi_cuon', 2, N'Luộc tôm khoảng 3 phút đến khi chuyển đỏ, bóc vỏ, chẻ đôi và bỏ chỉ lưng.'),
(N'goi_cuon', 3, N'Rửa sạch xà lách và rau thơm, để ráo.'),
(N'goi_cuon', 4, N'Nhúng nhanh bánh tráng qua nước, trải ra đĩa. Xếp xà lách, rau thơm, bún, thịt và tôm lên.'),
(N'goi_cuon', 5, N'Gấp hai mép bánh tráng vào rồi cuộn chặt tay.'),
(N'goi_cuon', 6, N'Băm tỏi, phi thơm với dầu ăn, cho tương đen và đường vào khuấy đều, rắc đậu phộng làm nước chấm.');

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
