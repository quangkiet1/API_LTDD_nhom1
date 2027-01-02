-- QUY CHUẨN dùng chung cho mọi món: 4 mức lửa và từ điển kỹ thuật. Chạy lại nhiều lần được.
-- Chạy sau khi đã Update-Database tới migration ThemNauNhieuMon.
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @Lua TABLE ([Level] int, Name nvarchar(30), WaterSign nvarchar(200), ImageAsset nvarchar(100));
INSERT INTO @Lua VALUES
(0, N'Tắt', N'Không có bọt', N'images/heat/0.png'),
(1, N'Nhỏ', N'Bọt nhỏ ở mép nồi, mặt nước gần như yên', N'images/heat/1.png'),
(2, N'Vừa', N'Bọt to, chậm, nổi khắp mặt nước', N'images/heat/2.png'),
(3, N'Lớn', N'Sôi cuộn, khuấy vẫn sôi', N'images/heat/3.png');
UPDATE h SET Name = l.Name, WaterSign = l.WaterSign, ImageAsset = l.ImageAsset
FROM HeatLevels h JOIN @Lua l ON l.[Level] = h.[Level];
INSERT INTO HeatLevels ([Level], Name, WaterSign, ImageAsset)
SELECT * FROM @Lua l WHERE NOT EXISTS (SELECT 1 FROM HeatLevels h WHERE h.[Level] = l.[Level]);

-- Mã, tên, nhóm, kích thước chuẩn, giải thích, hình (để trống với kỹ thuật không cần hình)
DECLARE @KyThuat TABLE (TechniqueId nvarchar(64), Name nvarchar(50), [Group] nvarchar(30), Size nvarchar(50), Description nvarchar(500), ImageAsset nvarchar(100));
INSERT INTO @KyThuat VALUES
(N'lam_sach_ca', N'Làm sạch cá', N'Sơ chế', NULL, N'Chà muối khắp thân và trong bụng cá, cạo hết nhớt và màng đen, rửa lại tới khi nước trong.', NULL),
(N'nhat_rau', N'Nhặt rau', N'Sơ chế', NULL, N'Bỏ lá úa và phần cọng già. Bẻ thử, cọng giòn tách ngay thì giữ, dai thì bỏ.', NULL),
(N'cat_khuc', N'Cắt khúc', N'Cắt thái', N'dài 4–5 cm', N'Cắt ngang thành đoạn đều nhau. Rau thường dài 4–5 cm, khoảng hai đốt ngón tay.', N'images/techniques/cat_khuc.png'),
(N'thai_lat', N'Thái lát', N'Cắt thái', N'dày 3 mm', N'Cắt thành miếng mỏng đều nhau. Cỡ thường dùng là 3 mm, như chồng hai đồng xu.', N'images/techniques/thai_lat.png'),
(N'cat_mui', N'Cắt múi', N'Cắt thái', N'6–8 múi mỗi quả', N'Bổ đôi quả theo chiều dọc, rồi chia mỗi nửa thành 3–4 phần như múi cam.', N'images/techniques/cat_mui.png'),
(N'cat_xeo', N'Cắt xéo', N'Cắt thái', N'dài 2–3 cm, nghiêng 45°', N'Đặt dao nghiêng khoảng 45 độ rồi cắt, miếng dài khoảng 2–3 cm.', N'images/techniques/cat_xeo.png'),
(N'cat_nho', N'Cắt nhỏ', N'Cắt thái', N'khoảng 1 cm', N'Gom thành bó rồi cắt ngang từng đoạn khoảng 1 cm.', N'images/techniques/cat_nho.png'),
(N'dap_dap', N'Đập dập', N'Cắt thái', NULL, N'Đặt tép tỏi dưới bản dao nằm ngang, ấn mạnh bằng lòng bàn tay cho tỏi nứt ra. Lưỡi dao quay ra ngoài.', N'images/techniques/dap_dap.png'),
(N'bam', N'Băm', N'Cắt thái', N'dưới 3 mm', N'Cắt nhỏ rồi băm tiếp tới khi hạt dưới 3 mm, cỡ hạt gạo.', N'images/techniques/bam.png'),
(N'phi_thom', N'Phi thơm', N'Nấu', NULL, N'Dầu gợn sóng thì cho tỏi vào, đảo liên tục. Tỏi vàng nhạt là làm bước tiếp ngay. Vàng đậm là sắp cháy.', NULL),
(N'dam', N'Dầm', N'Nấu', NULL, N'Ngâm trong nước nóng, dùng muỗng ép và khuấy cho tan, rồi lọc qua rây để bỏ hạt và xác.', NULL),
(N'hot_bot', N'Hớt bọt', N'Nấu', NULL, N'Nghiêng muỗng hoặc vá lướt nhẹ trên mặt nước để lấy lớp bọt đục, không khuấy nồi.', NULL),
(N'chan', N'Chần', N'Nấu', NULL, N'Thả vào nước đang sôi cuộn trong thời gian rất ngắn rồi vớt ra ngay, chưa cần chín hẳn.', NULL),
(N'ngam_lanh', N'Ngâm nước lạnh', N'Nấu', NULL, N'Cho ngay vào tô nước lạnh để rau ngừng chín và giữ màu xanh, rồi vớt ra để ráo.', NULL),
(N'xao', N'Xào', N'Nấu', NULL, N'Lửa lớn, đảo liên tục, không rời bếp. Nguyên liệu phải ráo nước để dầu không bắn.', NULL),
(N'nem_nem', N'Nêm nếm', N'Nêm', NULL, N'Cho trước 2/3 gia vị, khuấy đều, chờ khoảng 1 phút rồi nếm. Nhạt thì thêm từng chút, mỗi lần tối đa 1 muỗng cà phê (5 ml). Mặn thì thêm nước. Chỉ nếm khi thịt cá đã chín.', N'images/techniques/nem_nem.png'),
(N'hat_luu', N'Thái hạt lựu', N'Cắt thái', N'1 cm mỗi cạnh', N'Thái lát dày 1 cm, cắt thành thanh rồi cắt ngang, được khối vuông nhỏ cỡ móng tay út.', N'images/techniques/hat_luu.png'),
(N'thai_soi', N'Thái sợi', N'Cắt thái', N'rộng 3 mm, dài 5 cm', N'Thái lát mỏng trước, xếp chồng các lát rồi cắt dọc thành sợi nhỏ.', N'images/techniques/thai_soi.png'),
(N'mieng_vuong', N'Cắt miếng vuông', N'Cắt thái', N'3 cm mỗi cạnh', N'Cắt thành khối vuông khoảng hai ngón tay, đều nhau để chín cùng lúc.', N'images/techniques/mieng_vuong.png');
UPDATE t SET Name = k.Name, [Group] = k.[Group], Size = k.Size, Description = k.Description, ImageAsset = k.ImageAsset
FROM Techniques t JOIN @KyThuat k ON k.TechniqueId = t.TechniqueId;
INSERT INTO Techniques (TechniqueId, Name, [Group], Size, Description, ImageAsset)
SELECT * FROM @KyThuat k WHERE NOT EXISTS (SELECT 1 FROM Techniques t WHERE t.TechniqueId = k.TechniqueId);

COMMIT TRANSACTION;
PRINT N'Đã nạp 4 mức lửa và 19 kỹ thuật.';
