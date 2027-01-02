# Hợp đồng API cho Flutter: nấu nhanh, nấu chậm, nấu nhiều món

Base URL: `https://localhost:7182` (profile https) hoặc `http://<IP máy chạy API>:5080` (profile wifi, dùng cho điện thoại thật).
API có dấu 🔒 cần `Authorization: Bearer <token>`. Lỗi nghiệp vụ trả `{ "code": "...", "message": "..." }`, hiện `message` cho người dùng được.

## 1. Luồng màn hình

```
Chọn món, số người, số bếp, nhanh/chậm
   ↓ POST /api/recipes/check-many          thiếu → POST /api/shopping/from-meal → đi chợ → kiểm tra lại
   ↓ POST /api/cooking-sessions            backend xếp lịch
Soạn nguyên liệu: tick, bỏ qua, thay thế
   ↓ POST .../start                        chưa soạn đủ thì bị chặn
Nấu: hiện guide.currentTaskOrder, bấm "Xong"
   ↓ PUT .../tasks/{order}/done            lặp lại tới khi status = done
```

Mở app: gọi `GET /api/cooking-sessions/current`. Có thì vào thẳng màn hình nấu, 404 thì vào trang chủ.

## 2. Danh sách API

| API | Việc |
|---|---|
| `GET /api/heat-levels` | 4 mức lửa: `level`, `name`, `flameSign` (nhìn ngọn lửa), `waterSign` (nhìn nước), `useFor`, `imageAsset` |
| `GET /api/cooking-modes` | Chỉ số nấu nhanh, nấu chậm trong database |
| `GET /api/techniques` | Từ điển kỹ thuật: `techniqueId`, `name`, `group`, `size`, `easySize` (so với đốt ngón tay, móng tay...), `description`, `imageAsset` |
| `GET /api/measures` | Đơn vị dễ hiểu: muỗng, vá, chén, nhúm, tép... kèm hình |
| `GET /api/recipes` | Như cũ, thêm `hasTiming`. **Chỉ cho chọn nấu theo lịch khi `hasTiming = true`** |
| `GET /api/recipes/{id}` | Như cũ. Mỗi bước thêm thời gian, `heat`, `doneSign`, `techniques` (đúng thứ tự làm), `ingredients` (lượng dùng) |
| 🔒 `POST /api/recipes/check-many` | So tủ cho cả mâm |
| 🔒 `POST /api/shopping/from-meal` | Thêm tổng số thiếu vào danh sách đi chợ. Bấm hai lần không cộng đôi |
| 🔒 `POST /api/shopping/{ingredientId}/bought` | Như cũ, thêm `keepRemaining`. `true` thì phần mua chưa đủ vẫn nằm lại |
| 🔒 `POST /api/cooking-sessions` | Tạo buổi nấu (201) |
| 🔒 `GET /api/cooking-sessions/current` | Buổi nấu đang dở |
| 🔒 `GET /api/cooking-sessions/{id}` | Xem buổi nấu |
| 🔒 `PUT .../{id}/recipes/{recipeId}/ingredients/{ingredientId}` | Soạn, bỏ qua, thay thế |
| 🔒 `POST .../{id}/start` | Bật bếp, lấy đồ khỏi tủ và giữ cho từng món |
| 🔒 `PUT .../{id}/tasks/{order}/done` | Xong một việc |
| 🔒 `POST .../{id}/busy` | Tôi đang bận, `{"minutes": 10}` |
| 🔒 `POST .../{id}/back` | Tôi về rồi, đã bật lại bếp |
| 🔒 `POST .../{id}/tasks/{order}/more-time` | Chưa chín, nấu thêm, `{"minutes": 3}` |
| 🔒 `POST .../{id}/cancel` | Hủy, trả đồ của món chưa xong về tủ |

Mọi API của buổi nấu trả về **toàn bộ** buổi nấu, nên Flutter chỉ cần một model và thay state bằng kết quả mới nhất.

## 3. So tủ cả mâm

```json
{"recipes":[{"recipeId":"canh_chua_ca_loc","servings":4},{"recipeId":"rau_muong_xao_toi","servings":3}]}
```

1–3 món, mỗi món 1–20 người, không trùng món. Trả về:

| Trường | Nghĩa |
|---|---|
| `isEnough` | Đủ hết |
| `canCook` | Đủ mọi thành phần chính, chỉ thiếu đồ phụ (ớt, hành), bỏ ra là nấu được |
| `enoughForPercent` | Thành phần chính trong tủ đủ cho bao nhiêu % khẩu phần. Dùng để gợi ý giảm số người |
| `ingredients[]` | `requiredQuantity`, `availableQuantity`, `missingQuantity`, `expiredQuantity`, `isOptional`, `usedInRecipes`, `optionalInRecipeIds`, `substitutes[]` |

- `optionalInRecipeIds`: thứ này là đồ phụ ở những món nào, tức là chỉ bỏ hoặc thay được ở các món đó.
- `substitutes[]` chỉ tính cho phần đồ phụ, và đã trừ phần mà chính mâm này cần. Ví dụ tủ có 15 ml nước mắm, rau đã cần 10 thì chỉ còn 5 để thay dầu hào.

## 4. Tạo buổi nấu

```json
{"mode":"fast","together":true,"burners":2,"cooks":1,"recipes":[{"recipeId":"canh_chua_ca_loc","servings":4},{"recipeId":"rau_muong_xao_toi","servings":3}]}
```

`cooks` là số người nấu, 1 hoặc 2, không gửi thì là 1. Hai người thì bước trước của một món xong mới tới bước sau, dù hai bước do hai người làm.

| | `together: false` (từng món) | `together: true` (nhiều món xen kẽ) |
|---|---|---|
| `mode: "slow"` | Làm lần lượt từng bước | Sơ chế hết rồi mới bật bếp, nghỉ 1 phút khi đổi món |
| `mode: "fast"` | Tận dụng lúc chờ trong cùng món | Tận dụng lúc chờ của món này để làm món kia |

Trả `tasks[]` đã xếp thứ tự. Một việc:

```json
{"taskOrder":6,"recipeId":"canh_chua_ca_loc","recipeName":"Canh chua cá lóc","stepOrder":5,
 "title":"Pha nước me",
 "content":"Hạ lửa nhỏ, múc ra một chén nước sôi. Dầm me trong chén nước đó cho tan. Lọc bỏ hạt rồi đổ nước me vào nồi.",
 "actions":[{"sortOrder":1,"content":"Hạ lửa nhỏ, múc ra một chén nước sôi.","doneSign":null},
   {"sortOrder":2,"content":"Dầm me trong chén nước đó cho tan.","doneSign":"Me tan hết"},
   {"sortOrder":3,"content":"Lọc bỏ hạt rồi đổ nước me vào nồi.","doneSign":"Nước me không còn hạt"}],
 "cook":1,
 "startMinute":29,"activeMinutes":3,"waitMinutes":0,"burner":1,
 "heat":{"level":1,"name":"Nhỏ","waterSign":"Bọt nhỏ ở mép nồi, mặt nước gần như yên","imageAsset":"images/heat/1.png"},
 "doneSign":"Me tan hết. Nước me không còn hạt.",
 "techniques":[{"techniqueId":"dam","name":"Dầm","group":"Nấu","size":null,"description":"...","imageAsset":null,
   "ingredientId":"me","ingredientName":"Me"}],
 "ingredients":[{"ingredientId":"me","name":"Me","unit":"g","quantity":40,"percent":100,"isSkipped":false}],
 "startAt":null,"doneAt":null}
```

`burner`, `heat`, `size`, `imageAsset`, `doneSign`, `startAt`, `doneAt` có thể null. `startAt` chỉ có sau khi bật bếp.

- `techniques[].size` là cỡ cắt của đúng `ingredientName`, ví dụ cá dày 3 cm. `easySize` nói cùng cỡ đó bằng vật quen thuộc: "2 ngón tay khép lại". Nên hiện cả hai.
- `techniques[].imageAsset` null khi món có cỡ riêng mà chưa có hình riêng. Lúc đó chỉ hiện chữ.
- `ingredients[]` là lượng dùng trong bước, đã nhân theo số người và đổi theo đồ thay thế.
- `actions[]` là các việc nhỏ, làm theo thứ tự. Nên hiện `title` và `actions`. Món khách tự viết thì `title` null, `actions` rỗng, khi đó hiện `content`.
- Câu chữ đã viết theo đồ đang dùng: đồ bỏ ra không còn được nhắc, đồ thay thế thì đổi tên. Bước chỉ dùng đồ đã bỏ thì **không có** trong `tasks`. `canSkip` của bản trước đã bỏ.
- `cook` là việc của người số mấy.

**Thời gian theo số người:** bước có `scalesWithServings = true` (sơ chế, đun nước) được cộng hoặc trừ theo bảng `CookingModeSettings`. Nấu nhanh 10%, nấu chậm 15% cho mỗi người chênh với khẩu phần gốc, trừ tối đa còn 50%. Sửa số trong bảng là đổi cách tính, không phải sửa code.

## 5. Soạn nguyên liệu

Gửi trường nào thì đổi trường đó:

```json
{"isPrepared":true}
{"isSkipped":true}
{"useIngredientId":"nuoc_mam"}
```

- Chỉ bỏ được thành phần phụ. Bỏ thành phần chính trả 409 `main_ingredient_required`.
- Đổi `isSkipped` thì backend **xếp lịch lại**, `tasks` và `totalMinutes` đổi theo. Công thức gốc không đổi.
- `isUnused = true`: không bỏ, nhưng bước dùng nó đã mất theo đồ khác. Không cần tick, không bị trừ tủ.
- Chỉ thay được **thành phần phụ**. Thay thành phần chính trả 409 `substitute_not_allowed`.
- Chỉ thay được bằng mã có trong `substitutes` của `check-many`. Gửi lại mã gốc để bỏ thay thế. Đổi xong phải tick lại.
- `isEnough = false` nghĩa là tủ không đủ cho tổng các món.

**Giữ đồ:** đang soạn thì tủ chưa bị đụng tới. Bấm bật bếp thì đồ rời khỏi tủ, `heldQuantity` của từng món ghi phần đang giữ. Từ lúc đó việc khác dùng tủ cũng không lấy được phần này. Xong món thì `heldQuantity` về 0, hủy thì đồ của món chưa xong về lại tủ. Nhớ tải lại tủ lạnh sau khi bật bếp và sau khi hủy.

## 6. Lúc đang nấu

`guide` cho biết phải hiện gì:

| Trường | Hiện gì |
|---|---|
| `currentTaskOrder` | Việc **làm ngay**. Null là đang chờ |
| `nextTaskOrder`, `nextAt` | Việc tiếp theo và giờ bắt đầu |
| `message` | Câu hiện sẵn cho người dùng |
| `pots[]` | Các nồi đang trên bếp, nồi gấp nhất đứng đầu |
| `reminders[]` | Giờ phải lật, đảo, hớt bọt trong lúc chờ: `at`, `text`, `recipeName`, `burner` |
| `needsReturn` | `true` thì hiện nút **Tôi về rồi** |
| `cooks[]` | Việc của từng người: `cook`, `currentTaskOrder`, `nextTaskOrder`, `nextAt`, `waitingForTaskOrder`, `message` |

Một người nấu thì các trường đầu là đủ. Hai người thì dùng `cooks[]`. `waitingForTaskOrder` khác null nghĩa là phải đợi người kia làm xong việc đó, chưa bấm được.

**Báo bận khi có hai người:** gửi `{"minutes":20,"cook":1}`. Việc của người 1 trong 20 phút tới chuyển sang người 2. Không gửi `cook` thì coi như cả hai cùng bận.

`pots[].state`:

| State | Nghĩa | Màu gợi ý |
|---|---|---|
| `cooking` | Đang nấu, đếm ngược tới `readyAt` | Xanh |
| `ready` | Tới lúc làm bước sau, trước `deadlineAt` | Vàng |
| `confirm` | Việc đã giao lâu mà chưa bấm Xong, hỏi lại người nấu | Vàng |
| `overdue` | Quá giờ | Đỏ |
| `turn_off` | Người nấu bận lâu hơn mức nồi chịu được, phải tắt bếp trước khi đi | Đỏ |
| `off` | Bếp đang tắt, chờ người nấu về. `remainingMinutes` là bật lại thì nấu thêm mấy phút | Xám |

Mỗi nồi còn có `taskOrder` (việc đang nằm trên bếp) và `nextTaskOrder` (việc sẽ bấm Xong tiếp theo). Câu hiện cho người dùng có sẵn ở `message`.

**Nhắc lật, đảo:** đặt thông báo trên máy (`flutter_local_notifications`) theo `reminders[].at`. Mỗi lần nhận dữ liệu mới thì hủy thông báo cũ rồi đặt lại, vì giờ có thể đã lùi.

**Quên bấm Xong:** nồi ở `confirm` hoặc `overdue` mà `nextTaskOrder` chính là việc đang làm thì hỏi "Xong từ lúc nào?": vừa xong, 5 phút trước, 10 phút trước. Gửi `PUT .../tasks/{order}/done?minutesAgo=10`. Không gửi thì tính là vừa xong. Backend không tính sớm hơn lúc giao việc.

**Tôi bận rồi về:**
1. Gửi `busy`. Nồi nào `turn_off` thì hiện thật to để người nấu tắt bếp.
2. Hết giờ bận hoặc về sớm: nồi thành `off`, `message` ghi "bật lại bếp, nấu thêm 16 phút".
3. Người nấu bật bếp rồi bấm **Tôi về rồi** (`back`). Chưa bấm thì `currentTaskOrder` là null, app không giao việc mới.
4. Nhìn nồi thấy đã chín sẵn thì bấm Xong `nextTaskOrder` luôn cũng được.

**Chưa chín:** nút "Nấu thêm" gửi `more-time` với `taskOrder` của nồi, 1–60 phút. Chỉ dùng được khi nồi đang trên bếp, không thì trả 409 `pot_not_cooking`.

**Đồng hồ:** không lưu "còn bao nhiêu giây". Lấy `readyAt` trừ giờ hiện tại. Giờ điện thoại có thể lệch, nên tính `lệch = serverTime - DateTime.now()` mỗi lần nhận dữ liệu rồi cộng vào.

**Khi nào gọi lại API:** sau mỗi lần bấm nút, khi tới `nextAt`, khi tới `readyAt` hoặc `deadlineAt` của nồi, và khi app được mở lại. Không cần gọi mỗi giây.

**Bấm "Xong" sớm được.** Backend chỉ bắt đúng thứ tự trong cùng một món, không bắt chờ đủ giờ, vì người nấu nhìn dấu hiệu chín chứ không nhìn đồng hồ. Khi đang chờ, hãy cho bấm `nextTaskOrder`. Nhờ vậy cũng demo được hết buổi nấu trong vài phút.

## 7. Mã lỗi

| HTTP | code | Nghĩa |
|---|---|---|
| 400 | `duplicate_recipe` | Chọn trùng món |
| 404 | `recipe_not_found`, `session_not_found`, `task_not_found`, `session_ingredient_not_found`, `no_active_session` | Không tìm thấy, hoặc của tài khoản khác |
| 400 | `cook_not_found` | Báo người số 2 bận mà buổi nấu chỉ có một người |
| 409 | `recipe_timing_missing` | Món chưa có số liệu thời gian |
| 409 | `schedule_not_found` | Không xếp được để các món xong cùng lúc |
| 409 | `session_active` | Đang có buổi nấu chưa xong |
| 409 | `not_prepared`, `insufficient_ingredients` | Chưa soạn đủ, hoặc tủ không đủ. `message` ghi thiếu gì, bao nhiêu |
| 409 | `main_ingredient_required`, `all_ingredients_skipped`, `substitute_not_allowed` | Không được bỏ thành phần chính, không được bỏ hết, không được thay |
| 409 | `step_out_of_order`, `session_status` | Sai thứ tự bước, sai trạng thái |
| 503 | `inventory_busy` | Thử lại |

400 do sai định dạng (thiếu `mode`, số người ngoài 1–20...) trả theo mẫu `ValidationProblemDetails` của ASP.NET, không có `code`.

## 8. Ảnh

`imageAsset` là đường dẫn trên backend, ghép với Base URL:

```dart
Image.network('$baseUrl/${recipe.imageAsset}')
```

## 9. Cài trên máy khác

1. Lấy code, chạy `Update-Database` (migration `ThemNauNhieuMon`).
2. Chạy lần lượt các file trong `DuLieu`: `1_mon_viet`, `2_ca_bop_kho`, `3_quy_chuan`, `4_demo_canh_chua_rau_muong`. Database đã có sẵn món hay nguyên liệu trùng mã thì file 1 và 2 báo trùng khóa và không thêm gì.
3. Chạy `DuLieu/kiem_tra.sql`, cột `SoLoi` phải toàn số 0.

Kiểm thử: `dotnet run --project tests/BepCoSan.ApiChecks -- LICH`, và `MAM`, `BUOINAU`, `KHACH` khi API đang chạy. Kết quả từng ca của `KHACH` nằm ở [TEST_CASE.md](../../tests/TEST_CASE.md).
