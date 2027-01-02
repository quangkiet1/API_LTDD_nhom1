# Hợp đồng API cho Flutter: tài khoản, món của khách, gợi ý, yêu thích, lịch sử

🔒 = cần `Authorization: Bearer <accessToken>`. Nấu nhiều món xem [nau-nhieu-mon-flutter.md](nau-nhieu-mon-flutter.md).

## 1. Tự đăng nhập

`POST /api/auth/login` trả thêm refresh token:

```json
{"accessToken":"...","expiresAt":"...","refreshToken":"...","refreshExpiresAt":"..."}
```

| API | Khi nào gọi |
|---|---|
| `POST /api/auth/refresh` `{"refreshToken":"..."}` | Mở app, hoặc khi API khác trả 401. Trả như `login` |
| `POST /api/auth/logout` `{"refreshToken":"..."}` | Bấm đăng xuất. Luôn trả 204 |

- Lưu `refreshToken` bằng `flutter_secure_storage`, không lưu vào `SharedPreferences`.
- `accessToken` sống 60 phút. Gặp 401 thì gọi `refresh` một lần rồi gửi lại request cũ.
- Mỗi lần `refresh`, hạn đăng nhập dời thêm 90 ngày. Quá 90 ngày không mở app thì `refresh` trả 401, lúc đó đưa về màn hình đăng nhập.
- Đổi số ngày ở `Jwt:RefreshTokenDays` trong `appsettings.json`.

## 2. Gợi ý món từ tủ lạnh

🔒 `GET /api/recipes/suggestions?servings=4` (bỏ `servings` thì lấy khẩu phần gốc). Món nấu được đứng đầu.

Có thứ không ăn được thì thêm `exclude`, nhiều thứ thì lặp lại: `?exclude=ca_loc&exclude=dau_hao`. Món có thứ đó là **thành phần chính** thì không trả về. Chỉ là đồ phụ thì vẫn trả về và thứ đó nằm trong `skipIngredientIds`.

| Trường | Nghĩa |
|---|---|
| `isEnough` | Đủ hết |
| `canCook` | Đủ mọi thành phần chính, chỉ thiếu đồ phụ |
| `matchPercent` | Có đủ bao nhiêu % số nguyên liệu |
| `missing[]` | Thiếu gì, bao nhiêu, `isOptional` |
| `expiringSoon[]` | Tên đồ còn từ 3 ngày trở xuống là hết hạn |
| `skipIngredientIds[]` | Đồ phụ cần bỏ. Gửi nguyên danh sách này khi so tủ hoặc tạo buổi nấu là nấu được |

Đồ đã hết hạn không được tính là có.

## 3. Khách tự thêm món

| API | Việc |
|---|---|
| 🔒 `POST /api/recipes` | Thêm món, trả 201 và chi tiết món |
| 🔒 `PUT /api/recipes/{id}` | Sửa, gửi lại toàn bộ món |
| 🔒 `DELETE /api/recipes/{id}` | Xóa, trả 204 |

```json
{
  "name":"Trứng xào cà chua","category":"Món xào","cookTimeMinutes":15,"servings":2,
  "ingredients":[
    {"ingredientId":"trung_ga","quantity":3,"isOptional":false},
    {"ingredientId":"ca_chua","quantity":2,"isOptional":false},
    {"ingredientId":"hanh_la","quantity":10,"isOptional":true}],
  "steps":[
    {"content":"Cắt múi cà chua.","activeFast":4,"scalesWithServings":true,
     "techniques":[{"techniqueId":"cat_mui","ingredientId":"ca_chua"}],
     "ingredients":[{"ingredientId":"ca_chua","percent":100}]},
    {"content":"Xào cà chua rồi đổ trứng vào.","activeFast":5,"heatLevel":2,"doneSign":"Trứng vừa đông"},
    {"content":"Tắt bếp, rắc hành lá.","activeFast":1,"heatLevel":0}]
}
```

- Mỗi bước chỉ bắt buộc `content`. Có `activeFast` ở mọi bước thì món xếp lịch được. Để trống `activeSlow`, `waitMinutes`, `holdMinutes` thì backend tự điền.
- Lúc chờ phải lật, đảo thì thêm `remindEvery` (cứ mấy phút nhắc một lần, phải ít hơn `waitMinutes`) và `remindText` (nhắc làm gì). Có một thì phải có cả hai.
- Chỉ chủ món nhìn thấy. `GET /api/recipes` và `GET /api/recipes/{id}` có thêm `isMine`, `isFavorite`; nhớ gửi token thì mới thấy món của mình.
- Nguyên liệu phải có trong `GET /api/ingredients`. Chưa có API tải ảnh, nên `imageAsset` của món tự thêm là null.

### Nhập và hiện bằng muỗng, vá

`GET /api/ingredients` trả thêm `measures[]` của từng nguyên liệu, dùng để đổ vào ô chọn đơn vị:

```json
{"ingredientId":"duong","name":"Đường","unit":"g","measures":[
  {"measureId":"muong_ca_phe","name":"Muỗng cà phê","baseQuantity":4,"step":0.25},
  {"measureId":"muong_canh","name":"Muỗng canh","baseQuantity":12,"step":0.5}]}
```

**Gửi lên:** thêm `measureId` thì `quantity` là số muỗng, vá. Bỏ trống thì là g, ml, quả như cũ.

```json
{"ingredientId":"nuoc_mam","quantity":2,"measureId":"muong_canh","isOptional":false}
```

Trong bước nấu, ghi `percent` **hoặc** `quantity` kèm `measureId`, không ghi cả hai.

**Nhận về:** mỗi nguyên liệu (chi tiết món, từng bước, buổi nấu) có `easyAmount`:

```json
{"quantity":20,"unit":"ml","easyAmount":{"text":"1 muỗng canh và 1 muỗng cà phê","isApproximate":false,
  "parts":[{"measureId":"muong_canh","name":"Muỗng canh","quantity":1,"imageAsset":"images/measures/muong_canh.png"},
           {"measureId":"muong_ca_phe","name":"Muỗng cà phê","quantity":1,"imageAsset":"images/measures/muong_ca_phe.png"}]}}
```

- Hiện `text` là đủ. Muốn vẽ hình thì lặp qua `parts`. `parts` trống là món đó cân theo g hoặc đếm quả.
- `isApproximate = true` là lệch trên 5%, `text` đã có sẵn chữ "khoảng".
- Chi tiết món có thêm `measureId`, `measureQuantity`: đúng số người dùng đã nhập, để đổ lại vào form sửa.
- Tủ lạnh và đi chợ vẫn nhập bằng g, ml, quả.

## 4. Yêu thích và lịch sử

| API | Việc |
|---|---|
| 🔒 `GET /api/favorites` | Danh sách món thích, cùng dạng với `GET /api/recipes` |
| 🔒 `PUT /api/favorites/{recipeId}` | Thích. Gọi nhiều lần vẫn 204 |
| 🔒 `DELETE /api/favorites/{recipeId}` | Bỏ thích. Gọi nhiều lần vẫn 204 |
| 🔒 `GET /api/cooking-history?page=1&pageSize=20` | Lịch sử, mới nhất trước |

Lịch sử trả `page`, `pageSize`, `total`, `items[]`. `source` là `session` (nấu theo hướng dẫn) hoặc `quick` (bấm "đã nấu"). `recipes[].isAvailable = false` là món đã bị xóa, đừng cho bấm vào. Buổi nấu đã hủy không có trong lịch sử.

## 5. Bỏ nguyên liệu không ăn được

`isOptional = false` là **thành phần chính** (thịt, cá, rau chính, thứ tạo vị riêng như me), `true` là **thành phần phụ** (hành tím, rau thơm, gia vị nêm). **Chỉ bỏ được thành phần phụ.** Bỏ thành phần chính trả 409 `main_ingredient_required`, vì thiếu nó thì không còn là món đó. Món khách tự thêm phải có ít nhất một thành phần chính.

| Lúc nào | Cách gửi |
|---|---|
| So tủ, đi chợ, tạo buổi nấu | Thêm `skipIngredientIds` vào từng món: `{"recipeId":"canh_chua_ca_loc","servings":4,"skipIngredientIds":["ot"]}` |
| Đang soạn đồ | `PUT .../ingredients/{id}` với `{"isSkipped":true}` |
| Bấm "đã nấu" | `POST /api/recipes/{id}/cooked` với `{"requestId":"...","skipIngredientIds":["ot"]}` |

Nguyên liệu đã bỏ thì không tính là thiếu, không vào danh sách đi chợ và không trừ trong tủ.

Bấm "đã nấu" mà thiếu đồ phụ thì **không cần** gửi `skipIngredientIds`: backend tự coi là không dùng, trả 200 và ghi tên vào `notUsed`.

## 6. Thay đổi ở tủ lạnh và đi chợ

- `POST /api/fridge`: đồ đang còn 0 thì thêm lại được, trả 201. Còn hàng thì vẫn 409.
- `POST /api/shopping/{id}/bought`: thêm `expiryDate` (có thể bỏ trống). Đồ cũ đã hết hạn sẽ bị bỏ khỏi tủ, số đã bỏ nằm ở `discardedQuantity`.
- `GET /api/recipes/{id}/check`: thêm `canCook`, và `isOptional`, `expiredQuantity` ở từng nguyên liệu.

## 7. Mã lỗi mới

| HTTP | code | Nghĩa |
|---|---|---|
| 400 | `recipe_invalid` | Món nhập sai, xem `message` |
| 409 | `main_ingredient_required` | Bỏ thành phần chính |
| 400 | `invalid_recipe` | Danh sách món có phần tử rỗng |
| 400 | `skip_ingredient_invalid` | Món không có nguyên liệu muốn bỏ |
| 403 | `recipe_read_only` | Món có sẵn, không sửa hay xóa được |
| 409 | `recipe_in_use` | Món đang được nấu dở |
| 409 | `all_ingredients_skipped` | Không thể bỏ hết nguyên liệu |
