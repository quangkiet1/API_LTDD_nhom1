# Hợp đồng API cho Flutter — N1-7

Base URL: `https://localhost:7182` (profile https). Endpoint **cần Bearer token**; UserId Guid chỉ lấy từ token đã xác thực.

## Xác nhận đã nấu

`POST /api/recipes/{id}/cooked`

```json
{"requestId":"3c65c329-f7aa-473c-8473-3ea84120a594"}
```

requestId là Guid bắt buộc, khác Guid rỗng. Flutter tạo ID **một lần cho một lần người dùng bấm xác nhận**, giữ lại ID khi retry hoặc khi không rõ request trước đã thành công chưa. Một lần nấu mới dùng ID mới. Không gửi UserId hoặc lượng tồn từ client.

Recipe ID được trim trước khi tra cứu và kiểm tra phát lại, giữ nhất quán khi route vô tình có khoảng trắng.

200 lần đầu:

```json
{"requestId":"3c65c329-f7aa-473c-8473-3ea84120a594","recipeId":"trung_luoc","cookedAt":"2026-12-30T03:00:00+00:00","isReplay":false,"notUsed":[]}
```

Gửi lại cùng requestId/công thức/tài khoản trả **200**, cùng cookedAt, `isReplay=true`; không trừ thêm. Tất cả trường trong response thành công đều không nullable. cookedAt là ISO 8601 UTC. requestId được phân biệt theo tài khoản; cùng ID ở hai tài khoản không dùng chung dấu thao tác.

## Thiếu nguyên liệu hoặc thiếu dữ liệu

Server đọc lại tồn tại thời điểm xác nhận, trong giao dịch có khóa ghi theo tài khoản; không dùng kết quả /check trước đó do client gửi. Thiếu **đồ phụ** thì vẫn 200: không trừ thứ đó và ghi tên vào `notUsed` (bản phát lại thì `notUsed` rỗng). Nếu thiếu bất kỳ **thành phần chính** nào, **409**, không trừ bất kỳ dòng nào, không lưu dấu thành công:

```json
{"code":"insufficient_ingredients","message":"Tủ không đủ nguyên liệu; chưa trừ tồn.","check":{"recipeId":"trung_luoc","hasIngredientData":true,"isEnough":false,"ingredients":[{"ingredientId":"trung_ga","name":"Trứng gà","unit":"quả","requiredQuantity":2,"availableQuantity":1,"missingQuantity":1,"isEnough":false}],"code":null,"message":null}}
```

Danh sách check.ingredients có toàn bộ nguyên liệu, bao gồm dòng đủ (missingQuantity=0) và thiếu. Đơn vị giữ nguyên danh mục. Không có trong tủ: availableQuantity=0. `check.code`, `check.message` nullable trong trường hợp thiếu tồn thông thường.

Công thức trống trả 409 `code=recipe_ingredients_missing`, check.hasIngredientData=false, check.isEnough=false, ingredients=[]. Định lượng không hợp lệ trả `recipe_ingredients_invalid`. Không coi hai trường hợp này là đủ nguyên liệu. Sau khi bổ sung tồn/dữ liệu, có thể thử lại cùng requestId vì lần thất bại chưa ghi dấu thành công.

## Các lỗi khác

| HTTP | Code/hành vi |
|---|---|
| 400 | requestId thiếu/rỗng/sai Guid; lỗi validation hoặc `invalid_request_id` |
| 401 | Thiếu/không hợp lệ/hết hạn token; có thể không body |
| 404 | `recipe_not_found` |
| 409 | `request_id_conflict`: ID đã thành công cho công thức khác; không trừ tồn |
| 409 | `insufficient_ingredients`, `recipe_ingredients_missing`, `recipe_ingredients_invalid`: kèm check |
| 503 | `inventory_busy`: chờ khóa quá 15 giây; thử lại **cùng** requestId |

Lỗi nghiệp vụ khác có `{ "code":"...", "message":"..." }`, không có trường check. Client xử lý theo HTTP status/code trước khi đọc check.

Hai lần nấu khác requestId cạnh tranh phần tồn chỉ đủ một lần: một 200, một 409; tồn không âm. Hai request cùng requestId: cả hai 200, một lần trừ và một replay. Mua hàng, PUT/DELETE/POST tủ và nấu dùng chung khóa SQL theo tài khoản. Dấu thao tác và toàn bộ trừ tồn commit/rollback cùng nhau. Khi trừ hết, dòng tủ có thể còn quantity=0; đọc lại GET /api/fridge để cập nhật UI.

## File và migration

Thêm CookingConfirmation, CookingDtos, IRecipeCookingService/RecipeCookingService; cập nhật AppDbContext, Program, RecipesController và kiểm thử CookingChecks.

File: `Models/CookingConfirmation.cs`, `Dtos/CookingDtos.cs`, `Services/IRecipeCookingService.cs`, `Services/RecipeCookingService.cs`, `Services/RecipeStockService.cs` (chuẩn hóa recipe ID), `Controllers/RecipesController.cs`, `Data/AppDbContext.cs`, `Program.cs`, `tests/BepCoSan.ApiChecks/CookingChecks.cs`, migration `20261230022605_ThemXacNhanDaNau.cs` và `.Designer.cs`, `Migrations/AppDbContextModelSnapshot.cs`.

Migration `ThemXacNhanDaNau` chỉ tạo CookingConfirmations: PK(UserId,RequestId), FK Users và Recipes, index RecipeId. Không sửa/xóa bảng cũ. Dấu nấu giữ tham chiếu tới công thức (xóa công thức có dấu bị chặn); xóa tài khoản xóa các dấu của tài khoản đó.

Máy khác áp dụng đủ các migration đến N1-7 bằng PMC:

```powershell
Update-Database -Context AppDbContext -Project BepCoSan -StartupProject BepCoSan -Connection "Server=localhost\SQLEXPRESS;Database=BepCoSanDb;Trusted_Connection=True;TrustServerCertificate=True"
```

## Kiểm thử

Lệnh: `dotnet run --project tests/BepCoSan.ApiChecks -- N17 https://localhost:7182`.
Migration `20261230022605_ThemXacNhanDaNau` đã áp dụng vào BepCoSanDb trên localhost\SQLEXPRESS. Build 0 lỗi/0 cảnh báo; EF xác nhận không còn thay đổi model chưa có migration.

Đã chạy thật: thiếu token 401; requestId rỗng/sai 400; công thức không tồn tại 404; công thức trống/định lượng không dương 409; check ban đầu đủ nhưng tồn bị thay đổi trước khi xác nhận → cooked 409 và cả hai nguyên liệu giữ nguyên, chưa tạo dấu thành công. Bổ sung tồn rồi gửi cùng ID → 200; gửi lại → 200/isReplay=true, không trừ thêm, cùng cookedAt. ID dùng cho công thức khác → 409. Cùng ID ở tài khoản khác không ảnh hưởng nhau.

Đồng thời: cùng requestId → 200/200, đúng một lần trừ và một marker; hai ID tranh lượng tồn chỉ đủ một lần → 200/409, tồn không âm; cooked+bought → 200/200, không mất cập nhật; cooked+PUT → 200/204, đúng một thứ tự tuần tự; cooked+DELETE trong lần chạy thực tế → 200/204, không trừ một phần. Ca route có khoảng trắng cuối đã tái hiện lỗi replay 409, sửa trim và kiểm thử lại → 200/isReplay=true.

Toàn bộ ba stage N15→N16→N17 đã chạy lại và exit 0; fixture riêng đã được dọn. Không còn ca dự kiến nào chưa chạy. Kiểm thử này là chức năng/đồng thời cục bộ, không phải kiểm thử tải dài hoặc mất điện/mất kết nối SQL cưỡng bức.

Xác nhận bàn giao ngày 2026-12-30: build lại 0 lỗi/0 cảnh báo; SQL xác nhận hai migration mới đã áp dụng, PK ShoppingItems(UserId,IngredientId) và CookingConfirmations(UserId,RequestId) đúng; số tài khoản/nguyên liệu/công thức fixture `chk_` đều bằng 0. GET /api/health trả 200/status=ok, /swagger/index.html trả 200 và OpenAPI có đủ route của ba task. Phiên API kiểm thử được dừng sau xác nhận để giải phóng apphost/cổng; chọn profile https và F5 để chạy lại.
