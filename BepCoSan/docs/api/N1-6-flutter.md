# Hợp đồng API cho Flutter — N1-6

Base URL: `https://localhost:7182`; profile `wifi` dùng IP LAN PC, cổng 5080. **Tất cả** endpoint đi chợ cần Bearer token. UserId lấy từ token đã xác thực, không nhận từ client.

| Method | Route | JSON request | Thành công | Lỗi |
|---|---|---|---|---|
| GET | `/api/shopping` | Không body | 200, mảng | 401 |
| POST | `/api/shopping` | `{"ingredientId":"trung_ga","quantity":2}` | 201 tạo mới; 200 thay số cần mua của mục đã có | 400; 401; 404 nguyên liệu |
| PUT | `/api/shopping/{ingredientId}` | `{"quantity":3}` | 204 không body | 400; 401; 404 mục của tài khoản hiện tại không có |
| DELETE | `/api/shopping/{ingredientId}` | Không body | 204 không body | 401; 404 |
| POST | `/api/shopping/{ingredientId}/bought` | `{"quantity":1.5}` | 200, đã cộng số thực mua và xóa mục | 400; 401; 404 mục không còn; 409 tổng tồn vượt giới hạn |

GET trả ví dụ; POST trả một object cùng cấu trúc:

```json
[{"ingredientId":"trung_ga","name":"Trứng gà","unit":"quả","quantity":2}]
```

Không có trường nullable trong ShoppingItemResponse/BoughtShoppingItemResponse. Quantity là JSON number, >0, <=99999999.99, tối đa 2 số thập phân. IngredientId bắt buộc, tối đa 64 ký tự; ID được trim và phải có trong danh mục.

## Thêm phần thiếu và gửi lại

Gọi `/api/recipes/{id}/check`, chọn các dòng `missingQuantity>0`, dùng missingQuantity làm quantity khi POST `/api/shopping`. POST **đặt lại** số cần mua, không cộng dồn. Ví dụ gửi `quantity=100` hai lần vẫn chỉ có một dòng cần 100; gửi tiếp 70 thì dòng đó thành 70. Không tự tổng hợp nhu cầu nhiều công thức. Khi nhu cầu về 0, dùng DELETE thay vì POST quantity=0.

## Xác nhận đã mua

Ví dụ phản hồi:

```json
{"ingredientId":"trung_ga","purchasedQuantity":1.5,"availableQuantity":3.5,"shoppingItemRemoved":true}
```

Chỉ cộng số **thực mua**, không dùng số dự kiến trong danh sách. Cộng tồn và xóa mục nằm trong cùng giao dịch SQL. Hai yêu cầu đồng thời cho cùng mục hiện tại: một 200, yêu cầu còn lại 404; tồn chỉ cộng một lần. Gửi lại sau thành công cũng 404 và không cộng tồn. Nếu người dùng chủ động tạo lại mục đi chợ sau đó, đây là một mục cần mua mới.

Mua ít hơn dự kiến vẫn xóa mục theo hợp đồng; gọi /check lại và POST phần còn thiếu nếu cần. Hạn dùng của mục tủ đã có được giữ nguyên; mục tủ mới có nearestExpiryDate=null. Lỗi 409 quantity_limit giữ nguyên cả tồn và danh sách đi chợ.

Lỗi nghiệp vụ có dạng:

```json
{"code":"shopping_item_not_found","message":"Mục đi chợ không tồn tại hoặc đã được xác nhận mua."}
```

Codes: `invalid_quantity` (400), `ingredient_not_found` (404), `shopping_item_not_found` (404), `quantity_limit` (409), `inventory_busy` (503, có thể thử lại). Validation body sai/thiếu trả 400 ValidationProblemDetails. 401 có thể không có body. Không phân biệt mục của người khác với mục không có: đều 404.

Tất cả thao tác ghi tủ/đi chợ dùng cùng khóa SQL theo tài khoản, sở hữu bởi giao dịch; khóa tự giải phóng khi commit/rollback, không phụ thuộc một process API.

## File và migration

Thêm ShoppingItem, ShoppingDtos, ShoppingController, IShoppingService/ShoppingService, InventoryTransaction, InventoryException/QuantityRules, InventoryExceptionHandler. Cập nhật AppDbContext, Program; bọc POST/PUT/DELETE FridgeController trong giao dịch chung, giữ nguyên hợp đồng N1-5.

File: `Models/ShoppingItem.cs`, `Dtos/ShoppingDtos.cs`, `Controllers/ShoppingController.cs`, `Services/IShoppingService.cs`, `Services/ShoppingService.cs`, `Services/InventoryTransaction.cs`, `Services/InventoryException.cs`, `Middleware/InventoryExceptionHandler.cs`, `Controllers/FridgeController.cs`, `Data/AppDbContext.cs`, `Program.cs`, `tests/BepCoSan.ApiChecks/ShoppingChecks.cs`, migration `20261230021934_ThemBangDiCho.cs` và `.Designer.cs`, `Migrations/AppDbContextModelSnapshot.cs`.

Migration `ThemBangDiCho` chỉ tạo ShoppingItems, PK(UserId,IngredientId), FK Users/Ingredients và index IngredientId. Không sửa bảng cũ hoặc tạo lại database. Máy khác áp dụng các migration còn thiếu bằng PMC (không pin về N1-6 khi database đã có N1-7):

```powershell
Update-Database -Context AppDbContext -Project BepCoSan -StartupProject BepCoSan -Connection "Server=localhost\SQLEXPRESS;Database=BepCoSanDb;Trusted_Connection=True;TrustServerCertificate=True"
```

## Kiểm thử

Lệnh: `dotnet run --project tests/BepCoSan.ApiChecks -- N16 https://localhost:7182`.
Migration `20261230021934_ThemBangDiCho` đã áp dụng vào BepCoSanDb trên localhost\SQLEXPRESS, chỉ thêm bảng/index/FK mới.

Đã chạy thật: build 0 lỗi/0 cảnh báo; GET 200; POST mới 201, trùng 200 (không cộng lặp); PUT/DELETE 204; sai tài khoản/mục vắng 404; invalid quantity 400; bought 200, gửi lại 404; hai bought đồng thời 200/404 và tồn chỉ tăng một lần; mua thiếu thực tế được cộng đúng; vượt giới hạn 409, cả tồn và mục đi chợ giữ nguyên. Không có ca N1-6 dự kiến nào chưa chạy. Kiểm thử hồi quy N1-5 được chạy lại sau khi bọc giao dịch chung.

Đã chạy bổ sung: mua hàng giữ nguyên hạn dùng cũ, dòng tủ mới có hạn dùng null; giữ khóa SQL thực tế để gây timeout 15 giây, API trả 503 `inventory_busy`, mục đi chợ giữ nguyên. Lần xác nhận cuối N1-5/N1-6/N1-7 đều exit 0.
