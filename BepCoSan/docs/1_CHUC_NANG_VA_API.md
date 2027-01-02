# File 1: Chức năng và API đã có trong code

Cập nhật 02/01/2027, đối chiếu với nhánh `feature/nau-nhieu-mon`.

**Một câu để nhớ:** app dạy nấu ăn, dắt tay người mới nấu một mâm cơm Việt từ đồ có sẵn trong tủ.

- Backend: ASP.NET Core (.NET 10), Entity Framework Core, SQL Server.
- Có **41 API chức năng** và 1 API kiểm tra server.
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
| 8 | Thiếu đồ | Bỏ ra, thay thế, hoặc thêm vào danh sách đi chợ |
| 9 | Đi chợ | Mua xong tự vào tủ. Mua chưa đủ thì giữ lại phần còn thiếu |
| 10 | Nấu theo hướng dẫn | 1–3 món, nhanh hoặc chậm, từng món hoặc xen kẽ, 1–2 bếp. Mỗi lúc chỉ một việc |
| 11 | Canh nồi | Báo nồi tới lúc làm tiếp, quá giờ, hoặc phải tắt bếp khi người nấu bận |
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
| 🔒 `GET /api/recipes/suggestions?servings=4` | Gợi ý món từ tủ lạnh |
| 🔒 `GET /api/recipes/{id}/check` | So tủ một món |
| 🔒 `POST /api/recipes/check-many` | So tủ cả mâm 1–3 món, kèm đồ thay thế |
| 🔒 `POST /api/recipes/{id}/cooked` | Bấm "đã nấu", trừ tủ ngay, không theo hướng dẫn |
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

### Buổi nấu (8)

| API | Việc |
|---|---|
| 🔒 `POST /api/cooking-sessions` | Tạo buổi nấu, backend xếp lịch rồi lưu |
| 🔒 `GET /api/cooking-sessions/current` | Buổi nấu đang dở, gọi khi mở lại app |
| 🔒 `GET /api/cooking-sessions/{id}` | Xem một buổi nấu |
| 🔒 `PUT /api/cooking-sessions/{id}/recipes/{recipeId}/ingredients/{ingredientId}` | Đã soạn, bỏ ra, hoặc thay thế |
| 🔒 `POST /api/cooking-sessions/{id}/start` | Bật bếp, chỉ được khi soạn đủ |
| 🔒 `PUT /api/cooking-sessions/{id}/tasks/{taskOrder}/done` | Xong một việc |
| 🔒 `POST /api/cooking-sessions/{id}/busy` | Báo bận 1–60 phút |
| 🔒 `POST /api/cooking-sessions/{id}/cancel` | Hủy buổi nấu |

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
| Món ăn | `Recipes`, `RecipeIngredients`, `RecipeSteps`, `RecipeStepIngredients`, `RecipeStepTechniques` |
| Danh mục | `Ingredients`, `IngredientSubstitutes`, `HeatLevels`, `Techniques`, `Measures`, `IngredientMeasures`, `CookingModeSettings` |
| Của từng khách | `FridgeItems`, `ShoppingItems`, `FavoriteRecipes`, `CookingConfirmations` |
| Buổi nấu | `CookingSessions`, `CookingSessionRecipes`, `CookingSessionIngredients`, `CookingTasks` |

## 4. Bài toán khó nằm ở file nào

| Bài toán | File |
|---|---|
| Xếp lịch nhiều món | `Services/CookingScheduler.cs` |
| Chọn việc làm ngay, canh nồi khỏi cháy | `Services/CookingGuide.cs` |
| Tạo buổi nấu, trừ tủ | `Services/CookingSessionService.cs` |
| Cộng nhu cầu cả mâm, đồ thay thế | `Services/MealService.cs` |
| Gợi ý món | `Services/SuggestionService.cs` |
| Đổi g, ml sang muỗng, vá | `Services/KitchenMeasure.cs` |
| Đăng nhập, hai loại token | `Services/AuthService.cs` |

## 5. Chưa có hoặc còn hạn chế

Biết trước để không bị bất ngờ lúc demo:

1. **Chỉ 2 trong 11 món nấu theo hướng dẫn được:** canh chua cá lóc và rau muống xào tỏi. 9 món kia chưa có số phút, nhưng vẫn xem, so tủ, đi chợ và bấm "đã nấu" được.
2. **Chữ trong bước không tự đổi** khi bỏ hoặc thay nguyên liệu. Bỏ cá thì vẫn còn bước "Làm sạch cá", thay me bằng chanh thì bước vẫn ghi "dầm me". Phần danh sách nguyên liệu của bước thì có đổi.
3. **Lịch nấu là lịch tốt, không chắc là ngắn nhất.** Ví dụ nấu nhanh xen kẽ 2 bếp: 2 người ra 60 phút, 3 người lại ra 55 phút.
4. **Nấu chậm, xen kẽ với 1 bếp lâu hơn nấu từng món** (105 so với 101 phút), vì phải sơ chế hết trước rồi mới bật bếp.
5. Số phút, chỉ số 10% và 15%, quy đổi muỗng và vá đều là **ước lượng**, chưa đo thật.
6. Tủ lạnh và đi chợ chỉ nhập bằng g, ml, quả.
7. Chưa có: admin, tải ảnh cho món tự thêm, đổi hoặc quên mật khẩu, nút Authorize trên Swagger.
8. `WeatherForecast` là file mẫu của Visual Studio, nên xóa trước khi nộp.

Kiểm thử: 75/75 ca đạt, xem [TEST_CASE.md](../tests/TEST_CASE.md).
