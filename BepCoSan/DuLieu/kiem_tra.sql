-- Kiểm tra dữ liệu N1-9. Mọi dòng phải ra SoLoi = 0.
-- Trong SSMS: chọn đúng database ở ô thả xuống cạnh nút Execute trước khi chạy.
SET NOCOUNT ON;

SELECT N'1. Mã nguyên liệu không có trong danh mục' AS KiemTra, COUNT(*) AS SoLoi
FROM RecipeIngredients ri
LEFT JOIN Ingredients i ON i.IngredientId = ri.IngredientId
WHERE i.IngredientId IS NULL
UNION ALL
SELECT N'2. Đơn vị khác g, ml, quả', COUNT(*)
FROM Ingredients WHERE Unit NOT IN (N'g', N'ml', N'quả')
UNION ALL
SELECT N'3. Định lượng nhỏ hơn hoặc bằng 0', COUNT(*)
FROM RecipeIngredients WHERE Quantity <= 0
UNION ALL
SELECT N'4. Món thiếu mã ảnh, hoặc dùng chung ảnh với món khác', COUNT(*)
FROM Recipes r
WHERE r.OwnerId IS NULL AND (r.ImageAsset IS NULL OR r.ImageAsset = N''
   OR EXISTS (SELECT 1 FROM Recipes k WHERE k.ImageAsset = r.ImageAsset AND k.RecipeId <> r.RecipeId))
UNION ALL
-- Bước đúng thứ tự khi: bắt đầu từ 1 và bước lớn nhất = số bước (không nhảy số)
SELECT N'5. Món không có bước nấu hoặc bước bị nhảy số', COUNT(*)
FROM (
    SELECT r.RecipeId
    FROM Recipes r LEFT JOIN RecipeSteps s ON s.RecipeId = r.RecipeId
    GROUP BY r.RecipeId
    HAVING COUNT(s.StepOrder) = 0 OR MIN(s.StepOrder) <> 1 OR MAX(s.StepOrder) <> COUNT(s.StepOrder)
) loi
UNION ALL
SELECT N'6. Món không có nguyên liệu nào', COUNT(*)
FROM Recipes r
WHERE NOT EXISTS (SELECT 1 FROM RecipeIngredients ri WHERE ri.RecipeId = r.RecipeId)
UNION ALL
-- Các mục dưới chỉ xét bước đã điền thời gian
SELECT N'7. Món điền thời gian dở dang', COUNT(*)
FROM (SELECT RecipeId FROM RecipeSteps WHERE RecipeId NOT LIKE N'user[_]%' GROUP BY RecipeId
      HAVING COUNT(ActiveFast) > 0 AND (COUNT(ActiveFast) < COUNT(*) OR COUNT(ActiveSlow) < COUNT(*) OR COUNT(WaitMinutes) < COUNT(*)
          OR COUNT(HoldMinutes) < COUNT(*))) x
UNION ALL
SELECT N'8. Thời gian sai: tay nhanh dưới 1 phút, tay chậm ít hơn tay nhanh, hoặc số âm', COUNT(*)
FROM RecipeSteps WHERE ActiveFast < 1 OR ActiveSlow < ActiveFast OR WaitMinutes < 0 OR HoldMinutes < 0
UNION ALL
SELECT N'9. Bước đang bật lửa mà bước sau không có lệnh tắt bếp hay nấu tiếp', COUNT(*)
FROM RecipeSteps s WHERE s.RecipeId NOT LIKE N'user[_]%' AND s.HeatLevel > 0
  AND NOT EXISTS (SELECT 1 FROM RecipeSteps n WHERE n.RecipeId = s.RecipeId AND n.StepOrder = s.StepOrder + 1 AND n.HeatLevel IS NOT NULL)
UNION ALL
SELECT N'10. Món không có thành phần chính nào', COUNT(*)
FROM Recipes r WHERE EXISTS (SELECT 1 FROM RecipeIngredients i WHERE i.RecipeId = r.RecipeId)
  AND NOT EXISTS (SELECT 1 FROM RecipeIngredients i WHERE i.RecipeId = r.RecipeId AND i.IsOptional = 0)
UNION ALL
SELECT N'11. Nguyên liệu không được dùng ở bước nào (chỉ xét món đã ghi lượng từng bước)', COUNT(*)
FROM RecipeIngredients i WHERE i.RecipeId NOT LIKE N'user[_]%'
  AND EXISTS (SELECT 1 FROM RecipeStepIngredients s WHERE s.RecipeId = i.RecipeId)
  AND NOT EXISTS (SELECT 1 FROM RecipeStepIngredients s WHERE s.RecipeId = i.RecipeId AND s.IngredientId = i.IngredientId)
UNION ALL
SELECT N'12. Kỹ thuật gắn với nguyên liệu không có trong món', COUNT(*)
FROM RecipeStepTechniques t WHERE t.IngredientId IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM RecipeIngredients i WHERE i.RecipeId = t.RecipeId AND i.IngredientId = t.IngredientId)
UNION ALL
SELECT N'13. Gia vị chưa có cách đong bằng muỗng, vá', COUNT(*)
FROM Ingredients i WHERE i.[Group] = N'Gia vị' AND NOT EXISTS (SELECT 1 FROM IngredientMeasures m WHERE m.IngredientId = i.IngredientId)
UNION ALL
SELECT N'14. Quy đổi muỗng, vá nhỏ hơn hoặc bằng 0', COUNT(*)
FROM IngredientMeasures WHERE BaseQuantity <= 0
UNION ALL
SELECT N'15. Cỡ cắt có số đo mà thiếu cách so sánh hoặc thiếu hình', COUNT(*)
FROM RecipeStepTechniques t WHERE t.RecipeId NOT LIKE N'user[_]%' AND t.Size IS NOT NULL AND (t.EasySize IS NULL OR t.ImageAsset IS NULL)
UNION ALL
SELECT N'16. Kỹ thuật, mức lửa chưa có hình', (SELECT COUNT(*) FROM Techniques WHERE ImageAsset IS NULL) + (SELECT COUNT(*) FROM HeatLevels WHERE ImageAsset IS NULL)
UNION ALL
SELECT N'17. Bước có thời gian mà không có dấu hiệu nào để biết đã xong', COUNT(*)
FROM RecipeSteps s WHERE s.RecipeId NOT LIKE N'user[_]%' AND s.ActiveFast IS NOT NULL AND s.DoneSign IS NULL
  AND NOT EXISTS (SELECT 1 FROM RecipeStepActions a WHERE a.RecipeId = s.RecipeId AND a.StepOrder = s.StepOrder AND a.DoneSign IS NOT NULL)
UNION ALL
SELECT N'18. Nguyên liệu của bước không được việc nhỏ nào nhắc tới', COUNT(*)
FROM RecipeStepIngredients i WHERE EXISTS (SELECT 1 FROM RecipeStepActions a WHERE a.RecipeId = i.RecipeId AND a.StepOrder = i.StepOrder)
  AND NOT EXISTS (SELECT 1 FROM RecipeStepActions a WHERE a.RecipeId = i.RecipeId AND a.StepOrder = i.StepOrder
      AND (a.Content LIKE N'%[{ ]' + REPLACE(i.IngredientId, N'_', N'[_]') + N'[,}]%'))
UNION ALL
SELECT N'19. Việc nhỏ nhắc tới nguyên liệu không có trong món', COUNT(*)
FROM RecipeStepActions a CROSS APPLY STRING_SPLIT(a.Content, N'{') p
CROSS APPLY STRING_SPLIT(CASE WHEN CHARINDEX(N'}', p.value) > 0 THEN LEFT(p.value, CHARINDEX(N'}', p.value) - 1) ELSE N'' END, N',') m
WHERE TRIM(m.value) <> N'' AND NOT EXISTS (SELECT 1 FROM RecipeIngredients i WHERE i.RecipeId = a.RecipeId AND i.IngredientId = TRIM(m.value))
UNION ALL
SELECT N'20. Lúc chờ phải lật, đảo, hớt bọt mà chưa có giờ nhắc, hoặc giờ nhắc sai', COUNT(*)
FROM RecipeSteps s WHERE s.RecipeId NOT LIKE N'user[_]%' AND ((s.RemindEvery IS NULL AND s.WaitMinutes > 0
      AND EXISTS (SELECT 1 FROM RecipeStepActions a WHERE a.RecipeId = s.RecipeId AND a.StepOrder = s.StepOrder
          AND (a.Content LIKE N'%lật%một lần%' OR a.Content LIKE N'%đảo%một lần%' OR a.Content LIKE N'%vài lần%' OR a.Content LIKE N'%thỉnh thoảng%' OR a.Content LIKE N'%nghiêng nồi%')))
   OR s.RemindEvery < 1 OR s.RemindEvery >= s.WaitMinutes OR (s.RemindEvery IS NULL AND s.RemindText IS NOT NULL) OR (s.RemindEvery IS NOT NULL AND s.RemindText IS NULL));

-- Tổng quan từng món
SELECT r.RecipeId, r.Name, r.Servings,
       (SELECT COUNT(*) FROM RecipeIngredients ri WHERE ri.RecipeId = r.RecipeId) AS SoNguyenLieu,
       (SELECT COUNT(*) FROM RecipeSteps s WHERE s.RecipeId = r.RecipeId) AS SoBuoc,
       r.ImageAsset
FROM Recipes r
ORDER BY r.Name;
