-- QUY CHUẨN dùng chung cho mọi món: 4 mức lửa, từ điển kỹ thuật, đơn vị muỗng và vá. Chạy lại nhiều lần được.
-- Chạy sau khi đã Update-Database tới migration mới nhất.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Lua TABLE ([Level] int, Name nvarchar(30), FlameSign nvarchar(200), WaterSign nvarchar(200), UseFor nvarchar(200), ImageAsset nvarchar(100));
INSERT INTO @Lua VALUES
(0, N'Tắt', N'Không còn ngọn lửa', N'Nước yên, hết bọt', N'Đồ trong nồi vẫn còn nóng, dùng để rắc rau thơm, cho nghỉ', N'images/heat/0.png'),
(1, N'Nhỏ', N'Ngọn lửa thấp, chưa chạm đáy nồi', N'Bọt li ti ở mép nồi, mặt nước gần như yên', N'Kho, hầm, giữ ấm', N'images/heat/1.png'),
(2, N'Vừa', N'Đầu ngọn lửa vừa chạm đáy nồi', N'Bọt to, chậm, nổi khắp mặt nước', N'Nấu canh, phi tỏi, chiên', N'images/heat/2.png'),
(3, N'Lớn', N'Ngọn lửa chạm và xòe rộng dưới đáy nồi', N'Sôi cuộn, khuấy vẫn sôi', N'Đun sôi nước, xào rau', N'images/heat/3.png');
UPDATE h SET Name = l.Name, FlameSign = l.FlameSign, WaterSign = l.WaterSign, UseFor = l.UseFor, ImageAsset = l.ImageAsset
FROM HeatLevels h JOIN @Lua l ON l.[Level] = h.[Level];
INSERT INTO HeatLevels ([Level], Name, FlameSign, WaterSign, UseFor, ImageAsset)
SELECT * FROM @Lua l WHERE NOT EXISTS (SELECT 1 FROM HeatLevels h WHERE h.[Level] = l.[Level]);

-- Mã, tên, nhóm, kích thước chuẩn, so với vật quen thuộc, giải thích, hình
DECLARE @KyThuat TABLE (TechniqueId nvarchar(64), Name nvarchar(50), [Group] nvarchar(30), Size nvarchar(50), EasySize nvarchar(100), Description nvarchar(500), ImageAsset nvarchar(100));
INSERT INTO @KyThuat VALUES
(N'lam_sach_ca', N'Làm sạch cá', N'Sơ chế', NULL, NULL, N'Chà muối khắp thân và trong bụng cá, cạo hết nhớt và màng đen, rửa lại tới khi nước trong.', N'images/techniques/lam_sach_ca.png'),
(N'nhat_rau', N'Nhặt rau', N'Sơ chế', NULL, NULL, N'Bỏ lá úa và phần cọng già. Bẻ thử, cọng giòn tách ngay thì giữ, dai thì bỏ.', N'images/techniques/nhat_rau.png'),
(N'cat_khuc', N'Cắt khúc', N'Cắt thái', N'dài 4–5 cm', N'2 đốt ngón tay', N'Cắt ngang thành đoạn đều nhau. Rau dài khoảng 2 đốt ngón tay.', N'images/techniques/cat_khuc.png'),
(N'thai_lat', N'Thái lát', N'Cắt thái', N'dày 3 mm', N'4 thẻ ATM chồng lên nhau', N'Cắt thành miếng mỏng đều nhau, dày bằng 4 thẻ ATM chồng lên nhau.', N'images/techniques/thai_lat.png'),
(N'cat_mui', N'Cắt múi', N'Cắt thái', N'6–8 múi mỗi quả', N'mỗi múi rộng 1 đốt ngón tay', N'Bổ đôi quả theo chiều dọc, rồi chia mỗi nửa thành 3–4 phần như múi cam.', N'images/techniques/cat_mui.png'),
(N'cat_xeo', N'Cắt xéo', N'Cắt thái', N'dài 2–3 cm, nghiêng 45°', N'1 đốt ngón tay', N'Đặt dao nghiêng nửa góc vuông rồi cắt, mỗi miếng dài khoảng 1 đốt ngón tay.', N'images/techniques/cat_xeo.png'),
(N'cat_nho', N'Cắt nhỏ', N'Cắt thái', N'khoảng 1 cm', N'bề ngang móng tay út', N'Gom thành bó rồi cắt ngang, mỗi đoạn bằng bề ngang móng tay út.', N'images/techniques/cat_nho.png'),
(N'dap_dap', N'Đập dập', N'Cắt thái', NULL, NULL, N'Đặt tép tỏi dưới bản dao nằm ngang, ấn mạnh bằng lòng bàn tay cho tỏi nứt ra. Lưỡi dao quay ra ngoài.', N'images/techniques/dap_dap.png'),
(N'bam', N'Băm', N'Cắt thái', N'dưới 3 mm', N'nửa hạt gạo', N'Cắt nhỏ rồi băm tiếp tới khi hạt vụn nhỏ bằng nửa hạt gạo.', N'images/techniques/bam.png'),
(N'phi_thom', N'Phi thơm', N'Nấu', NULL, NULL, N'Dầu gợn sóng thì cho tỏi vào, đảo liên tục. Tỏi vàng nhạt là làm bước tiếp ngay. Vàng đậm là sắp cháy.', N'images/techniques/phi_thom.png'),
(N'dam', N'Dầm', N'Nấu', NULL, NULL, N'Ngâm trong nước nóng, dùng muỗng ép và khuấy cho tan, rồi lọc qua rây để bỏ hạt và xác.', N'images/techniques/dam.png'),
(N'hot_bot', N'Hớt bọt', N'Nấu', NULL, NULL, N'Nghiêng muỗng hoặc vá lướt nhẹ trên mặt nước để lấy lớp bọt đục, không khuấy nồi.', N'images/techniques/hot_bot.png'),
(N'chan', N'Chần', N'Nấu', NULL, NULL, N'Thả vào nước đang sôi cuộn trong thời gian rất ngắn rồi vớt ra ngay, chưa cần chín hẳn.', N'images/techniques/chan.png'),
(N'ngam_lanh', N'Ngâm nước lạnh', N'Nấu', NULL, NULL, N'Cho ngay vào tô nước lạnh để rau ngừng chín và giữ màu xanh, rồi vớt ra để ráo.', N'images/techniques/ngam_lanh.png'),
(N'xao', N'Xào', N'Nấu', NULL, NULL, N'Lửa lớn, đảo liên tục, không rời bếp. Nguyên liệu phải ráo nước để dầu không bắn.', N'images/techniques/xao.png'),
(N'nem_nem', N'Nêm nếm', N'Nêm', NULL, NULL, N'Cho trước 2 phần, để lại 1 phần: cần 3 muỗng thì cho 2. Khuấy đều, chờ 1 phút rồi nếm. Nhạt thì thêm mỗi lần nửa muỗng cà phê. Mặn thì thêm nước. Chỉ nếm khi thịt cá đã chín.', N'images/techniques/nem_nem.png'),
(N'hat_luu', N'Thái hạt lựu', N'Cắt thái', N'1 cm mỗi cạnh', N'bề ngang móng tay út', N'Thái lát, cắt thành thanh rồi cắt ngang, được khối vuông nhỏ bằng bề ngang móng tay út.', N'images/techniques/hat_luu.png'),
(N'thai_soi', N'Thái sợi', N'Cắt thái', N'rộng 3 mm, dài 5 cm', N'dài 2 đốt ngón tay, rộng bằng que diêm', N'Thái lát mỏng trước, xếp chồng các lát rồi cắt dọc thành sợi bằng que diêm.', N'images/techniques/thai_soi.png'),
(N'mieng_vuong', N'Cắt miếng vuông', N'Cắt thái', N'3 cm mỗi cạnh', N'2 ngón tay khép lại', N'Cắt thành khối vuông, mỗi cạnh bằng 2 ngón tay khép lại, đều nhau để chín cùng lúc.', N'images/techniques/mieng_vuong.png');
UPDATE t SET Name = k.Name, [Group] = k.[Group], Size = k.Size, EasySize = k.EasySize, Description = k.Description, ImageAsset = k.ImageAsset
FROM Techniques t JOIN @KyThuat k ON k.TechniqueId = t.TechniqueId;
INSERT INTO Techniques (TechniqueId, Name, [Group], Size, EasySize, Description, ImageAsset)
SELECT * FROM @KyThuat k WHERE NOT EXISTS (SELECT 1 FROM Techniques t WHERE t.TechniqueId = k.TechniqueId);

-- ĐƠN VỊ DỄ HIỂU. Step: chia nhỏ được tới đâu (0.5 = nửa muỗng). MaxCount: nhiều hơn số này thì đổi sang đơn vị lớn hơn
DECLARE @DonVi TABLE (MeasureId nvarchar(32), Name nvarchar(50), Description nvarchar(200), Step decimal(4,2), MaxCount int, ImageAsset nvarchar(100));
INSERT INTO @DonVi VALUES
(N'nhum', N'Nhúm', N'Lượng nhón bằng 3 đầu ngón tay', 1, 2, N'images/measures/nhum.png'),
(N'muong_ca_phe', N'Muỗng cà phê', N'5 ml. Muỗng nhỏ khuấy cà phê, múc ngang miệng', 0.25, 4, N'images/measures/muong_ca_phe.png'),
(N'muong_canh', N'Muỗng canh', N'15 ml = 3 muỗng cà phê. Muỗng ăn cơm, múc ngang miệng', 0.5, 6, N'images/measures/muong_canh.png'),
(N'va', N'Vá', N'60 ml = 4 muỗng canh. Vá múc canh cỡ nhỏ trong nhà', 0.5, 4, N'images/measures/va.png'),
(N'chen', N'Chén', N'240 ml = 4 vá. Chén ăn cơm, đổ gần đầy miệng', 0.5, 20, N'images/measures/chen.png'),
(N'tep', N'Tép', N'Một tép tách ra từ củ tỏi', 0.5, 40, NULL),
(N'cu', N'Củ', N'Một củ cỡ vừa', 0.5, 20, NULL),
(N'cay', N'Cây', N'Một cây cỡ vừa', 0.5, 20, NULL),
(N'nhanh', N'Nhánh', N'Một nhánh, tính cả lá', 1, 40, NULL),
(N'qua', N'Quả', N'Một quả cỡ vừa', 1, 40, NULL),
(N'cai', N'Cái', N'Một cái', 1, 60, NULL);
UPDATE m SET Name = d.Name, Description = d.Description, Step = d.Step, MaxCount = d.MaxCount, ImageAsset = d.ImageAsset
FROM Measures m JOIN @DonVi d ON d.MeasureId = m.MeasureId;
INSERT INTO Measures (MeasureId, Name, Description, Step, MaxCount, ImageAsset)
SELECT * FROM @DonVi d WHERE NOT EXISTS (SELECT 1 FROM Measures m WHERE m.MeasureId = d.MeasureId);

-- BẢNG QUY ĐỔI: 1 đơn vị bằng bao nhiêu g hoặc ml. Số là ước lượng, nhà bạn dùng vá to hơn thì sửa số 60 ở đây
DECLARE @Doi TABLE (IngredientId nvarchar(64), MeasureId nvarchar(32), BaseQuantity decimal(10,2));
INSERT INTO @Doi   -- đồ lỏng tính bằng ml thì loại nào cũng như nhau
SELECT i.IngredientId, d.MeasureId, d.Ml FROM Ingredients i
CROSS JOIN (VALUES (N'muong_ca_phe', 5), (N'muong_canh', 15), (N'va', 60), (N'chen', 240)) d(MeasureId, Ml) WHERE i.Unit = N'ml';
INSERT INTO @Doi VALUES   -- đồ khô mỗi loại nặng nhẹ khác nhau
(N'duong', N'nhum', 0.5), (N'duong', N'muong_ca_phe', 4), (N'duong', N'muong_canh', 12),
(N'muoi', N'nhum', 0.5), (N'muoi', N'muong_ca_phe', 5), (N'muoi', N'muong_canh', 15),
(N'tieu', N'nhum', 0.25), (N'tieu', N'muong_ca_phe', 2), (N'tieu', N'muong_canh', 6),
(N'bot_nghe', N'nhum', 0.3), (N'bot_nghe', N'muong_ca_phe', 3), (N'bot_nghe', N'muong_canh', 9),
(N'me', N'muong_canh', 20), (N'tuong_den', N'muong_ca_phe', 6), (N'tuong_den', N'muong_canh', 18),
(N'dau_phong', N'muong_canh', 10), (N'com_nguoi', N'chen', 200),
(N'toi', N'tep', 5), (N'hanh_tim', N'cu', 10), (N'hanh_tay', N'cu', 200), (N'sa', N'cay', 20), (N'lap_xuong', N'cay', 50),
(N'hanh_la', N'cay', 15), (N'rau_ngo', N'nhanh', 5), (N'dau_bap', N'qua', 15), (N'kho_qua', N'qua', 200), (N'banh_trang', N'cai', 10);
-- Hành lá đổi từ nhánh sang cây: 1 cây có khoảng 3 nhánh. Món nào đã chọn nhánh thì chuyển sang cây, số gam giữ nguyên
INSERT INTO IngredientMeasures (IngredientId, MeasureId, BaseQuantity)
SELECT N'hanh_la', N'cay', 15 WHERE EXISTS (SELECT 1 FROM Ingredients WHERE IngredientId = N'hanh_la')
  AND NOT EXISTS (SELECT 1 FROM IngredientMeasures WHERE IngredientId = N'hanh_la' AND MeasureId = N'cay');
UPDATE RecipeIngredients SET MeasureId = N'cay' WHERE IngredientId = N'hanh_la' AND MeasureId = N'nhanh';
DELETE FROM IngredientMeasures WHERE IngredientId = N'hanh_la' AND MeasureId = N'nhanh';
UPDATE m SET BaseQuantity = d.BaseQuantity
FROM IngredientMeasures m JOIN @Doi d ON d.IngredientId = m.IngredientId AND d.MeasureId = m.MeasureId;
INSERT INTO IngredientMeasures (IngredientId, MeasureId, BaseQuantity)
SELECT d.* FROM @Doi d JOIN Ingredients i ON i.IngredientId = d.IngredientId
WHERE NOT EXISTS (SELECT 1 FROM IngredientMeasures m WHERE m.IngredientId = d.IngredientId AND m.MeasureId = d.MeasureId);

COMMIT TRANSACTION;
PRINT N'Đã nạp 4 mức lửa, 19 kỹ thuật, 11 đơn vị dễ hiểu.';
