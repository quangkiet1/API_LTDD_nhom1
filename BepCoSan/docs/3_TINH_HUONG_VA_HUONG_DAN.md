# File 3: Tình huống sử dụng và hướng dẫn dùng

Số liệu trong file này lấy từ lần chạy thật trên API ngày 02/01/2027. **Giao diện Flutter chưa có**, nên tên nút và màn hình là theo thiết kế ở [file 2](2_VIEC_CAN_LAM_FLUTTER.md).

Người dùng: sinh viên ở trọ, người mới tập nấu, có 1–2 bếp.

## 1. Hướng dẫn dùng nhanh

1. **Đăng ký**, đăng nhập. Lần sau mở app là vào luôn.
2. Vào **Tủ lạnh**, nhập đồ đang có và hạn dùng.
3. Vào **Trang chủ**, xem món nào nấu được. Món đủ đồ đứng đầu.
4. Bấm **Nấu**, chọn 1–3 món, số người ăn, nhanh hay chậm, số bếp, mấy người nấu.
5. App **so tủ**. Thiếu thì chọn bỏ ra, thay thế hoặc đi chợ.
6. **Soạn đồ**, tick từng thứ. Tick đủ mới bật bếp được.
7. **Nấu**: làm theo việc trên màn hình, thấy đúng dấu hiệu thì bấm "Xong". App không tự sang bước khác.
8. Lúc bật bếp, app **lấy đồ khỏi tủ và giữ riêng cho từng món**. Nấu xong thì ghi vào lịch sử, hủy thì trả lại tủ.

**Nên chọn kiểu nấu nào?** Mâm canh chua 4 người và rau muống 3 người:

| Kiểu nấu | 1 người, 1 bếp | 1 người, 2 bếp | 2 người, 1 bếp | 2 người, 2 bếp | Hợp với |
|---|---|---|---|---|---|
| Nhanh, xen kẽ | 71 phút | **62 phút** | 56 phút | **45 phút** | Đã quen tay, muốn ăn sớm |
| Nhanh, từng món | 71 phút | 71 phút | 63 phút | 63 phút | Muốn nhanh nhưng sợ rối |
| Chậm, xen kẽ | 106 phút | 94 phút | 89 phút | 70 phút | Mới nấu, muốn các món xong gần nhau |
| Chậm, từng món | 106 phút | 106 phút | 94 phút | 94 phút | Lần đầu vào bếp |

Chỉ có 1 người và 1 bếp thì xen kẽ không nhanh hơn từng món, nên chọn từng món cho đỡ rối.

## 2. Các tình huống

Mỗi tình huống có phần **API phía sau** để trả lời khi thầy hỏi "cái này lấy từ đâu".

### TH1. Tối nay ăn gì?
**Chuyện:** Lan đi học về, không biết tủ còn nấu được gì.
**Cách dùng:** Mở Trang chủ. Rau muống xào tỏi đứng đầu, đủ 100%, kèm nhắc "rau muống sắp hết hạn". Canh chua đủ 84%, thiếu cá lóc và ớt.
**API phía sau:** `GET /api/recipes/suggestions`.

### TH2. Nấu một mâm hai món, hai bếp
**Chuyện:** Lan muốn có canh chua và rau muống trong khoảng một tiếng.
**Cách dùng:** Chọn hai món, "Nhanh", "Xen kẽ", 2 bếp. App xếp 17 việc trong 62 phút, tận dụng lúc nồi này đang chờ để làm món kia.
**API phía sau:** `POST /api/cooking-sessions`. Backend xếp lịch rồi lưu, app chỉ hiện.

### TH3. Hai món dùng chung nguyên liệu
**Chuyện:** Tủ còn 45 ml nước mắm. Canh chua cần 45, rau muống cần 10. So từng món thì món nào cũng đủ nước mắm.
**App làm gì:** Cộng lại cần 55 ml, báo thiếu 10 ml trước khi bật bếp.
**API phía sau:** `POST /api/recipes/check-many`.

### TH4. Thiếu đồ, đi chợ
**Chuyện:** Mâm trên thiếu cá lóc 600 g, nước mắm 10 ml, ớt 1 quả.
**Cách dùng:** Bấm "Thêm vào đi chợ". Bấm nhầm hai lần cũng không bị cộng đôi. Mua xong thì nhập số đã mua, đồ tự vào tủ.
**API phía sau:** `POST /api/shopping/from-meal`, rồi `POST /api/shopping/{ingredientId}/bought`.

### TH5. Chợ không đủ hàng
**Chuyện:** Cần 600 g cá mà chợ chỉ còn 300 g.
**Cách dùng:** Nhập 300 và chọn "Giữ lại phần còn thiếu". Tủ có 300 g, danh sách vẫn ghi cần mua 300 g. Không mua thêm được thì giảm số người hoặc đổi món.
**API phía sau:** `bought` với `keepRemaining: true`.

### TH6. Không có ớt, hết dầu hào, hết me
**Cách dùng:**
- Ớt là **thành phần phụ**: bỏ ra, mọi câu nhắc tới ớt biến mất.
- Dầu hào là **thành phần phụ**, thay được: câu "Cho dầu hào và nước mắm vào" đổi thành "Cho nước mắm vào", lượng nước mắm tự cộng lại.
- Hết muối, nước mắm hay đường cũng vậy: gia vị nêm là **thành phần phụ**, bỏ ra vẫn nấu được, chỉ nhạt hơn.
- Me là **thành phần chính**: không thay được, vì thay là thành món khác. Đi chợ hoặc đổi món.

**API phía sau:** `PUT .../ingredients/{ingredientId}` với `isSkipped` hoặc `useIngredientId`.

### TH7. Người ăn dị ứng cá
**Cách dùng:** Ở Trang chủ bấm "Không ăn được", chọn cá lóc. Canh chua cá lóc biến mất khỏi gợi ý, vì cá là thành phần chính. Món nào chỉ dùng thứ đó làm đồ phụ thì vẫn còn, app tự bỏ nó ra.

**Cố bỏ cá trong canh chua thì sao?** App không cho: "Cá lóc là thành phần chính, thiếu thì không còn là Canh chua cá lóc. Hãy đi chợ hoặc chọn món khác."

**Lưu ý:** app **không** nhớ ai dị ứng gì, mỗi lần tìm món phải chọn lại.
**API phía sau:** `GET /api/recipes/suggestions?exclude=ca_loc`. Bỏ thành phần chính trả 409 `main_ingredient_required`.

### TH8. Không hiểu "lửa vừa", "cắt khúc", "nêm 30 ml"
**App làm gì:**
- Lửa vừa: hình ngọn lửa vừa chạm đáy nồi, mặt nước có bọt to, chậm.
- Cắt khúc cá dày 3 cm: "2 ngón tay khép lại".
- 30 ml nước mắm: "2 muỗng canh", kèm hình cái muỗng.

**API phía sau:** nằm sẵn trong `GET /api/recipes/{id}` và trong từng việc của buổi nấu.

### TH9. Đang nấu thì có việc gấp
**Chuyện:** Nồi canh đang nấu cá thì có người gọi cửa, phải đi 20 phút.
**Cách dùng:** Bấm "Tôi bận", chọn 20 phút. App báo: "Bếp 1 - Canh chua cá lóc: tắt bếp trước khi rời đi", rồi lùi các việc còn lại.
**Lúc về:** app ghi "bật lại bếp, nấu thêm 5 phút", đúng số phút còn thiếu. Bật bếp rồi bấm "Tôi về rồi".
**API phía sau:** `POST .../busy`, rồi `POST .../back`.

### TH10. Lỡ tắt app giữa chừng
**Cách dùng:** Mở lại app, màn hình nấu hiện ra đúng việc đang làm dở.
**Vì sao được:** buổi nấu nằm trong database, không nằm trên điện thoại.
**API phía sau:** `GET /api/cooking-sessions/current`.

### TH11. Nấu cho nhiều hoặc ít người hơn
**Cách dùng:** Đổi số người. Nguyên liệu nhân theo số người. Thời gian sơ chế và đun nước cũng đổi, còn thời gian cá chín thì giữ nguyên.
**Ví dụ:** chỉ nấu rau muống cho 6 người (gốc 3 người) thì cần 1000 g rau.
**API phía sau:** chỉ số nằm trong bảng `CookingModeSettings`.

### TH12. Thêm món của mẹ
**Cách dùng:** Vào "Món của tôi", nhập tên, nguyên liệu, các bước. Nước mắm nhập "2 muỗng cà phê" cũng được, không cần biết là 10 ml. Mỗi bước có số phút thì món đó nấu theo hướng dẫn được.
**API phía sau:** `POST /api/recipes`. Người khác không thấy món này.

### TH13. Đồ trong tủ đã hết hạn
**Chuyện:** Tủ ghi 500 g rau muống nhưng đã quá hạn.
**App làm gì:** Tính là có 0 g, ghi riêng "500 g đã hết hạn". Mua rau mới thì rau cũ tự bị bỏ khỏi tủ.

### TH14. Nấu món không cần hướng dẫn
**Cách dùng:** Mở món, bấm "Đã nấu". Tủ trừ ngay. Mạng chậm, bấm lại cũng chỉ trừ một lần.
**API phía sau:** `POST /api/recipes/{id}/cooked` với `requestId`.

### TH15. Hai người cùng nấu
**Chuyện:** Lan nấu với bạn cùng phòng, 2 bếp.
**Cách dùng:** Chọn "2 người nấu". Mâm trên còn 45 phút thay vì 62. Lúc đầu một người làm rau củ, người kia làm cá. Bước sau mà cần bước trước của người kia thì app ghi "Đợi người 1 xong".
**Một người có việc bận:** bấm "Tôi bận" phía người đó, việc của họ trong lúc ấy chuyển sang người còn lại, không phải tắt bếp.
**API phía sau:** `POST /api/cooking-sessions` với `cooks: 2`, việc của từng người nằm trong `guide.cooks`.

### TH16. Đang nấu thì có người lấy đồ trong tủ
**Chuyện:** Lan đang nấu canh chua. Bạn cùng phòng mở app bấm "Đã nấu" món khác cũng cần nước mắm.
**App làm gì:** Nước mắm của nồi canh đã được lấy khỏi tủ lúc bật bếp. Món kia chỉ thấy phần còn lại, không đủ thì báo thiếu. Nồi canh không bị ảnh hưởng.
**Lan hủy giữa chừng:** món đã xong thì coi như đã dùng. Món chưa xong thì đồ quay về tủ, giữ đúng hạn dùng.
**API phía sau:** `POST .../start` giữ đồ, `POST .../cancel` trả lại. Tủ lạnh hiện phần đang giữ ở `heldQuantity`.

### TH17. Cá kho phải lật giữa chừng
**Chuyện:** kho cá 18 phút, phải lật một lần.
**App làm gì:** báo ở phút thứ 9 "Lật cá một lần thật nhẹ." Hết 18 phút mà cá còn hồng thì bấm "Nấu thêm 3 phút".
**API phía sau:** giờ nhắc nằm trong `guide.reminders`, nấu thêm gọi `POST .../tasks/{taskOrder}/more-time`.

### TH18. Quên bấm "Xong"
**Chuyện:** đặt nồi trứng luộc lên bếp, Lan nghe điện thoại, quên bấm.
**App làm gì:** sau 2 phút hỏi "làm xong bước này chưa?", tới phút 17 thì báo đỏ. Lan chọn "xong từ 10 phút trước", app không bắt đợi lại từ đầu.
**API phía sau:** `PUT .../tasks/{taskOrder}/done?minutesAgo=10`.

## 3. App báo lỗi thì làm gì

| App báo | Làm gì |
|---|---|
| Còn ... nguyên liệu chưa soạn | Tick nốt, hoặc bỏ ra thứ không dùng |
| Tủ không đủ: Hành lá thiếu 6 g | Đi chợ, bỏ ra hoặc thay thế (đồ phụ), hoặc giảm số người |
| Đang có một buổi nấu chưa xong | Nấu tiếp hoặc hủy buổi đó |
| Món ... chưa có số liệu thời gian | Xem công thức rồi bấm "Đã nấu" sau khi nấu |
| ... là thành phần chính | Đi chợ hoặc đổi món |
| Món này còn bước trước chưa làm | Làm theo đúng thứ tự trên màn hình |
| Nguyên liệu này đã có trong tủ | Sửa số lượng ở tủ, không thêm mới |

Hủy giữa chừng: món đã xong thì coi như đã dùng đồ, món chưa xong thì đồ về lại tủ.

## 4. Kịch bản demo cho thầy (khoảng 5 phút)

1. Đăng nhập. Tắt app rồi mở lại để cho thấy tự đăng nhập.
2. Mở tủ lạnh. Nhập sẵn đồ trước, để nước mắm **45 ml** và không có ớt.
3. Trang chủ: cho xem gợi ý.
4. Chọn canh chua và rau muống, nhanh, xen kẽ, 2 bếp. App báo thiếu nước mắm dù từng món thì đủ (TH3).
5. Thêm vào đi chợ, bấm đã mua nước mắm. Bỏ ớt ra.
6. Soạn đồ, bật bếp.
7. Chỉ vào các việc nhỏ: không còn câu nào nhắc ớt, vì đã bỏ ở bước 5. Bấm "Xong" vài việc, chỉ vào hình cắt khúc, mức lửa và "2 muỗng canh". **Không cần chờ đủ giờ**, app cho bấm sớm.
8. Khi cá đang trên bếp, bấm "Tôi bận 20 phút" để app báo tắt bếp.
9. Tắt app, mở lại: vẫn còn buổi nấu.
10. Bấm xong hết. Mở tủ cho thầy thấy đã trừ, rồi mở lịch sử.

## 5. Chuẩn bị máy trước khi demo

Làm một lần, chạy trong thư mục `BepCoSan`:

```powershell
dotnet user-secrets set "Jwt:SigningKey" ([guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N"))
```
```powershell
dotnet ef database update
```
```powershell
foreach ($f in "1_mon_viet","2_ca_bop_kho","3_quy_chuan","4_demo_canh_chua_rau_muong","kiem_tra") { sqlcmd -S "localhost\SQLEXPRESS" -E -b -f 65001 -d BepCoSanDb -i "DuLieu\$f.sql" }
```

Cột `SoLoi` ở cuối phải toàn số 0. Chạy lại nhiều lần được, thứ đã có thì giữ nguyên.

Mỗi lần demo:

```powershell
dotnet run --launch-profile wifi
```

Điện thoại và máy tính phải cùng Wi-Fi. Mở trình duyệt trên điện thoại, vào `http://<IP máy tính>:5080/api/health`. Thấy `"status":"ok"` là nối được. Không vào được thì cho phép cổng 5080 trong tường lửa Windows.
