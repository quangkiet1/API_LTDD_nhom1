# File 1: Chức năng và API đã có trong code

Cập nhật 02/01/2027, đối chiếu với nhánh `feature/nau-nhieu-mon`.

**Một câu để nhớ:** app dạy nấu ăn, dắt tay người mới nấu một mâm cơm Việt từ đồ có sẵn trong tủ.

- Backend: ASP.NET Core (.NET 10), Entity Framework Core, SQL Server.
- Có **43 API chức năng** và 1 API kiểm tra server.
- Chỉ có **một loại người dùng là khách**, chưa có admin.
- 🔒 = phải đăng nhập, gửi kèm `Authorization: Bearer <accessToken>`.

File khác: [việc cần làm với Flutter](2_VIEC_CAN_LAM_FLUTTER.md), [tình huống và hướng dẫn dùng](3_TINH_HUONG_VA_HUONG_DAN.md).

## 1. Chức năng đã có

| # | Chức năng | Làm được gì |
|---|---|---|
| 1 | Tài khoản | Đăng ký, đăng nhập, đăng xuất. Mở app tự vào lại, quá 90 ngày không mở mới phải đăng nhập |
| 2 | Tủ lạnh | Thêm, sửa, xóa đồ, ghi hạn dùng. Đồ hết hạn không được tính là có |
| 3 | Gợi ý món | Xếp món nấu được lên đầu, báo thiếu gì và đồ nào sắp hết hạn |
| 4 | Xem món | Nguyên liệu, các bước, thời gian, mức lửa, cách cắt, dấu hiệu chín |
| 5 | Hình quy chuẩn | 4 mức lửa, 19 kỹ thuật, 5 dụng cụ đong có hình. So cỡ cắt với đốt ngón tay, móng tay |
| 6 | Đơn vị dễ hiểu | Đổi g, ml sang muỗng, vá, chén, tép, và ngược lại |
| 7 | So tủ | So một món, hoặc cộng nhu cầu cả mâm rồi mới so |
| 8 | Thiếu đồ | Thiếu thành phần chính thì không nấu, phải đi chợ hoặc đổi món. Đồ phụ và gia vị nêm thì bỏ ra hoặc thay thế được. Bước nấu và lịch tự đổi theo |
| 9 | Đi chợ | Mua xong tự vào tủ. Mua chưa đủ thì giữ lại phần còn thiếu |
| 10 | Nấu theo hướng dẫn | 1–3 món, nhanh hoặc chậm, từng món hoặc xen kẽ, 1–2 bếp, **1–2 người nấu**. Mỗi người mỗi lúc chỉ một việc. Mỗi việc chia thành các việc nhỏ, có dấu hiệu để biết đã xong |
| 11 | Canh nồi | Báo nồi tới lúc làm tiếp, quá giờ, quên bấm Xong, hoặc phải tắt bếp khi người nấu bận. Nhắc giờ lật, đảo, hớt bọt. Chưa chín thì nấu thêm |
| 12 | Trừ tủ | Xong món nào trừ nguyên liệu món đó |
| 13 | Món của khách | Thêm, sửa, xóa món riêng, chỉ mình thấy |
| 14 | Yêu thích, lịch sử | Đánh dấu món thích, xem lại các lần đã nấu |

## 2. Danh sách API

### Tài khoản (5)

| API | Việc | Gửi lên | Trả về |
|---|---|---|---|
| `POST /api/auth/register` | Đăng ký | `displayName`, `email`, `password` (từ 8 ký tự) | 201. Không kèm token, phải gọi `login` tiếp |
| `POST /api/auth/login` | Đăng nhập | `email`, `password` | `accessToken` (60 phút), `refreshToken` (90 ngày) |
| `POST /api/auth/refresh` | Tự đăng nhập | `refreshToken` | Như `login` |
| `POST /api/auth/logout` | Đăng xuất máy này | `refreshToken` | 204 |
| 🔒 `GET /api/auth/me` | Xem tài khoản | | `userId`, `displayName`, `email` |

### Tủ lạnh (4)

| API | Việc | Gửi lên |
|---|---|---|
| 🔒 `GET /api/fridge` | Xem tủ | |
| 🔒 `POST /api/fridge` | Thêm đồ. Đang còn đồ đó thì báo 409, phải dùng `PUT` | `ingredientId`, `quantity`, `nearestExpiryDate` |
| 🔒 `PUT /api/fridge/{ingredientId}` | Thay số lượng và hạn dùng, không cộng dồn | `quantity`, `nearestExpiryDate` |
| 🔒 `DELETE /api/fridge/{ingredientId}` | Xóa khỏi tủ | |

### Danh mục và hình quy chuẩn (5)

| API | Trả về |
|---|---|
| `GET /api/ingredients` | Nguyên liệu: nhóm, đơn vị gốc, và `measures[]` là các đơn vị dễ hiểu dùng được |
| `GET /api/heat-levels` | 4 mức lửa: nhìn ngọn lửa, nhìn mặt nước, dùng để nấu gì, hình |
| `GET /api/techniques` | 19 kỹ thuật: cỡ cắt, so với vật quen thuộc, mô tả, hình |
| `GET /api/measures` | 11 đơn vị: muỗng cà phê, muỗng canh, vá, chén, nhúm, tép, củ... |
| `GET /api/cooking-modes` | Chỉ số nấu nhanh, nấu chậm |

### Món ăn (9)

| API | Việc |
|---|---|
| `GET /api/recipes` | Danh sách món. Gửi kèm token thì có thêm món của mình |
| `GET /api/recipes/{id}` | Chi tiết món: nguyên liệu, từng bước, lửa, kỹ thuật |
| 🔒 `GET /api/recipes/suggestions?servings=4&exclude=ca_loc` | Gợi ý món từ tủ lạnh. `exclude` là thứ không ăn được |
| 🔒 `GET /api/recipes/{id}/check` | So tủ một món |
| 🔒 `POST /api/recipes/check-many` | So tủ cả mâm 1–3 món, kèm đồ thay thế |
| 🔒 `POST /api/recipes/{id}/cooked` | Bấm "đã nấu", trừ tủ ngay, không theo hướng dẫn. Thiếu đồ phụ vẫn được, thiếu thành phần chính thì báo lỗi |
| 🔒 `POST /api/recipes` | Khách thêm món |
| 🔒 `PUT /api/recipes/{id}` | Sửa món của mình |
| 🔒 `DELETE /api/recipes/{id}` | Xóa món của mình |

### Đi chợ (6)

| API | Việc |
|---|---|
| 🔒 `GET /api/shopping` | Danh sách cần mua |
| 🔒 `POST /api/shopping` | Thêm một thứ. Gửi lại thì thay số, không cộng dồn |
| 🔒 `POST /api/shopping/from-meal` | Thêm hết phần thiếu của cả mâm |
| 🔒 `PUT /api/shopping/{ingredientId}` | Sửa số cần mua |
| 🔒 `DELETE /api/shopping/{ingredientId}` | Xóa khỏi danh sách |
| 🔒 `POST /api/shopping/{ingredientId}/bought` | Đã mua: cộng vào tủ. `keepRemaining: true` thì giữ phần chưa mua đủ |

### Buổi nấu (10)

| API | Việc |
|---|---|
| 🔒 `POST /api/cooking-sessions` | Tạo buổi nấu, backend xếp lịch rồi lưu |
| 🔒 `GET /api/cooking-sessions/current` | Buổi nấu đang dở, gọi khi mở lại app |
| 🔒 `GET /api/cooking-sessions/{id}` | Xem một buổi nấu |
| 🔒 `PUT /api/cooking-sessions/{id}/recipes/{recipeId}/ingredients/{ingredientId}` | Đã soạn, bỏ ra, hoặc thay thế |
| 🔒 `POST /api/cooking-sessions/{id}/start` | Bật bếp, chỉ được khi soạn đủ. Lấy đồ khỏi tủ, chia cho từng món |
| 🔒 `PUT /api/cooking-sessions/{id}/tasks/{taskOrder}/done` | Xong một việc. Quên bấm thì gửi `?minutesAgo=10` |
| 🔒 `POST /api/cooking-sessions/{id}/tasks/{taskOrder}/more-time` | Chưa chín, nấu thêm 1–60 phút |
| 🔒 `POST /api/cooking-sessions/{id}/busy` | Báo bận 1–60 phút. Hai người nấu thì gửi thêm `cook` để người kia làm thay |
| 🔒 `POST /api/cooking-sessions/{id}/back` | Tôi về rồi: nồi đã tắt nấu tiếp phần còn thiếu |
| 🔒 `POST /api/cooking-sessions/{id}/cancel` | Hủy buổi nấu, món chưa xong thì trả đồ lại tủ |

### Yêu thích và lịch sử (4)

| API | Việc |
|---|---|
| 🔒 `GET /api/favorites` | Các món thích |
| 🔒 `PUT /api/favorites/{recipeId}` | Thích |
| 🔒 `DELETE /api/favorites/{recipeId}` | Bỏ thích |
| 🔒 `GET /api/cooking-history?page=1&pageSize=20` | Lịch sử nấu, mới nhất trước |

Ngoài ra có `GET /api/health` để thử xem điện thoại đã nối được tới server chưa.

JSON mẫu của từng API: [khach-flutter.md](api/khach-flutter.md), [nau-nhieu-mon-flutter.md](api/nau-nhieu-mon-flutter.md), [tủ lạnh](api/N1-5-flutter.md), [đi chợ](api/N1-6-flutter.md), [đã nấu](api/N1-7-flutter.md).

## 3. Bảng trong database

| Nhóm | Bảng |
|---|---|
| Tài khoản | `Users`, `RefreshTokens` |
| Món ăn | `Recipes`, `RecipeIngredients`, `RecipeSteps`, `RecipeStepActions`, `RecipeStepIngredients`, `RecipeStepTechniques` |
| Danh mục | `Ingredients`, `IngredientSubstitutes`, `HeatLevels`, `Techniques`, `Measures`, `IngredientMeasures`, `CookingModeSettings` |
| Của từng khách | `FridgeItems`, `ShoppingItems`, `FavoriteRecipes`, `CookingConfirmations` |
| Buổi nấu | `CookingSessions`, `CookingSessionRecipes`, `CookingSessionIngredients`, `CookingTasks` |

## 4. Bài toán khó nằm ở file nào

| Bài toán | File |
|---|---|
| Xếp lịch nhiều món, chia việc cho 2 người | `Services/CookingScheduler.cs`, `Services/ScheduleSearch.cs` |
| Viết câu hướng dẫn theo đồ đang dùng thật | `Services/StepText.cs` |
| Chọn việc làm ngay, canh nồi khỏi cháy | `Services/CookingGuide.cs` |
| Tạo buổi nấu, giữ đồ cho từng món, hủy thì trả lại | `Services/CookingSessionService.cs` (`HoldAsync`, `ReturnHeldAsync`) |
| Hai việc cùng lúc không đụng nhau | `Services/InventoryTransaction.cs` |
| Cộng nhu cầu cả mâm, đồ thay thế | `Services/MealService.cs` |
| Gợi ý món | `Services/SuggestionService.cs` |
| Đổi g, ml sang muỗng, vá | `Services/KitchenMeasure.cs` |
| Đăng nhập, hai loại token | `Services/AuthService.cs` |

## 5. Chưa có hoặc còn hạn chế

Biết trước để không bị bất ngờ lúc demo:

1. **Dữ liệu có sẵn trong repo mới 2 trong 11 món nấu theo hướng dẫn được:** canh chua cá lóc và rau muống xào tỏi. Nạp thêm file `nap_du_lieu_mau.sql` (gửi riêng, không nằm trong repo) thì đủ 40 món.
2. **Món khách tự viết** thì app giữ nguyên câu chữ, chỉ ghi thêm "Đã bỏ cà chua, bỏ qua phần này". Chỉ món có dữ liệu trong `RecipeStepActions` mới tự bỏ được từng câu.
3. **Lịch nấu là lịch ngắn nhất tìm được trong 1,2 triệu lần thử**, chưa chứng minh là ngắn nhất tuyệt đối. Mâm 3 món còn có thể bị báo không xếp được khi hết số lần thử. Nhiều người ăn hơn thì không bao giờ ra lịch ngắn hơn (đã thử 1–8 người).
4. **Hai người nấu dùng chung một tài khoản, một màn hình.** Chưa chia ra hai điện thoại.
5. Số phút, chỉ số 10% và 15%, quy đổi muỗng và vá đều là **ước lượng**, chưa đo thật.
6. Tủ lạnh và đi chợ chỉ nhập bằng g, ml, quả.
7. Chưa có: admin, tải ảnh cho món tự thêm, đổi hoặc quên mật khẩu, nút Authorize trên Swagger.
8. `WeatherForecast` là file mẫu của Visual Studio, nên xóa trước khi nộp.

9. **Chưa có dinh dưỡng**, và chưa có danh sách "nhà luôn có sẵn". Hết muối thì app vẫn báo thiếu, nhưng bỏ ra là nấu được. Dinh dưỡng do nhóm trưởng quyết.
10. Hủy giữa chừng thì app trả hết đồ của món chưa xong, kể cả thứ đã cắt hoặc đã cho vào nồi. Người nấu tự sửa lại tủ.

Kiểm thử: 119/119 ca đạt, xem [TEST_CASE.md](../tests/TEST_CASE.md). Tự chạy lại toàn bộ 10 bộ test trên database tạm, khoảng 3 phút:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\Run-AllTests.ps1
```
