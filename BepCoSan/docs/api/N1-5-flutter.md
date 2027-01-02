# Hợp đồng API cho Flutter — N1-5

URL phát triển: `https://localhost:7182` (profile `https`). Thiết bị thật dùng profile `wifi` và IP LAN hiện tại, cổng 5080. Không dùng `localhost` của điện thoại để trỏ tới PC.

Các route dưới đây đều cần `Authorization: Bearer <accessToken>`. UserId kiểu Guid lấy từ token đã xác thực; không nhận UserId trong body/query. `/api/recipes`, `/api/recipes/{id}` và `/api/ingredients` vẫn công khai.

| Method | Route | Request | Thành công | Lỗi |
|---|---|---|---|---|
| GET | `/api/fridge` | Không body | 200, mảng mục tủ | 401 |
| POST | `/api/fridge` | `{ "ingredientId":"trung_ga", "quantity":2, "nearestExpiryDate":null }` | 201, mục mới | 400 định lượng; 401; 404 nguyên liệu; 409 đã có |
| PUT | `/api/fridge/{ingredientId}` | `{ "quantity":3, "nearestExpiryDate":"2030-01-10" }` | 204, không body | 400; 401; 404 mục không thuộc tủ hiện tại |
| DELETE | `/api/fridge/{ingredientId}` | Không body | 204, không body | 401; 404 |
| GET | `/api/recipes/{id}/check` | Không body | 200, kết quả đối chiếu | 401; 404 công thức; 409 thiếu/sai dữ liệu công thức |

GET fridge trả ví dụ:

```json
[{"ingredientId":"trung_ga","name":"Trứng gà","unit":"quả","quantity":2,"nearestExpiryDate":null,"heldQuantity":0}]
```

`heldQuantity` là phần đã lấy ra cho buổi nấu đang dở, **không** nằm trong `quantity`. Chỉ có ở GET.

POST trả cùng cấu trúc một object. Số lượng POST/PUT phải >0, <=99999999.99, tối đa 2 chữ số thập phân. PUT thay thế số lượng và hạn dùng, không cộng dồn. POST trùng trả 409 và không đổi tồn. Xóa mục không tồn tại trả 404. `nearestExpiryDate` là `YYYY-MM-DD` hoặc `null`; không gửi trường này trong PUT cũng tương đương null.

GET check trả ví dụ:

```json
{"recipeId":"mon_gao","hasIngredientData":true,"isEnough":false,"ingredients":[{"ingredientId":"gao","name":"Gạo","unit":"g","requiredQuantity":300,"availableQuantity":200,"missingQuantity":100,"isEnough":false}],"code":null,"message":null}
```

Đối chiếu theo IngredientId. Không có trong tủ: availableQuantity=0. missingQuantity=max(0, requiredQuantity-availableQuantity). Không tự đổi đơn vị. Các trường định lượng là JSON number; isEnough là boolean. Check không giữ chỗ/trừ tồn; phải kiểm tra lại khi xác nhận nấu.

Công thức chưa có nguyên liệu trả **409**:

```json
{"recipeId":"mon_chua_nhap","hasIngredientData":false,"isEnough":false,"ingredients":[],"code":"recipe_ingredients_missing","message":"Công thức chưa có dữ liệu nguyên liệu."}
```

Định lượng công thức <=0 trả 409 với `code=recipe_ingredients_invalid`, isEnough=false. `code`, `message` nullable ở kết quả 200; các trường khác của check không nullable. Lỗi fridge có `{ "message":"..." }`, lỗi validation 400 có thể là ValidationProblemDetails; 401/404 có thể không có body nên client xử lý theo HTTP status trước.

## File và migration

Thêm CurrentUser, RecipeCheckResponse, IRecipeStockService, RecipeStockService; cập nhật RecipesController và Program. PUT/DELETE đang có được giữ nguyên và kiểm thử lại. Không cần migration N1-5 mới; ThemBangTuLanh đã áp dụng trên máy này.

File: `Authentication/CurrentUser.cs`, `Dtos/RecipeCheckResponse.cs`, `Services/IRecipeStockService.cs`, `Services/RecipeStockService.cs`, `Controllers/RecipesController.cs`, `Program.cs`; bộ test `tests/BepCoSan.ApiChecks/{BepCoSan.ApiChecks.csproj,Program.cs,ApiChecks.cs}`. `BepCoSan.csproj` loại nguồn/content test khỏi web build; `BepCoSan.http` dùng base URL HTTPS hiện tại và có request ví dụ cho các task.

## Kiểm thử

Lệnh: `dotnet run --project tests/BepCoSan.ApiChecks -- N15 https://localhost:7182`.
Các fixture và tài khoản giả có ID riêng; chỉ xóa đúng dữ liệu do lần chạy đó tạo.

Đã chạy thật: build 0 lỗi/0 cảnh báo; GET/POST/PUT/DELETE tủ: 200/201/204/204; POST trùng 409; PUT/DELETE mục của tài khoản khác 404; quantity 0/âm/quá lớn/quá 2 số lẻ 400; check thiếu/đủ 200 (300 g cần, 200 g có, thiếu 100 g); không có trong tủ available=0; công thức trống 409; công thức không tồn tại 404; thiếu token 401; hai catalog công khai 200. Không có ca N1-5 dự kiến nào chưa chạy.
